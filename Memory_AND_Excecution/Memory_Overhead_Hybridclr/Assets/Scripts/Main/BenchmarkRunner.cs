using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

public class BenchmarkRunner : MonoBehaviour
{
    private const string BuildFlavor = "MONO";
    private const int MeasuredRuns = 20;
    private const int InvocationsPerRun = 10;
    private const int BenchmarkCountInt = 1000000;
    private const long BenchmarkCountLong = 1000000L;
    private const int MaxOnScreenLines = 40;

    private readonly List<string> _onScreenLines = new List<string>();
    private Vector2 _scroll;
    private GUIStyle _titleStyle;
    private GUIStyle _textStyle;
    private double _suiteMeasuredMs;
    private double _suiteWarmupMs;
    private int _suiteMeasuredCalls;
    private int _suiteWarmupCalls;
    private int _suiteBenchmarksRun;

    private void Start()
    {
        _suiteMeasuredMs = 0.0;
        _suiteWarmupMs = 0.0;
        _suiteMeasuredCalls = 0;
        _suiteWarmupCalls = 0;
        _suiteBenchmarksRun = 0;

        LogLine($"[Benchmark] Build Flavor: {BuildFlavor}");
        LogLine("[Benchmark] Running MONO benchmark workload");
        LogLine($"[Benchmark] Config | Runs: {MeasuredRuns} | Invocations/Run: {InvocationsPerRun}");
        LogMemorySnapshot("--- Before Workload with baseline ---");

        Stopwatch suiteWallTime = Stopwatch.StartNew();
        RunSelectedBenchmarkSet();
        suiteWallTime.Stop();

        if (_suiteMeasuredCalls > 0)
        {
            double suiteAvgPerCallMs = _suiteMeasuredMs / _suiteMeasuredCalls;
            LogLine(
                $"[Benchmark] Suite Measured | Total: {_suiteMeasuredMs:F3} ms | " +
                $"Calls: {_suiteMeasuredCalls} | Avg: {suiteAvgPerCallMs:F3} ms/call");
        }

        LogLine(
            $"[Benchmark] Suite Warmup | Total: {_suiteWarmupMs:F3} ms | " +
            $"Calls: {_suiteWarmupCalls}");
        LogLine($"[Benchmark] Suite Benchmarks Run: {_suiteBenchmarksRun}");
        LogLine($"[Benchmark] Suite Wall Time (RunSelectedBenchmarkSet): {suiteWallTime.Elapsed.TotalMilliseconds:F3} ms");

        LogMemorySnapshot("--- After Workload with baseline ---");
    }

