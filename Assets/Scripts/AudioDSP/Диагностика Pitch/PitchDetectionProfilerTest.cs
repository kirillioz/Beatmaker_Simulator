using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Temporary in-game test harness for Pitch Detection.
/// F8 = start capture. F9 = stop capture and print the report to Console.
/// Add this component to an active GameObject in the scene while testing.
/// </summary>
public class PitchDetectionProfilerTest : MonoBehaviour
{
    [Header("Capture hotkeys")]
    [SerializeField] private Key _startCaptureKey = Key.F8;
    [SerializeField] private Key _stopCaptureKey = Key.F9;

    private readonly List<double> _frameTimesMs = new(12000);
    private readonly List<double> _mainThreadTimesMs = new(12000);
    private readonly List<long> _gcAllocBytesPerFrame = new(12000);

    private ProfilerRecorder _mainThreadRecorder;
    private ProfilerRecorder _gcAllocRecorder;
    private bool _hasMainThreadRecorder;
    private bool _hasGcAllocRecorder;

    private bool _isCapturing;
    private double _captureStartedAt;

    private void OnEnable()
    {
        TryStartRecorders();
        Debug.Log("[PitchDetectionProfilerTest] Ready. Press F8 to start and F9 to print the report.");
    }

    private void Update()
    {
        // Sample this frame before checking the stop key, so the stop frame is included.
        if (_isCapturing)
            CaptureFrame();

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard[_startCaptureKey].wasPressedThisFrame)
            BeginCapture();

