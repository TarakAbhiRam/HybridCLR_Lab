using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Profiling;

public class Entry : MonoBehaviour
{
    private const float BytesPerMB = 1024f * 1024f;

    [SerializeField] private bool showOnScreenReport = true;
    [SerializeField] private int reportFontSize = 18;
    [SerializeField] private int minReportFontSize = 8;

    private string onScreenReport = string.Empty;

    private struct MemorySnapshot
    {
        public long AllocatedBytes;
        public long ReservedBytes;
        public long GcBytes;
    }

    private void Start()
    {
        onScreenReport = string.Empty;

        MemorySnapshot beforeWorkload = CaptureMemorySnapshot();
        Debug.Log(FormatSnapshotReport("Before Workload with hybridclr", beforeWorkload));

        string dllPath = ResolveHotUpdateDllPath();
        if (dllPath == null)
        {
            Debug.LogError($"HotUpdate dll not found in {Application.streamingAssetsPath}. Expected HotUpdate.dll.bytes or HotUpdate.dll");
            return;
        }

        byte[] dllBytes = File.ReadAllBytes(dllPath);
        Assembly hotUpdateAssembly = Assembly.Load(dllBytes);

        BenchmarkRunner.Run(hotUpdateAssembly);

        MemorySnapshot afterWorkload = CaptureMemorySnapshot();
        Debug.Log(FormatSnapshotReport("After Workload with hybridclr", afterWorkload));
    }

    private void OnEnable()
    {
        Application.logMessageReceived += HandleUnityLog;
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= HandleUnityLog;
    }

    private void HandleUnityLog(string condition, string stackTrace, LogType type)
    {
        if (!showOnScreenReport)
        {
            return;
        }

        if (!IsBenchmarkLog(condition))
        {
            return;
        }

        AppendReport(condition);
    }

    private static bool IsBenchmarkLog(string message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return false;
        }

                return message.StartsWith("[Benchmark]") ||
                             message.StartsWith("--- Before Workload with hybridclr ---") ||
                             message.StartsWith("--- After Workload with hybridclr ---") ||
               message.StartsWith("HotUpdate dll not found");
    }

    private void AppendReport(string message)
    {
        onScreenReport += message + "\n\n";
    }

    private void OnGUI()
    {
        if (!showOnScreenReport)
        {
            return;
        }

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
        {
            normal = { textColor = Color.white },
            wordWrap = true
        };

        float panelWidth = Screen.width - 20f;
        float panelHeight = Screen.height - 20f;
        Rect panelRect = new Rect(10f, 10f, panelWidth, panelHeight);
        string content = string.IsNullOrEmpty(onScreenReport) ? "Waiting for benchmark output..." : onScreenReport;
        float textWidth = panelRect.width - 30f;
        float textHeight = panelRect.height - 50f;

        int fittedFontSize = Mathf.Max(minReportFontSize, reportFontSize);
        labelStyle.fontSize = fittedFontSize;

        while (fittedFontSize > minReportFontSize)
        {
            float contentHeight = labelStyle.CalcHeight(new GUIContent(content), textWidth);
            if (contentHeight <= textHeight)
            {
                break;
            }

            fittedFontSize--;
            labelStyle.fontSize = fittedFontSize;
        }

        GUI.Box(panelRect, "Benchmark Runner Logs");
        GUI.Label(new Rect(panelRect.x + 15f, panelRect.y + 30f, textWidth, textHeight), content, labelStyle);
    }

    private MemorySnapshot CaptureMemorySnapshot()
    {
        return new MemorySnapshot
        {
            AllocatedBytes = Profiler.GetTotalAllocatedMemoryLong(),
            ReservedBytes = Profiler.GetTotalReservedMemoryLong(),
            GcBytes = GC.GetTotalMemory(false)
        };
    }

    private string FormatSnapshotReport(string phase, MemorySnapshot snapshot)
    {
        return $"--- {phase} ---\n" +
            $"Allocated: {snapshot.AllocatedBytes / BytesPerMB:F2} MB\n" +
            $"Reserved: {snapshot.ReservedBytes / BytesPerMB:F2} MB\n" +
            $"GC: {snapshot.GcBytes / BytesPerMB:F2} MB";
    }

    private static string ResolveHotUpdateDllPath()
    {
        string bytesPath = Path.Combine(Application.streamingAssetsPath, "HotUpdate.dll.bytes");
        if (File.Exists(bytesPath))
        {
            return bytesPath;
        }

        string dllPath = Path.Combine(Application.streamingAssetsPath, "HotUpdate.dll");
        if (File.Exists(dllPath))
        {
            return dllPath;
        }

        return null;
    }
}
