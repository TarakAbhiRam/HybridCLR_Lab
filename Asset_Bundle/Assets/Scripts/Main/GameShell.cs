using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

public class GameShell : MonoBehaviour
{
    [SerializeField] private string bundleUrl = "http://localhost:8000/hotupdate";
    [SerializeField] private string dllAssetName = "HotUpdate.dll.bytes";
    [SerializeField] private string fallbackDllAssetName = "HotUpdate.dll";
    [SerializeField] private string sphereAssetName = "Sphere";
    [SerializeField] private bool clearUnityCacheBeforeDownload = true;
    [SerializeField] private bool addCacheBusterQuery = true;

    private readonly GameLoader gameLoader = new GameLoader();
    private DownloadManager downloadManager;
    private bool isRunning;

    private void Awake()
    {
        PreventCodeStripping();
        downloadManager = GetComponent<DownloadManager>();
        if (downloadManager == null)
        {
            downloadManager = gameObject.AddComponent<DownloadManager>();
        }
    }

    public void RunTest5A()
    {
        if (isRunning)
        {
            return;
        }

        isRunning = true;
        StartCoroutine(RunTest5BRoutine());
    }

    public void RunTest5B()
    {
        if (isRunning)
        {
            return;
        }

        isRunning = true;
        StartCoroutine(RunTest5BRoutine());
    }

    private IEnumerator RunTest5BRoutine()
    {
        ScreenLogger.Section("TEST5B Prefab Before Assembly.Load");
        Debug.Log("TEST5B: Step 1/6 - Downloading bundle...");

        AssetBundle downloadedBundle = null;
        string downloadError = null;

        yield return StartCoroutine(downloadManager.DownloadAssetBundle(
            bundleUrl,
            (bundle, error) =>
            {
                downloadedBundle = bundle;
                downloadError = error;
            },
            clearUnityCacheBeforeDownload,
            addCacheBusterQuery));

        if (downloadedBundle == null)
        {
            Debug.Log($"TEST5B FAIL: Download failed. {downloadError}");
            isRunning = false;
            yield break;
        }

        Debug.Log("TEST5B: Step 2/6 - Bundle loaded successfully.");

        try
        {
            GameObject spherePrefab = downloadedBundle.LoadAsset<GameObject>(sphereAssetName);
            if (spherePrefab == null)
            {
                Debug.Log("TEST5B FAIL: Sphere prefab extracted failed.");
                yield break;
            }

            Debug.Log("TEST5B: Step 3/6 - Sphere prefab extracted.");

            GameObject spawnedSphere = Instantiate(spherePrefab, new Vector3(0f, 937f, -1957f), Quaternion.identity);
            if (spawnedSphere == null)
            {
                Debug.Log("TEST5B FAIL: Prefab instantiation failed.");
                yield break;
            }

            Debug.Log("TEST5B: Step 4/6 - Prefab instantiated BEFORE Assembly.Load.");

            // Snapshot component state before Assembly.Load.
            Component preLoadAttached = null;
            MonoBehaviour[] preLoadAll = spawnedSphere.GetComponents<MonoBehaviour>();
            for (int i = 0; i < preLoadAll.Length; i++)
            {
                MonoBehaviour mb = preLoadAll[i];
                string typeName = mb != null ? mb.GetType().Name : "<missing script>";
                string assemblyName = mb != null ? mb.GetType().Assembly.GetName().Name : "n/a";
                Debug.Log($"TEST5B diagnostic (pre-load) - component on sphere: {typeName} (assembly: {assemblyName})");
                if (mb != null && typeName == "BallController")
                {
                    preLoadAttached = mb;
                }
            }

            TextAsset dllAsset = downloadedBundle.LoadAsset<TextAsset>(dllAssetName);
            if (dllAsset == null)
            {
                dllAsset = downloadedBundle.LoadAsset<TextAsset>(fallbackDllAssetName);
            }

            if (dllAsset == null)
            {
                Debug.Log($"TEST5B FAIL: DLL asset '{dllAssetName}' or '{fallbackDllAssetName}' not found.");
                yield break;
            }

            byte[] dllBytes = new byte[dllAsset.bytes.Length];
            Buffer.BlockCopy(dllAsset.bytes, 0, dllBytes, 0, dllAsset.bytes.Length);

            DLLCache.Save("HotUpdate.dll", dllBytes);
            byte[] cachedBytes = DLLCache.Load("HotUpdate.dll");
            if (cachedBytes == null || cachedBytes.Length == 0)
            {
                Debug.Log("TEST5B FAIL: Cached DLL bytes are empty.");
                yield break;
            }

            Assembly hotAssembly = gameLoader.Load(cachedBytes);
            if (hotAssembly == null)
            {
                Debug.Log("TEST5B FAIL: Assembly.Load returned null.");
                yield break;
            }

            Debug.Log($"TEST5B: Step 5/6 - DLL extracted and loaded AFTER instantiation. Assembly: {hotAssembly.GetName().Name}");

            Component attached = null;
            MonoBehaviour[] all = spawnedSphere.GetComponents<MonoBehaviour>();
            for (int i = 0; i < all.Length; i++)
            {
                MonoBehaviour mb = all[i];
                string typeName = mb != null ? mb.GetType().Name : "<missing script>";
                string assemblyName = mb != null ? mb.GetType().Assembly.GetName().Name : "n/a";
                Debug.Log($"TEST5B diagnostic (post-load) - component on sphere: {typeName} (assembly: {assemblyName})");
                if (mb != null && typeName == "BallController")
                {
                    attached = mb;
                }
            }

            if (attached == null)
            {
                Debug.Log("TEST5B FAIL: Pre-attached BallController is missing on spawned prefab.");
                yield break;
            }

            Debug.Log($"TEST5B: Step 6/6 - Found pre-attached component after delayed load: {attached.GetType().FullName} (assembly: {attached.GetType().Assembly.GetName().Name})");
            if (preLoadAttached != null)
            {
                Debug.Log("TEST5B RESULT: Component was already alive before Assembly.Load and remained alive after load.");
            }
            else
            {
                Debug.Log("TEST5B RESULT: Component was not visible pre-load but is alive after Assembly.Load.");
            }
            Debug.Log("TEST5B PASS: Pre-attached HotUpdate MonoBehaviour survived delayed Assembly.Load ordering.");
        }
        catch (Exception ex)
        {
            Debug.Log($"TEST5B FAIL: Exception during test. {ex}");
        }
        finally
        {
            downloadedBundle.Unload(false);
            isRunning = false;
        }
    }

    private void PreventCodeStripping()
    {
        _ = typeof(PhysicMaterial);
        _ = typeof(SphereCollider);
        _ = typeof(Rigidbody);
    }
}
