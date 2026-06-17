using System;
using UnityEngine;
using UnityEngine.Profiling;

public class FallingCubeSpawner : MonoBehaviour
{
    public int cubeCount = 3000;
    public float spawnHeight = 20f;
    public float spacing = 1.1f;
    public int gridWidth = 60;
    public bool showOnScreenReport = false;

    private const float BytesPerMB = 1024f * 1024f;
    private string onScreenReport = string.Empty;
    private Material runtimeMaterial;

    private void Start()
    {
        runtimeMaterial = CreateRuntimeMaterial();
        onScreenReport = string.Empty;
        LogMemoryStats("Before Spawn");
        CreateGroundPlane();
        SpawnCubes();
        LogMemoryStats("After Spawn");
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

    private void LogMemoryStats(string phase)
    {
        float allocatedMb = Profiler.GetTotalAllocatedMemoryLong() / BytesPerMB;
        float reservedMb = Profiler.GetTotalReservedMemoryLong() / BytesPerMB;
        float gcMb = GC.GetTotalMemory(false) / BytesPerMB;

        string report = $"--- {phase} ---\nAllocated: {allocatedMb:F2} MB\nReserved: {reservedMb:F2} MB\nGC: {gcMb:F2} MB";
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
        labelStyle.fontSize = 24;
        labelStyle.normal.textColor = Color.white;
        labelStyle.wordWrap = true;

        float panelHeight = Mathf.Min(360f, Screen.height - 20f);
        GUI.Box(new Rect(10f, 10f, Screen.width - 20f, panelHeight), string.Empty);
        GUI.Label(new Rect(20f, 20f, Screen.width - 40f, panelHeight - 20f), onScreenReport, labelStyle);
    }
}