    public static void Run(Assembly hotUpdateAssembly)
    {
        if (hotUpdateAssembly == null)
        {
            UnityEngine.Debug.LogError("[Benchmark][Error] HotUpdate assembly is null");
            return;
        }

        double suiteMeasuredMs = 0.0;
        double suiteWarmupMs = 0.0;
        int suiteMeasuredCalls = 0;
        int suiteWarmupCalls = 0;
        int suiteBenchmarksRun = 0;

        UnityEngine.Debug.Log($"[Benchmark] Build Flavor: {BuildFlavor}");
        UnityEngine.Debug.Log("[Benchmark] Running MONO benchmark workload");
        UnityEngine.Debug.Log($"[Benchmark] Config | Runs: {MeasuredRuns} | Invocations/Run: {InvocationsPerRun}");

        Stopwatch suiteWallTime = Stopwatch.StartNew();
        RunBenchmarkFromAssembly(hotUpdateAssembly, "IntArithmetics.add_1", "IntArithmetics", "add_1", ref suiteMeasuredMs, ref suiteWarmupMs, ref suiteMeasuredCalls, ref suiteWarmupCalls, ref suiteBenchmarksRun);
        RunBenchmarkFromAssembly(hotUpdateAssembly, "IntArithmetics.mul_1", "IntArithmetics", "mul_1", ref suiteMeasuredMs, ref suiteWarmupMs, ref suiteMeasuredCalls, ref suiteWarmupCalls, ref suiteBenchmarksRun);
        RunBenchmarkFromAssembly(hotUpdateAssembly, "IntArithmetics.div_1", "IntArithmetics", "div_1", ref suiteMeasuredMs, ref suiteWarmupMs, ref suiteMeasuredCalls, ref suiteWarmupCalls, ref suiteBenchmarksRun);
        RunBenchmarkFromAssembly(hotUpdateAssembly, "LongArithmetics.add_1", "LongArithmetics", "add_1", ref suiteMeasuredMs, ref suiteWarmupMs, ref suiteMeasuredCalls, ref suiteWarmupCalls, ref suiteBenchmarksRun);
        RunBenchmarkFromAssembly(hotUpdateAssembly, "FloatArithmetics.add_1", "FloatArithmetics", "add_1", ref suiteMeasuredMs, ref suiteWarmupMs, ref suiteMeasuredCalls, ref suiteWarmupCalls, ref suiteBenchmarksRun);
        RunBenchmarkFromAssembly(hotUpdateAssembly, "DoubleArithmetics.add_1", "DoubleArithmetics", "add_1", ref suiteMeasuredMs, ref suiteWarmupMs, ref suiteMeasuredCalls, ref suiteWarmupCalls, ref suiteBenchmarksRun);
        suiteWallTime.Stop();

        if (suiteMeasuredCalls > 0)
        {
            double suiteAvgPerCallMs = suiteMeasuredMs / suiteMeasuredCalls;
            UnityEngine.Debug.Log(
                $"[Benchmark] Suite Measured | Total: {suiteMeasuredMs:F3} ms | " +
                $"Calls: {suiteMeasuredCalls} | Avg: {suiteAvgPerCallMs:F3} ms/call");
        }

        UnityEngine.Debug.Log(
            $"[Benchmark] Suite Warmup | Total: {suiteWarmupMs:F3} ms | " +
            $"Calls: {suiteWarmupCalls}");
        UnityEngine.Debug.Log($"[Benchmark] Suite Benchmarks Run: {suiteBenchmarksRun}");
        UnityEngine.Debug.Log($"[Benchmark] Suite Wall Time (RunSelectedBenchmarkSet): {suiteWallTime.Elapsed.TotalMilliseconds:F3} ms");
    }

    private void RunSelectedBenchmarkSet()
    {
        RunBenchmark("IntArithmetics.add_1", "IntArithmetics", "add_1");
        RunBenchmark("IntArithmetics.mul_1", "IntArithmetics", "mul_1");
        RunBenchmark("IntArithmetics.div_1", "IntArithmetics", "div_1");
        RunBenchmark("LongArithmetics.add_1", "LongArithmetics", "add_1");
        RunBenchmark("FloatArithmetics.add_1", "FloatArithmetics", "add_1");
        RunBenchmark("DoubleArithmetics.add_1", "DoubleArithmetics", "add_1");
    }

    private static void RunBenchmarkFromAssembly(
        Assembly assembly,
        string benchmarkName,
        string typeName,
        string methodName,
        ref double suiteMeasuredMs,
        ref double suiteWarmupMs,
        ref int suiteMeasuredCalls,
        ref int suiteWarmupCalls,
        ref int suiteBenchmarksRun)
    {
        MethodInfo method = FindInstanceMethod(assembly, typeName, methodName);
        if (method == null)
        {
            UnityEngine.Debug.Log($"[Benchmark][Error] Benchmark not found: {benchmarkName}");
            return;
        }

        object instance = method.DeclaringType != null ? Activator.CreateInstance(method.DeclaringType) : null;
        if (instance == null)
        {
            UnityEngine.Debug.Log($"[Benchmark][Error] Could not create benchmark instance for: {benchmarkName}");
            return;
        }

        object[] args = BuildArgs(method);
        if (args == null)
        {
            UnityEngine.Debug.Log($"[Benchmark][Error] Unsupported signature for: {benchmarkName}");
            return;
        }

        Stopwatch warmupStopwatch = Stopwatch.StartNew();
        Invoke(instance, method, args);
        warmupStopwatch.Stop();
        UnityEngine.Debug.Log($"[Benchmark] {benchmarkName} | Warmup done");

        object lastReturnValue = null;
        List<double> runTimesMs = new List<double>(MeasuredRuns);
        double measuredTotalMs = 0.0;
        for (int i = 0; i < MeasuredRuns; i++)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            for (int j = 0; j < InvocationsPerRun; j++)
            {
                lastReturnValue = Invoke(instance, method, args);
            }

            stopwatch.Stop();
            measuredTotalMs += stopwatch.Elapsed.TotalMilliseconds;
            double elapsedMsPerInvocation = stopwatch.Elapsed.TotalMilliseconds / InvocationsPerRun;
            runTimesMs.Add(elapsedMsPerInvocation);
        }

