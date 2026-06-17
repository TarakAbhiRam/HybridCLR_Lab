using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace LegacyBenchmarks
{
    public class Benchmark1Runner : MonoBehaviour
    {
        private const int MeasuredRuns = 3;

        private void Start()
        {
            RunSelectedBenchmarks();
        }

        private void RunSelectedBenchmarks()
        {
            var tests = new Benchmark1TestCases();

            int longCount = Benchmark1TestCases.kTestCount * 100;
            int shortCount = Benchmark1TestCases.kTestCount * 10;

            RunIntBenchmark("BinOpAdd", () => tests.BinOpAdd(longCount));
            RunVoidBenchmark("BinOpComplex", () => tests.BinOpComplex(longCount));
            RunIntBenchmark("ArrayOp", () => tests.ArrayOp(longCount));
            RunIntBenchmark("VectorOp1", () => tests.VectorOp1(shortCount));
            RunIntBenchmark("VectorOp2", () => tests.VectorOp2(shortCount));
            RunIntBenchmark("CallAOTStaticMethod", () => tests.CallAOTStaticMethod(shortCount));
            RunIntBenchmark("CallAOTInstanceMethodReturn1", () => tests.CallAOTInstanceMethodReturn1(shortCount));
        }

        private void RunVoidBenchmark(string name, Action action)
        {
            action();

            var runTimesMs = new List<double>(MeasuredRuns);
            for (int i = 0; i < MeasuredRuns; i++)
            {
                Stopwatch stopwatch = Stopwatch.StartNew();
                action();
                stopwatch.Stop();
                runTimesMs.Add(stopwatch.Elapsed.TotalMilliseconds);
            }

            LogResults(name, runTimesMs, null);
        }

        private void RunIntBenchmark(string name, Func<int> action)
        {
            action();

            int lastReturnValue = 0;
            var runTimesMs = new List<double>(MeasuredRuns);
            for (int i = 0; i < MeasuredRuns; i++)
            {
                Stopwatch stopwatch = Stopwatch.StartNew();
                lastReturnValue = action();
                stopwatch.Stop();
                runTimesMs.Add(stopwatch.Elapsed.TotalMilliseconds);
            }

            LogResults(name, runTimesMs, lastReturnValue);
        }

        private void LogResults(string benchmarkName, IReadOnlyList<double> runTimesMs, int? returnValue)
        {
            double total = 0.0;
            for (int i = 0; i < runTimesMs.Count; i++)
            {
                total += runTimesMs[i];
            }

            double average = total / runTimesMs.Count;
            string returnPart = returnValue.HasValue ? $"\nReturn Value: {returnValue.Value}" : string.Empty;

            UnityEngine.Debug.Log(
                "=== Benchmark Result ===\n" +
                $"Name: {benchmarkName}\n" +
                $"Run 1: {runTimesMs[0]:F3} ms\n" +
                $"Run 2: {runTimesMs[1]:F3} ms\n" +
                $"Run 3: {runTimesMs[2]:F3} ms\n" +
                $"Average: {average:F3} ms" +
                returnPart);
        }
    }
}
