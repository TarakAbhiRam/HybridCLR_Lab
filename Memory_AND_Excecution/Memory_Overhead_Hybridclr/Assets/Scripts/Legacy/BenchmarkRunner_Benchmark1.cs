using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

public class BenchmarkRunner_Benchmark1 : MonoBehaviour
{
    private const int TestCount = 10000;
    private const int WarmupRuns = 1;
    private const int MeasuredRuns = 3;

    private static readonly string[] TargetMethods =
    {
        "BinOpAdd",
        "BinOpComplex",
        "ArrayOp",
        "VectorOp1",
        "VectorOp2",
        "CallAOTStaticMethod",
        "CallAOTInstanceMethodReturn1"
    };

    private void Start()
    {
        RunBenchmarks();
    }

    private void RunBenchmarks()
    {
        string dllPath = Path.Combine(Application.streamingAssetsPath, "HotUpdate.dll.bytes");
        if (!File.Exists(dllPath))
        {
            Debug.LogError("[Benchmark1] HotUpdate dll not found: " + dllPath);
            return;
        }

        byte[] dllBytes = File.ReadAllBytes(dllPath);
        Assembly hotUpdateAssembly = Assembly.Load(dllBytes);

        Type benchmarkType = hotUpdateAssembly.GetType("BenchmarkTestCases");
        if (benchmarkType == null)
        {
            Debug.LogError("[Benchmark1] Type not found in HotUpdate assembly: BenchmarkTestCases");
            return;
        }

        object benchmarkInstance = Activator.CreateInstance(benchmarkType);
        if (benchmarkInstance == null)
        {
            Debug.LogError("[Benchmark1] Failed to create BenchmarkTestCases instance");
            return;
        }

        for (int i = 0; i < TargetMethods.Length; i++)
        {
            string methodName = TargetMethods[i];
            MethodInfo method = benchmarkType.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
            if (method == null)
            {
                Debug.LogError("[Benchmark1] Method not found: " + methodName);
                continue;
            }

            int iterations = ResolveIterations(methodName);
            object[] args = { iterations };

            for (int warmup = 0; warmup < WarmupRuns; warmup++)
            {
                method.Invoke(benchmarkInstance, args);
            }

            double totalMs = 0.0;
            object lastResult = null;

            for (int run = 1; run <= MeasuredRuns; run++)
            {
                var stopwatch = Stopwatch.StartNew();
                lastResult = method.Invoke(benchmarkInstance, args);
                stopwatch.Stop();

                double elapsedMs = stopwatch.Elapsed.TotalMilliseconds;
                totalMs += elapsedMs;
                Debug.Log("[Benchmark1] " + methodName + " run " + run + ": " + elapsedMs.ToString("F3") + " ms");
            }

            double averageMs = totalMs / MeasuredRuns;
            string returnValue = method.ReturnType == typeof(void) ? "void" : (lastResult == null ? "null" : lastResult.ToString());
            Debug.Log("[Benchmark1] " + methodName + " avg: " + averageMs.ToString("F3") + " ms, return: " + returnValue);
        }
    }

    private int ResolveIterations(string methodName)
    {
        switch (methodName)
        {
            case "BinOpAdd":
            case "BinOpComplex":
            case "ArrayOp":
                return TestCount * 100;
            case "VectorOp1":
            case "VectorOp2":
            case "CallAOTStaticMethod":
            case "CallAOTInstanceMethodReturn1":
                return TestCount * 10;
            default:
                return TestCount;
        }
    }
}
