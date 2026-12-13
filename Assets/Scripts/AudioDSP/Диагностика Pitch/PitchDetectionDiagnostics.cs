using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;

/// <summary>
/// Thread-safe counters and timings for the Root Note analysis pipeline.
/// This class does not call Unity APIs and can be used from worker threads.
/// </summary>
public static class PitchDetectionDiagnostics
{
    private static readonly object Sync = new();

    private struct TimingStats
    {
        public long Count;
        public double TotalMs;
        public double MinMs;
        public double MaxMs;

        public void Add(double milliseconds)
        {
            if (Count == 0)
            {
                MinMs = milliseconds;
                MaxMs = milliseconds;
            }
            else
            {
                if (milliseconds < MinMs) MinMs = milliseconds;
                if (milliseconds > MaxMs) MaxMs = milliseconds;
            }

            Count++;
            TotalMs += milliseconds;
        }

        public double AverageMs => Count > 0 ? TotalMs / Count : 0.0;
    }

    private static long _enqueued;
    private static long _started;
    private static long _completed;
    private static long _cancelled;
    private static long _failed;
    private static long _rejected;
    private static int _peakPending;

    private static long _plannedWindows;
    private static long _readAttempts;
    private static long _readSuccesses;
    private static long _readFailures;
    private static long _preprocessedWindows;
    private static long _signalWindows;
    private static long _quietWindows;
    private static long _yinWindows;
    private static long _aggregationCalls;

    private static TimingStats _queueWait;
    private static TimingStats _analysisDuration;
    private static TimingStats _readDuration;
    private static TimingStats _preprocessDuration;
    private static TimingStats _yinDuration;
    private static TimingStats _aggregationDuration;

    public static void Reset()
    {
        lock (Sync)
        {
            _enqueued = 0;
            _started = 0;
            _completed = 0;
            _cancelled = 0;
            _failed = 0;
            _rejected = 0;
            _peakPending = 0;

            _plannedWindows = 0;
            _readAttempts = 0;
            _readSuccesses = 0;
            _readFailures = 0;
            _preprocessedWindows = 0;
            _signalWindows = 0;
            _quietWindows = 0;
            _yinWindows = 0;
            _aggregationCalls = 0;

            _queueWait = default;
            _analysisDuration = default;
            _readDuration = default;
            _preprocessDuration = default;
            _yinDuration = default;
            _aggregationDuration = default;
        }
    }

    public static void RequestEnqueued(int pendingCount)
    {
        lock (Sync)
        {
            _enqueued++;
            if (pendingCount > _peakPending)
                _peakPending = pendingCount;
        }
    }

    public static long RequestStarted(long enqueueTimestamp)
    {
        long startedAt = Stopwatch.GetTimestamp();
        double waitMs = ToMilliseconds(startedAt - enqueueTimestamp);

        lock (Sync)
        {
            _started++;
            _queueWait.Add(waitMs);
        }

        return startedAt;
    }

    public static void RequestCompleted(long startedAt)
    {
        lock (Sync)
        {
            _completed++;
            _analysisDuration.Add(ToMilliseconds(Stopwatch.GetTimestamp() - startedAt));
        }
    }

    public static void RequestCancelledBeforeStart()
    {
        lock (Sync)
            _cancelled++;
    }

    public static void RequestCancelled(long startedAt)
    {
        lock (Sync)
        {
            _cancelled++;
            if (startedAt > 0)
                _analysisDuration.Add(ToMilliseconds(Stopwatch.GetTimestamp() - startedAt));
        }
    }

    public static void RequestRejected()
    {
        lock (Sync)
            _rejected++;
    }

    public static void RequestFailed(long startedAt)
    {
        lock (Sync)
        {
            _failed++;
            if (startedAt > 0)
                _analysisDuration.Add(ToMilliseconds(Stopwatch.GetTimestamp() - startedAt));
        }
    }

    public static void PlanWindows(int count)
    {
        lock (Sync)
            _plannedWindows += count;
    }

    public static void RecordReadWindow(long startedAt, bool succeeded)
    {
        lock (Sync)
        {
            _readAttempts++;
            if (succeeded) _readSuccesses++;
            else _readFailures++;

            _readDuration.Add(ToMilliseconds(Stopwatch.GetTimestamp() - startedAt));
        }
    }

    public static void RecordPreprocess(long startedAt, bool hasSignal)
    {
        lock (Sync)
        {
            _preprocessedWindows++;
            if (hasSignal) _signalWindows++;
            else _quietWindows++;

            _preprocessDuration.Add(ToMilliseconds(Stopwatch.GetTimestamp() - startedAt));
        }
    }

    public static void RecordYinWindow(long startedAt)
    {
        lock (Sync)
        {
            _yinWindows++;
            _yinDuration.Add(ToMilliseconds(Stopwatch.GetTimestamp() - startedAt));
        }
    }

    public static void RecordAggregation(long startedAt)
    {
        lock (Sync)
        {
            _aggregationCalls++;
            _aggregationDuration.Add(ToMilliseconds(Stopwatch.GetTimestamp() - startedAt));
        }
    }

    public static string BuildReport()
    {
        lock (Sync)
        {
            StringBuilder report = new(2048);
            report.AppendLine("========== PITCH DETECTION DIAGNOSTICS ==========");
            report.AppendLine("Requests:");
            report.AppendLine(Format("  Enqueued: {0} | Started: {1} | Returned normally: {2} | Cancelled: {3} | Exceptions: {4} | Rejected inputs: {5}",
                _enqueued, _started, _completed, _cancelled, _failed, _rejected));
            report.AppendLine(Format("  Peak pending queue size: {0}", _peakPending));
            AppendTiming(report, "Queue wait", _queueWait);
            AppendTiming(report, "Analysis total", _analysisDuration);

            report.AppendLine("Windows:");
            report.AppendLine(Format("  Planned: {0} | Read attempts: {1} | Read success: {2} | Read failed: {3}",
                _plannedWindows, _readAttempts, _readSuccesses, _readFailures));
            report.AppendLine(Format("  Preprocessed: {0} | Signal passed RMS: {1} | Quiet skipped: {2} | YIN calls: {3}",
                _preprocessedWindows, _signalWindows, _quietWindows, _yinWindows));
            report.AppendLine(Format("  Aggregation calls: {0}", _aggregationCalls));

            report.AppendLine("Stage timings (milliseconds; total time spent inside the measured stage):");
            AppendTiming(report, "AudioClip.GetData / read", _readDuration);
            AppendTiming(report, "Mono + DC removal + RMS", _preprocessDuration);
            AppendTiming(report, "YIN / FFT analysis", _yinDuration);
            AppendTiming(report, "Final aggregation", _aggregationDuration);
            report.AppendLine("=================================================");
            return report.ToString();
        }
    }

    private static void AppendTiming(StringBuilder builder, string label, TimingStats stats)
    {
        if (stats.Count == 0)
        {
            builder.AppendLine(Format("  {0}: no samples", label));
            return;
        }

        builder.AppendLine(Format("  {0}: count={1}, avg={2:F4} ms, min={3:F4} ms, max={4:F4} ms, total={5:F4} ms",
            label, stats.Count, stats.AverageMs, stats.MinMs, stats.MaxMs, stats.TotalMs));
    }

    private static double ToMilliseconds(long stopwatchTicks)
    {
        return stopwatchTicks * 1000.0 / Stopwatch.Frequency;
    }

    private static string Format(string format, params object[] args)
    {
        return string.Format(CultureInfo.InvariantCulture, format, args);
    }
}
