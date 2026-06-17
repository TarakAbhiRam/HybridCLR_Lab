using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace LegacyBenchmarks
{
public class BenchmarkRunner : MonoBehaviour
{
    private const int MeasuredRuns = 3;
    private const int BenchmarkCountInt = 1000000;
    private const long BenchmarkCountLong = 1000000L;
    private const int MaxOnScreenLines = 40;

    private readonly List<string> _onScreenLines = new List<string>();
    private Vector2 _scroll;
    private GUIStyle _titleStyle;
    private GUIStyle _textStyle;

    private void Start()
    {
        LogMemorySnapshot("--- Before Workload with baseline ---");
        RunSelectedBenchmarkSet();
        LogMemorySnapshot("--- After Workload with baseline ---");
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

        Invoke(instance, method, args);
        LogLine($"[Benchmark] {benchmarkName} | Warmup done");

        object lastReturnValue = null;
        double totalMs = 0.0;
        for (int i = 0; i < MeasuredRuns; i++)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            lastReturnValue = Invoke(instance, method, args);
            stopwatch.Stop();
            double elapsedMs = stopwatch.Elapsed.TotalMilliseconds;
            totalMs += elapsedMs;
            LogLine($"[Benchmark] {benchmarkName} | Run {i + 1}: {elapsedMs:F3} ms");
        }

        double averageMs = totalMs / MeasuredRuns;
        string returnValueText = lastReturnValue != null ? lastReturnValue.ToString() : "void/null";
        LogLine($"[Benchmark] {benchmarkName} | Avg: {averageMs:F3} ms | Return: {returnValueText}");
    }

    private object[] BuildArgs(MethodInfo method)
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
        GUILayout.Label("Benchmark Runner Logs", _titleStyle);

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

}