        double averageMs = ComputeAverage(runTimesMs);
        double medianMs = ComputeMedian(runTimesMs);
        double minMs = ComputeMin(runTimesMs);
        double maxMs = ComputeMax(runTimesMs);
        string returnValueText = lastReturnValue != null ? lastReturnValue.ToString() : "void/null";
        UnityEngine.Debug.Log(
            $"[Benchmark] {benchmarkName} | Avg: {averageMs:F3} ms/call | " +
            $"Median: {medianMs:F3} | Min: {minMs:F3} | Max: {maxMs:F3} | Return: {returnValueText}");
        UnityEngine.Debug.Log(
            $"[Benchmark] {benchmarkName} | Total measured: {measuredTotalMs:F3} ms for " +
            $"{MeasuredRuns * InvocationsPerRun} calls | Warmup: {warmupStopwatch.Elapsed.TotalMilliseconds:F3} ms");

        suiteMeasuredMs += measuredTotalMs;
        suiteWarmupMs += warmupStopwatch.Elapsed.TotalMilliseconds;
        suiteMeasuredCalls += MeasuredRuns * InvocationsPerRun;
        suiteWarmupCalls += 1;
        suiteBenchmarksRun++;
    }

    private void RunBenchmark(string benchmarkName, string typeName, string methodName)
    {
        MethodInfo method = FindInstanceMethod(typeName, methodName);
        if (method == null)
        {
            LogLine($"[Benchmark][Error] Benchmark not found: {benchmarkName}");
            return;
        }

        object instance = method.DeclaringType != null ? Activator.CreateInstance(method.DeclaringType) : null;
        if (instance == null)
        {
            LogLine($"[Benchmark][Error] Could not create benchmark instance for: {benchmarkName}");
            return;
        }

        object[] args = BuildArgs(method);
        if (args == null)
        {
            LogLine($"[Benchmark][Error] Unsupported signature for: {benchmarkName}");
            return;
        }

        Stopwatch warmupStopwatch = Stopwatch.StartNew();
        Invoke(instance, method, args);
        warmupStopwatch.Stop();
        LogLine($"[Benchmark] {benchmarkName} | Warmup done");

        object lastReturnValue = null;
        List<double> runTimesMs = new List<double>(MeasuredRuns);
        double measuredTotalMs = 0.0;
        for (int i = 0; i < MeasuredRuns; i++)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            for (int j = 0; j < InvocationsPerRun; j++)
            {
                lastReturnValue = Invoke(instance, method, args);
            }

            stopwatch.Stop();
            measuredTotalMs += stopwatch.Elapsed.TotalMilliseconds;
            double elapsedMsPerInvocation = stopwatch.Elapsed.TotalMilliseconds / InvocationsPerRun;
            runTimesMs.Add(elapsedMsPerInvocation);
        }

        double averageMs = ComputeAverage(runTimesMs);
        double medianMs = ComputeMedian(runTimesMs);
        double minMs = ComputeMin(runTimesMs);
        double maxMs = ComputeMax(runTimesMs);
        string returnValueText = lastReturnValue != null ? lastReturnValue.ToString() : "void/null";
        LogLine(
            $"[Benchmark] {benchmarkName} | Avg: {averageMs:F3} ms/call | " +
            $"Median: {medianMs:F3} | Min: {minMs:F3} | Max: {maxMs:F3} | Return: {returnValueText}");
        LogLine(
            $"[Benchmark] {benchmarkName} | Total measured: {measuredTotalMs:F3} ms for " +
            $"{MeasuredRuns * InvocationsPerRun} calls | Warmup: {warmupStopwatch.Elapsed.TotalMilliseconds:F3} ms");

        _suiteMeasuredMs += measuredTotalMs;
        _suiteWarmupMs += warmupStopwatch.Elapsed.TotalMilliseconds;
        _suiteMeasuredCalls += MeasuredRuns * InvocationsPerRun;
        _suiteWarmupCalls += 1;
        _suiteBenchmarksRun++;
    }

    private static double ComputeAverage(IReadOnlyList<double> values)
    {
        double total = 0.0;
        for (int i = 0; i < values.Count; i++)
        {
            total += values[i];
        }

        return total / values.Count;
    }

    private static double ComputeMedian(IReadOnlyList<double> values)
    {
        List<double> sorted = new List<double>(values);
        sorted.Sort();

        int middle = sorted.Count / 2;
        if (sorted.Count % 2 == 0)
        {
            return (sorted[middle - 1] + sorted[middle]) * 0.5;
        }

        return sorted[middle];
    }

    private static double ComputeMin(IReadOnlyList<double> values)
    {
        double min = values[0];
        for (int i = 1; i < values.Count; i++)
        {
            if (values[i] < min)
            {
                min = values[i];
            }
        }

        return min;
    }

    private static double ComputeMax(IReadOnlyList<double> values)
    {
        double max = values[0];
        for (int i = 1; i < values.Count; i++)
        {
            if (values[i] > max)
            {
                max = values[i];
            }
        }

        return max;
    }

    private static object[] BuildArgs(MethodInfo method)
    {
        ParameterInfo[] parameters = method.GetParameters();
        if (parameters.Length == 0)
        {
            return Array.Empty<object>();
        }

        if (parameters.Length == 1)
        {
            Type parameterType = parameters[0].ParameterType;
            if (parameterType == typeof(int))
            {
                return new object[] { BenchmarkCountInt };
            }

            if (parameterType == typeof(long))
            {
                return new object[] { BenchmarkCountLong };
            }
        }

        return null;
    }

    private void LogLine(string message)
    {
        UnityEngine.Debug.Log(message);
        _onScreenLines.Add(message);
        if (_onScreenLines.Count > MaxOnScreenLines)
        {
            _onScreenLines.RemoveAt(0);
        }
    }

    private void LogMemorySnapshot(string header)
    {
        long allocatedBytes = Profiler.GetTotalAllocatedMemoryLong();
        long reservedBytes = Profiler.GetTotalReservedMemoryLong();
        long gcBytes = Profiler.GetMonoUsedSizeLong();

        LogLine(header);
        LogLine($"Allocated: {ToMb(allocatedBytes):F2} MB");
        LogLine($"Reserved: {ToMb(reservedBytes):F2} MB");
        LogLine($"GC: {ToMb(gcBytes):F2} MB");
    }

    private static double ToMb(long bytes)
    {
        return bytes / (1024.0 * 1024.0);
    }

    private static MethodInfo FindInstanceMethod(string typeName, string methodName)
    {
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            Type type = assemblies[i].GetType(typeName) ?? assemblies[i].GetType(typeName, false, true);
            if (type == null)
            {
                continue;
            }

            MethodInfo method = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (method != null)
            {
                return method;
            }
        }

        return null;
    }

    private static MethodInfo FindInstanceMethod(Assembly assembly, string typeName, string methodName)
    {
        Type type = assembly.GetType(typeName) ?? assembly.GetType(typeName, false, true);
        if (type == null)
        {
            Type[] allTypes = assembly.GetTypes();
            for (int i = 0; i < allTypes.Length; i++)
            {
                if (allTypes[i].Name == typeName)
                {
                    type = allTypes[i];
                    break;
                }
            }
        }

        if (type == null)
        {
            return null;
        }

        return type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    }

    private static object Invoke(object instance, MethodInfo method, object[] args)
    {
        return method.Invoke(instance, args);
    }

    private void OnGUI()
    {
        EnsureGuiStyles();

        const float margin = 8f;
        float width = Mathf.Max(420f, Screen.width * 0.98f);
        float height = Mathf.Max(320f, Screen.height * 0.82f);
        width = Mathf.Min(width, Screen.width - margin * 2f);
        height = Mathf.Min(height, Screen.height - margin * 2f);

        Rect area = new Rect(margin, margin, width, height);
        GUILayout.BeginArea(area, GUI.skin.box);
        GUILayout.Label($"Benchmark Runner Logs ({BuildFlavor})", _titleStyle);

        _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < _onScreenLines.Count; i++)
        {
            sb.AppendLine(_onScreenLines[i]);
        }

        GUILayout.TextArea(sb.ToString(), _textStyle, GUILayout.ExpandHeight(true));
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void EnsureGuiStyles()
    {
        if (_titleStyle == null)
        {
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 30,
                fontStyle = FontStyle.Bold
            };
        }

        if (_textStyle == null)
        {
            _textStyle = new GUIStyle(GUI.skin.textArea)
            {
                fontSize = 18,
                wordWrap = false
            };
        }
    }
}