        if (keyboard[_stopCaptureKey].wasPressedThisFrame)
            EndCapture();
    }

    private void OnDisable()
    {
        if (_isCapturing)
        {
            Debug.LogWarning("[PitchDetectionProfilerTest] Component disabled during capture. Capture was not finalized.");
            _isCapturing = false;
        }

        DisposeRecorders();
    }

    private void TryStartRecorders()
    {
        try
        {
            _mainThreadRecorder = ProfilerRecorder.StartNew(
                ProfilerCategory.Internal,
                "CPU Main Thread Frame Time",
                1,
                ProfilerRecorderOptions.WrapAroundWhenCapacityReached
            );
            _hasMainThreadRecorder = _mainThreadRecorder.Valid;
        }
        catch (Exception exception)
        {
            _hasMainThreadRecorder = false;
            Debug.LogWarning("[PitchDetectionProfilerTest] Main Thread recorder unavailable: " + exception.Message);
        }

        try
        {
            _gcAllocRecorder = ProfilerRecorder.StartNew(
                ProfilerCategory.Internal,
                "GC.Alloc",
                1,
                ProfilerRecorderOptions.WrapAroundWhenCapacityReached |
                ProfilerRecorderOptions.SumAllSamplesInFrame
            );
            _hasGcAllocRecorder = _gcAllocRecorder.Valid;
        }
        catch (Exception exception)
        {
            _hasGcAllocRecorder = false;
            Debug.LogWarning("[PitchDetectionProfilerTest] GC.Alloc recorder unavailable: " + exception.Message);
        }

        if (!_hasMainThreadRecorder)
            Debug.LogWarning("[PitchDetectionProfilerTest] Main Thread CPU metric will be omitted. Frame time will still be captured.");

        if (!_hasGcAllocRecorder)
            Debug.LogWarning("[PitchDetectionProfilerTest] GC allocation metric is unavailable in this Editor/Player session.");
    }

    private void BeginCapture()
    {
        if (_isCapturing)
        {
            Debug.LogWarning("[PitchDetectionProfilerTest] Capture is already running.");
            return;
        }

        if (PitchDetectionScheduler.IsProcessing || PitchDetectionScheduler.PendingRequestCount > 0)
        {
            Debug.LogWarning("[PitchDetectionProfilerTest] Wait until the Pitch Detection queue is empty, then press F8.");
            return;
        }

        _frameTimesMs.Clear();
        _mainThreadTimesMs.Clear();
        _gcAllocBytesPerFrame.Clear();
        PitchDetectionDiagnostics.Reset();

        _captureStartedAt = Time.realtimeSinceStartupAsDouble;
        _isCapturing = true;

        Debug.Log("[PitchDetectionProfilerTest] CAPTURE STARTED. Now load the sample(s) and wait until the queue is empty. Press F9 to print the report.");
    }

    private void CaptureFrame()
    {
        _frameTimesMs.Add(Time.unscaledDeltaTime * 1000.0);

        if (_hasMainThreadRecorder && _mainThreadRecorder.Valid)
        {
            long mainThreadNanoseconds = _mainThreadRecorder.LastValue;
            if (mainThreadNanoseconds > 0)
                _mainThreadTimesMs.Add(mainThreadNanoseconds / 1_000_000.0);
        }

        if (_hasGcAllocRecorder && _gcAllocRecorder.Valid)
        {
            long allocatedBytes = _gcAllocRecorder.LastValue;
            _gcAllocBytesPerFrame.Add(Math.Max(0L, allocatedBytes));
        }
    }

    private void EndCapture()
    {
        if (!_isCapturing)
        {
            Debug.LogWarning("[PitchDetectionProfilerTest] No active capture. Press F8 first.");
            return;
        }

        if (PitchDetectionScheduler.IsProcessing || PitchDetectionScheduler.PendingRequestCount > 0)
        {
            Debug.LogWarning("[PitchDetectionProfilerTest] Analysis is still running. Wait until Processing is false and Pending is 0, then press F9 again.");
            return;
        }

        _isCapturing = false;
        double captureDuration = Time.realtimeSinceStartupAsDouble - _captureStartedAt;
        Debug.Log(BuildFinalReport(captureDuration));
    }

    private string BuildFinalReport(double captureDuration)
    {
        StringBuilder report = new(4096);
        report.AppendLine("\n=============== UNITY PITCH TEST REPORT ===============");
        report.AppendLine(Format("Capture duration: {0:F2} sec", captureDuration));
        report.AppendLine(Format("Captured frames: {0}", _frameTimesMs.Count));
        report.AppendLine(Format("Scheduler at end: Processing={0}, Pending={1}",
            PitchDetectionScheduler.IsProcessing,
            PitchDetectionScheduler.PendingRequestCount));
        report.AppendLine();

        report.Append(PitchDetectionDiagnostics.BuildReport());
        report.AppendLine();
        report.AppendLine("FRAME PERFORMANCE:");
        AppendDistribution(report, "Frame interval (Time.unscaledDeltaTime)", _frameTimesMs);
        AppendDistribution(report, "Main Thread CPU (ProfilerRecorder)", _mainThreadTimesMs);

        report.AppendLine("GC ALLOCATION:");
        if (_hasGcAllocRecorder && _gcAllocBytesPerFrame.Count > 0)
        {
            long totalBytes = 0;
            long maxBytes = 0;

            for (int i = 0; i < _gcAllocBytesPerFrame.Count; i++)
            {
                long value = _gcAllocBytesPerFrame[i];
                totalBytes += value;
                if (value > maxBytes) maxBytes = value;
            }

            double averageBytes = totalBytes / (double)_gcAllocBytesPerFrame.Count;
            report.AppendLine(Format("  Samples: {0} frames", _gcAllocBytesPerFrame.Count));
            report.AppendLine(Format("  Total: {0} bytes ({1:F3} MB)", totalBytes, totalBytes / (1024.0 * 1024.0)));
            report.AppendLine(Format("  Average: {0:F1} bytes/frame | Max: {1} bytes/frame", averageBytes, maxBytes));
        }
        else
        {
            report.AppendLine("  Unavailable. The GC.Alloc ProfilerRecorder did not return samples.");
        }

        report.AppendLine("=======================================================");
        report.AppendLine("Copy this entire report from the Unity Console and send it as text.");
        return report.ToString();
    }

    private static void AppendDistribution(StringBuilder report, string label, List<double> source)
    {
        if (source.Count == 0)
        {
            report.AppendLine(Format("  {0}: unavailable", label));
            return;
        }

        double[] sorted = source.ToArray();
        Array.Sort(sorted);

        double total = 0.0;
        for (int i = 0; i < sorted.Length; i++)
            total += sorted[i];

        double average = total / sorted.Length;
        double median = PercentileSorted(sorted, 0.50);
        double p95 = PercentileSorted(sorted, 0.95);
        double max = sorted[sorted.Length - 1];
        double min = sorted[0];

        report.AppendLine(Format("  {0}: samples={1}, avg={2:F3} ms, median={3:F3} ms, p95={4:F3} ms, min={5:F3} ms, max={6:F3} ms",
            label, sorted.Length, average, median, p95, min, max));
    }

    private static double PercentileSorted(double[] sorted, double percentile)
    {
        if (sorted.Length == 1)
            return sorted[0];

        double position = (sorted.Length - 1) * percentile;
        int lowerIndex = (int)Math.Floor(position);
        int upperIndex = (int)Math.Ceiling(position);

        if (lowerIndex == upperIndex)
            return sorted[lowerIndex];

        double fraction = position - lowerIndex;
        return sorted[lowerIndex] +
               (sorted[upperIndex] - sorted[lowerIndex]) * fraction;
    }

    private static string Format(string format, params object[] args)
    {
        return string.Format(CultureInfo.InvariantCulture, format, args);
    }

    private void DisposeRecorders()
    {
        if (_hasMainThreadRecorder)
        {
            _mainThreadRecorder.Dispose();
            _hasMainThreadRecorder = false;
        }

        if (_hasGcAllocRecorder)
        {
            _gcAllocRecorder.Dispose();
            _hasGcAllocRecorder = false;
        }
    }
}
