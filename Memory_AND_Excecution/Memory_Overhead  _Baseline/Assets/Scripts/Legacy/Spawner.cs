using System;
using UnityEngine;
using UnityEngine.Profiling;

public class Spawner : MonoBehaviour
{
    private string memoryStats = "";

    void Start()
    {
        const long BytesPerMB = 1024 * 1024;

        // Log memory before spawn
        Debug.Log("--- Before Spawn ---");
        Debug.Log($"Allocated: {Profiler.GetTotalAllocatedMemoryLong() / BytesPerMB} MB");
        Debug.Log($"Reserved: {Profiler.GetTotalReservedMemoryLong() / BytesPerMB} MB");
        Debug.Log($"GC: {GC.GetTotalMemory(false) / BytesPerMB} MB");

        long allocBefore = Profiler.GetTotalAllocatedMemoryLong();
        long reserveBefore = Profiler.GetTotalReservedMemoryLong();
        long gcBefore = GC.GetTotalMemory(false);

        // Spawn cube
        GameObject.CreatePrimitive(PrimitiveType.Cube);

        // Log memory after spawn
        Debug.Log("--- After Spawn ---");
        Debug.Log($"Allocated: {Profiler.GetTotalAllocatedMemoryLong() / BytesPerMB} MB");
        Debug.Log($"Reserved: {Profiler.GetTotalReservedMemoryLong() / BytesPerMB} MB");
        Debug.Log($"GC: {GC.GetTotalMemory(false) / BytesPerMB} MB");

        long allocAfter = Profiler.GetTotalAllocatedMemoryLong();
        long reserveAfter = Profiler.GetTotalReservedMemoryLong();
        long gcAfter = GC.GetTotalMemory(false);

        // Format stats for on-screen display
        memoryStats = $"--- Before Spawn ---\n" +
            $"Allocated: {allocBefore / BytesPerMB} MB\n" +
            $"Reserved: {reserveBefore / BytesPerMB} MB\n" +
            $"GC: {gcBefore / BytesPerMB} MB\n\n" +
            $"--- After Spawn ---\n" +
            $"Allocated: {allocAfter / BytesPerMB} MB\n" +
            $"Reserved: {reserveAfter / BytesPerMB} MB\n" +
            $"GC: {gcAfter / BytesPerMB} MB";
    }

    void OnGUI()
    {
        // Draw dark background box - full screen width and tall enough for content
        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), "");
        
        // Create larger text style
        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 40;
        labelStyle.normal.textColor = Color.white;
        labelStyle.wordWrap = true;
        labelStyle.alignment = TextAnchor.UpperLeft;
        
        // Draw text with padding - centered on screen
        GUI.Label(new Rect(60, 100, Screen.width - 120, Screen.height - 200), memoryStats, labelStyle);
    }
}
