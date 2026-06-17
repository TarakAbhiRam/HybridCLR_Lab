using System;
using UnityEngine;
using UnityEngine.Profiling;

public class ManagedMemoryStress : MonoBehaviour
{
    private const int ArraySize = 100000;
    private const float BytesPerMB = 1024f * 1024f;

    public bool showOnScreenReport = true;

    private Dummy[] dummyArray;
    private string[] stringArray;
    private int[] intArray;
    private object[] objectArray;
    private string onScreenReport = string.Empty;
    private Vector2 scrollPosition;

    private class Dummy
    {
        public int a;
        public string b;
    }

    private struct MemorySnapshot
    {
        public long AllocatedBytes;
        public long ReservedBytes;
        public long GcBytes;
    }

    private void Start()
    {
        onScreenReport = string.Empty;
        AppendReport(FormatSnapshotReport("Before Workload", CaptureMemorySnapshot()));

        dummyArray = new Dummy[ArraySize];
        stringArray = new string[ArraySize];
        intArray = new int[ArraySize];
        objectArray = new object[ArraySize];

        for (int i = 0; i < ArraySize; i++)
        {
            dummyArray[i] = new Dummy { a = i, b = "Test_" + i };
            stringArray[i] = "String_" + i;
            intArray[i] = i;
            objectArray[i] = dummyArray[i];
        }

        AppendReport(FormatSnapshotReport("After Workload", CaptureMemorySnapshot()));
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

    private void AppendReport(string report)
    {
        Debug.Log(report);

        if (showOnScreenReport)
        {
            onScreenReport += report + "\n\n";
        }
    }

    private void OnGUI()
    {
        if (!showOnScreenReport)
        {
            return;
        }

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 20;
        labelStyle.normal.textColor = Color.white;
        labelStyle.wordWrap = true;

        float panelWidth = Mathf.Min(900f, Screen.width - 20f);
        float panelHeight = Mathf.Min(Screen.height - 20f, 520f);
        Rect panelRect = new Rect(10f, 10f, panelWidth, panelHeight);
        Rect viewRect = new Rect(
            0f,
            0f,
            panelWidth - 40f,
            Mathf.Max(panelHeight - 30f, labelStyle.CalcHeight(new GUIContent(onScreenReport), panelWidth - 60f) + 20f));

        GUI.Box(panelRect, string.Empty);
        scrollPosition = GUI.BeginScrollView(
            new Rect(panelRect.x + 10f, panelRect.y + 10f, panelRect.width - 20f, panelRect.height - 20f),
            scrollPosition,
            viewRect);
        GUI.Label(new Rect(10f, 10f, viewRect.width - 20f, viewRect.height - 20f), onScreenReport, labelStyle);
        GUI.EndScrollView();
    }
}