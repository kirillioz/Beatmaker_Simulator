using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class DAWMetronome : MonoBehaviour
{
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private float _bpm = 90f;
    [SerializeField] private bool _isMetronomeEnabled = false;  
    private double _durationSingleBeat;
    private double _nextBeatDspTime;
    private bool _isPlaying = false;
    public static Action<int> OnStepTick;
    private double _durationSingleStep;
    private int _currentStep = 0;
    private int _startStep = 0;
    private const double LOOKAHEAD_TIME = 0.035;
    private double _nextVisualStepDspTime;
    private int _visualStep = 0;

    public static event Action<int, double> OnStepScheduled;
    public static Action<int> OnStepSeeked;


    private void Start()
    {
        UpdateBpm(DAW_Bpm.CurrentBpm);
    }

    public void OnEnable()
    {
        if (PatternManager.Instance != null)
        {
            PatternManager.Instance.OnPatternSelected += HandlePatternChanged;
            PatternManager.Instance.OnStepCountChanged += HandleStepCountChanged;
        }

        DAWTransportController.OnPlayStarted += OnPlay;
        DAWTransportController.OnPlayStopped += OnStop;

        DAW_Bpm.OnBpmChanged += UpdateBpm;

        StepRulerUI.OnStepSeekRequested += SeekToStep;
    }

    private void OnDisable()
    {
        if (PatternManager.Instance != null)
        {
            PatternManager.Instance.OnPatternSelected -= HandlePatternChanged;
            PatternManager.Instance.OnStepCountChanged -= HandleStepCountChanged;
        }

        DAWTransportController.OnPlayStarted -= OnPlay;
        DAWTransportController.OnPlayStopped -= OnStop;

        DAW_Bpm.OnBpmChanged -= UpdateBpm;

        StepRulerUI.OnStepSeekRequested -= SeekToStep;
    }

    private void OnPlay()
    {
        _isPlaying = true;
        double startTime = AudioSettings.dspTime + LOOKAHEAD_TIME;
        _nextBeatDspTime = startTime;
        _nextVisualStepDspTime = startTime;

        // Всегда начинаем именно с сохраненной точки старта:
        _currentStep = _startStep;
        _visualStep = _startStep;

        OnStepTick?.Invoke(_visualStep);
    }

    private void OnStop()
    {
        _isPlaying = false;
        _audioSource.Stop();

        // Возвращаем курсор обратно на точку старта:
        _currentStep = _startStep;
        _visualStep = _startStep;

        OnStepTick?.Invoke(_startStep);
    }

    private void Update()
    {
        // Горячая клавиша метронома
        if (Keyboard.current != null &&
            Keyboard.current.mKey.wasPressedThisFrame &&
            !UIInputFocusGuard.IsTextInputFocused())
        {
            _isMetronomeEnabled = !_isMetronomeEnabled;
        }

        // Дальше проверяем воспроизведение
        if (!_isPlaying) return;

        double currentDsp = AudioSettings.dspTime;

        PatternData currentPattern =
            PatternManager.Instance?.CurrentPattern;

        int totalSteps =
            currentPattern?.StepCount ?? PatternData.DEFAULT_STEPS;
        if (totalSteps <= 0 || _durationSingleStep <= 0 ||
            double.IsNaN(_durationSingleStep) || double.IsInfinity(_durationSingleStep)) return;

        int swingPercent = Mathf.Clamp(
            currentPattern?.SwingPercent ?? PatternData.DEFAULT_SWING_PERCENT,
            PatternData.MIN_SWING_PERCENT, PatternData.MAX_SWING_PERCENT);

        // After a long editor pause or stall, discard missed ticks instead of
        // scheduling a burst of old notes in one frame.
        if (currentDsp - _nextBeatDspTime > 0.5 || currentDsp - _nextVisualStepDspTime > 0.5)
        {
            _nextBeatDspTime = currentDsp + LOOKAHEAD_TIME;
            _nextVisualStepDspTime = _nextBeatDspTime;
            _visualStep = _currentStep;
        }

        while (currentDsp + LOOKAHEAD_TIME >= _nextBeatDspTime)
        {
            if (_isMetronomeEnabled && (_currentStep % 4 == 0))
            {
                _audioSource.PlayScheduled(_nextBeatDspTime);
            }

            OnStepScheduled?.Invoke(
                _currentStep,
                _nextBeatDspTime
            );

            double stepInterval =
                SwingTimingCalculator.GetIntervalToNextStep(
                    _currentStep,
                    totalSteps,
                    _durationSingleStep,
                    swingPercent
                );

            _nextBeatDspTime += stepInterval;
            _currentStep = (_currentStep + 1) % totalSteps;
        }

        while (currentDsp >= _nextVisualStepDspTime)
        {
            OnStepTick?.Invoke(_visualStep);

            double stepInterval =
                SwingTimingCalculator.GetIntervalToNextStep(
                    _visualStep,
                    totalSteps,
                    _durationSingleStep,
                    swingPercent
                );

            _nextVisualStepDspTime += stepInterval;
            _visualStep = (_visualStep + 1) % totalSteps;
        }
    }

    private void UpdateBpm(float newBpm)
    {
        if (float.IsNaN(newBpm) || float.IsInfinity(newBpm) || newBpm <= 0f) return;
        _bpm = Mathf.Clamp(newBpm, 1f, 2000f);
        _durationSingleBeat = 60.0 / _bpm;
        _durationSingleStep = 15.0 / _bpm;
    }

    public void SeekToStep(int targetStep)
    {
        int totalSteps = PatternManager.Instance?.CurrentPattern?.StepCount ?? PatternData.DEFAULT_STEPS;
        int clampedStep = Mathf.Clamp(targetStep, 0, Mathf.Max(0, totalSteps - 1));

        _currentStep = clampedStep;
        _visualStep = clampedStep;
        _startStep = clampedStep;

        // Выравниваем время следующего тика, чтобы не было заикания:
        double nextTime = AudioSettings.dspTime + LOOKAHEAD_TIME;
        _nextBeatDspTime = nextTime;
        _nextVisualStepDspTime = nextTime;

        // Сразу двигаем желтый курсор на выбранный шаг:
        OnStepTick?.Invoke(_visualStep);
    }

    private void HandlePatternChanged(PatternData pattern)
    {
        _startStep = 0;
        SeekToStep(0);
    }

    private void HandleStepCountChanged(int newStepCount)
    {
        if (newStepCount <= 0) return;

        _startStep %= newStepCount;
        _currentStep %= newStepCount;
        _visualStep %= newStepCount;

        // Если воспроизведение остановлено,
        // обновляем положение курсора.
        if (!_isPlaying)
        {
            _currentStep = _startStep;
            _visualStep = _startStep;

            OnStepTick?.Invoke(_visualStep);
        }
    }
}
