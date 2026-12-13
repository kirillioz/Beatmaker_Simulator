using System.Collections.Generic;
using System.Threading;

public class PitchAnalysisSession
{
    public const float MIN_SIGNAL_RMS = 0.00001f;

    private const int CANDIDATES_PER_WINDOW = 16;
    private const int SPECTRUM_PEAKS = 8;

    private readonly YinPitchEstimator _yinEstimator = new();
    private readonly PitchCandidateAggregator _yinAggregator = new();
    private readonly SpectrumPitchEstimator _spectrumEstimator = new();
    private readonly SpectrumPitchAggregator _spectrumAggregator = new();

    private readonly PitchCandidate[] _windowCandidates =
        new PitchCandidate[CANDIDATES_PER_WINDOW];

    private readonly float[] _peakFrequencies =
        new float[SPECTRUM_PEAKS];

    private readonly float[] _peakMagnitudes =
        new float[SPECTRUM_PEAKS];

    private readonly List<PitchCandidate> _allCandidates = new();

    private readonly List<SpectrumPitchEstimate> _spectrumEstimates = new();

    private int _analyzedWindowCount;

    public void AnalyzeWindow(
        float[] monoSamples,
        int sampleRate,
        int windowStartSample,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _analyzedWindowCount++;

        // 1. YIN.

        int candidateCount = _yinEstimator.AnalyzeWindow(
            monoSamples,
            sampleRate,
            windowStartSample,
            _windowCandidates,
            cancellationToken
        );

        for (int i = 0; i < candidateCount; i++)
        {
            _allCandidates.Add(_windowCandidates[i]);
        }

        cancellationToken.ThrowIfCancellationRequested();

        // 2. FFT.

        _spectrumEstimator.AnalyzeWindow(
            monoSamples,
            sampleRate,
            _peakFrequencies,
            _peakMagnitudes
        );

        if (_spectrumEstimator.HasFundamentalEstimate)
        {
            _spectrumEstimates.Add(
                new SpectrumPitchEstimate(
                    _spectrumEstimator.EstimatedFundamentalFrequency,
                    _spectrumEstimator.HarmonicScore,
                    _spectrumEstimator.FundamentalRelativeAmplitude
                )
            );
        }
    }

    public PitchDetectionResult Complete(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_analyzedWindowCount == 0)
            return PitchDetectionResult.Failed;

        // 1. Агрегация YIN.

        bool yinSuccess = false;

        float yinFrequency = 0f;
        float yinAverageCmnd = 1f;

        int yinSupportingWindows = 0;
        float yinSupportRatio = 0f;

        if (_allCandidates.Count > 0)
        {
            yinSuccess = _yinAggregator.TryAggregate(
                _allCandidates.ToArray(),
                _allCandidates.Count,
                _analyzedWindowCount,
                out yinFrequency,
                out yinAverageCmnd,
                out yinSupportingWindows,
                out yinSupportRatio,
                cancellationToken
            );
        }

        cancellationToken.ThrowIfCancellationRequested();

        // 2. Агрегация FFT.

        bool spectrumSuccess = _spectrumAggregator.TryAggregate(
            _spectrumEstimates,
            _analyzedWindowCount,
            out float spectrumFrequency,
            out float spectrumAverageScore,
            out float spectrumAverageRatio,
            out int spectrumSupportingWindows,
            out float spectrumSupportRatio,
            cancellationToken
        );

        cancellationToken.ThrowIfCancellationRequested();

        // 3. Выбор итоговой частоты.

        return PitchResultSelector.Select(
            yinSuccess,
            yinFrequency,
            yinAverageCmnd,
            yinSupportingWindows,
            spectrumSuccess,
            spectrumFrequency,
            _analyzedWindowCount
        );
    }
}