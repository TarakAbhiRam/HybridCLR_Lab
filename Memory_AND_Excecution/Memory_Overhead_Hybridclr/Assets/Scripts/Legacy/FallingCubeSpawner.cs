using System;
using UnityEngine;
using UnityEngine.Profiling;

public class FallingCubeSpawner : MonoBehaviour
{
    public int cubeCount = 10000;
    public float spawnHeight = 20f;
    public float spacing = 1.5f;
    public int gridWidth = 30;
    public bool showOnScreenReport = true;

    private const float BytesPerMB = 1024f * 1024f;
    private const float BytesPerKB = 1024f;
    private string onScreenReport = string.Empty;
    private Material runtimeMaterial;
    private Vector2 scrollPosition;

    private struct MemorySnapshot
    {
        public long AllocatedBytes;
        public long ReservedBytes;
        public long GcBytes;
    }

    private void Start()
    {
        runtimeMaterial = CreateRuntimeMaterial();
        onScreenReport = string.Empty;

        MemorySnapshot beforeSpawn = CaptureMemorySnapshot();
        AppendReport(FormatSnapshotReport("Before Spawn", beforeSpawn));
        CreateGroundPlane();
        SpawnCubes();

        MemorySnapshot afterSpawn = CaptureMemorySnapshot();
        AppendReport(FormatSnapshotReport("After Spawn", afterSpawn));
        AppendReport(FormatInferenceReport(beforeSpawn, afterSpawn));
    }

    private Material CreateRuntimeMaterial()
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Legacy Shaders/Diffuse");
        }

        if (shader == null)
        {
            Debug.LogWarning("No compatible runtime shader found. Objects may appear pink in build.");
            return null;
        }

        return new Material(shader);
    }

    private void CreateGroundPlane()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";

        if (runtimeMaterial != null)
        {
            Renderer renderer = ground.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material = runtimeMaterial;
            }
        }

        int width = Mathf.Max(1, gridWidth);
        int rows = Mathf.CeilToInt((float)cubeCount / width);
        float xSpan = Mathf.Max(0f, (width - 1) * spacing) + ((rows > 1) ? spacing * 0.5f : 0f);
        float zSpan = Mathf.Max(0f, (rows - 1) * spacing);
        float requiredSize = Mathf.Max(Mathf.Max(xSpan, zSpan) + (spacing * 2f), 10f);
        float planeScale = requiredSize / 10f;
        ground.transform.localScale = new Vector3(planeScale, 1f, planeScale);
        ground.transform.position = Vector3.zero;
    }

    private void SpawnCubes()
    {
        int width = Mathf.Max(1, gridWidth);
        int rows = Mathf.CeilToInt((float)cubeCount / width);
        float xSpan = Mathf.Max(0f, (width - 1) * spacing) + ((rows > 1) ? spacing * 0.5f : 0f);
        float zSpan = Mathf.Max(0f, (rows - 1) * spacing);
        float startX = -xSpan * 0.5f;
        float startZ = -zSpan * 0.5f;

        for (int i = 0; i < cubeCount; i++)
        {
            int row = i / width;
            int col = i % width;
            float rowOffset = (row % 2 == 0) ? 0f : spacing * 0.5f;

            Vector3 position = new Vector3(
                startX + (col * spacing) + rowOffset,
                spawnHeight + (row * 0.25f),
                startZ + (row * spacing));

            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position = position;

            if (runtimeMaterial != null)
            {
                Renderer renderer = cube.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material = runtimeMaterial;
                }
            }

            cube.AddComponent<Rigidbody>();
        }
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
        return $"--- {phase} with hybridclr ---\n" +
            $"Allocated: {snapshot.AllocatedBytes / BytesPerMB:F2} MB\n" +
            $"Reserved: {snapshot.ReservedBytes / BytesPerMB:F2} MB\n" +
            $"GC: {snapshot.GcBytes / BytesPerMB:F2} MB";
    }

    private string FormatInferenceReport(MemorySnapshot beforeSpawn, MemorySnapshot afterSpawn)
    {
        long allocatedDelta = afterSpawn.AllocatedBytes - beforeSpawn.AllocatedBytes;
        long reservedDelta = afterSpawn.ReservedBytes - beforeSpawn.ReservedBytes;
        long gcDelta = afterSpawn.GcBytes - beforeSpawn.GcBytes;

        float allocatedPerCubeKb = cubeCount > 0 ? (allocatedDelta / BytesPerKB) / cubeCount : 0f;
        float reservedPerCubeKb = cubeCount > 0 ? (reservedDelta / BytesPerKB) / cubeCount : 0f;

        return "--- Inference with hybridclr ---\n" +
            $"Allocated Delta: {allocatedDelta / BytesPerMB:F2} MB\n" +
            $"Reserved Delta: {reservedDelta / BytesPerMB:F2} MB\n" +
            $"GC Delta: {gcDelta / BytesPerMB:F2} MB\n" +
            $"Allocated Per Cube: {allocatedPerCubeKb:F2} KB\n" +
            $"Reserved Per Cube: {reservedPerCubeKb:F2} KB\n" +
            $"Interpretation: Spawning {cubeCount} cubes added approximately {allocatedDelta / BytesPerMB:F2} MB allocated memory.";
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
        Rect viewRect = new Rect(0f, 0f, panelWidth - 40f, Mathf.Max(panelHeight - 30f, labelStyle.CalcHeight(new GUIContent(onScreenReport), panelWidth - 60f) + 20f));

        GUI.Box(panelRect, string.Empty);
        scrollPosition = GUI.BeginScrollView(
            new Rect(panelRect.x + 10f, panelRect.y + 10f, panelRect.width - 20f, panelRect.height - 20f),
            scrollPosition,
            viewRect);
        GUI.Label(new Rect(10f, 10f, viewRect.width - 20f, viewRect.height - 20f), onScreenReport, labelStyle);
        GUI.EndScrollView();
    }
}
