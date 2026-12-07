using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class ScreenGlitchLoop : MonoBehaviour
{
    public enum GlitchState : byte
    {
        Idle,
        QuickTick,
        LongHold,
        DoubleBounce,
    }

    [Header("Спрайты глитчей")]
    [SerializeField] private Sprite _cleanSprite;
    [SerializeField] private Sprite _glitch1;
    [SerializeField] private Sprite _glitch2;
    [SerializeField] private Sprite _glitch3;

    private Image _targetImage;

    [Header("Состояния конечного автомата")]
    [SerializeField] private GlitchState _currentState;
    [SerializeField] private float _stateTimer;
    private byte _subState;

    private void Awake()
    {
        _targetImage = GetComponent<Image>();
        ResetToIdle();
    }

    private void Update()
    {
        switch (_currentState)
        {
            case GlitchState.Idle:
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f) StartRandomGlitch();
                break;

            case GlitchState.QuickTick:
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f)
                {
                    ResetToIdle();
                }
                break;

            case GlitchState.DoubleBounce:
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f)
                {
                    if (_subState == 0)
                    {
                        _subState = 1;
                        _targetImage.sprite = _cleanSprite;
                        _stateTimer = Random.Range(0.02f, 0.04f);
                    }
                    else if (_subState == 1)
                    {
                        _subState = 2;
                        _targetImage.sprite = GetRandomGlitchSprite();
                        _stateTimer = Random.Range(0.04f, 0.08f);
                    }
                    else
                    {
                        ResetToIdle();
                    }
                }
                break;

            case GlitchState.LongHold:
                _stateTimer -= Time.deltaTime;
                if ( _stateTimer <= 0f)
                {
                    ResetToIdle();
                }
                break;

            default:
                break;
        }
    }

    private void StartRandomGlitch()
    {
        _targetImage.sprite = GetRandomGlitchSprite();
        _subState = 0;

        _currentState = (GlitchState)Random.Range(1, 4);

        switch (_currentState)
        {
            case GlitchState.QuickTick:
                _stateTimer = Random.Range(0.04f, 0.08f);
                break;

            case GlitchState.LongHold:
                _stateTimer = Random.Range(0.2f, 0.5f);
                break;

            case GlitchState.DoubleBounce:
                _stateTimer = Random.Range(0.04f, 0.07f);
                break;

            default:
                break;
        }
    }

    private Sprite GetRandomGlitchSprite()
    {
        int roll = Random.Range(0, 3);
        switch (roll)
        {
            case 0:
                return _glitch1;

            case 1:
                return _glitch2;

            default: 
                return _glitch3;
        }
    }

    private void ResetToIdle()
    {
        _stateTimer = Random.Range(1.5f, 3.5f);
        _targetImage.sprite = _cleanSprite;
        _currentState = GlitchState.Idle;
    }
}