using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using TMPro;

public class SignatureTestShell : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI debugText;
    private string logContent = "";

    private void Log(string message)
    {
        Debug.Log(message);
        logContent += message + "\n";
        if (debugText != null) debugText.text = logContent;
    }

    void Start()
    {
        Log("=======================================");
        Log("[SignatureTestShell] Test Starting...✅");
        Log("=======================================");

        Assembly testAssembly = LoadAssembly();
        if(testAssembly == null) return;

        IMethodChangeTest game = FindGame(testAssembly);
        if(game == null) return;

        game.SetLogger(Log);
        CallGetGameName(game);
        CallInitialize(game);
        CallStartGame(game);
        CallConfigure(game);

        Log("=======================================");
        Log("[SignatureTestShell] Done.Check Results above✅");
    }

    Assembly LoadAssembly()
    {
        try
        {
            string path = Path.Combine(Application.streamingAssetsPath, "HotUpdate.dll.bytes");            byte[] dllBytes = File.ReadAllBytes(path);
            Assembly assembly = Assembly.Load(dllBytes);
            Log($"[SignatureTestShell] ✅ Assembly loaded: {assembly.FullName}");
            return assembly;
        }
        catch (Exception e)
        {
            Log($"[SignatureTestShell] ❌ Assembly.Load failed: {e.Message}");
            return null;
        }
    }
     IMethodChangeTest FindGame(Assembly assembly)
    {
        try
        {
            Type gameType = assembly.GetType("MethodChangesGame");
            IMethodChangeTest instance = (IMethodChangeTest)Activator.CreateInstance(gameType);
            Log("[SignatureTestShell] ✅ MethodChangesGame instantiated.");
            return instance;
        }
        catch (Exception e)
        {
            Log($"[SignatureTestShell] ❌ Instantiation failed: {e.Message}");
            return null;
        }
    }

    void CallGetGameName(IMethodChangeTest game)
    {
        try
        {
            string name = game.GetGameName();
            Log($"[SignatureTestShell] ✅ GetGameName() returned: '{name}'");
        }
        catch (Exception e)
        {
            Log($"[SignatureTestShell] ❌ GetGameName() threw: {e.GetType().Name} — {e.Message}");
        }
    }

    void CallInitialize(IMethodChangeTest game)
    {
        try
        {
            game.Initialize();
            Log("[SignatureTestShell] ✅ Initialize() completed.");
        }
        catch (Exception e)
        {
            Log($"[SignatureTestShell] ❌ Initialize() threw: {e.GetType().Name} — {e.Message}");
        }
    }

    void CallConfigure(IMethodChangeTest game)
    {
        try
        {
            game.Configure(5);
            Log("[SignatureTestShell] ✅ Configure(5) completed.");
        }
        catch (Exception e)
        {
            Log($"[SignatureTestShell] ❌ Configure(5) threw: {e.GetType().Name} — {e.Message}");
        }
    }

    void CallStartGame(IMethodChangeTest game)
    {
        try
        {
            game.StartGame();
            Log("[SignatureTestShell] ✅ StartGame() completed.");
        }
        catch (Exception e)
        {
            Log($"[SignatureTestShell] ❌ StartGame() threw: {e.GetType().Name} — {e.Message}");
        }
    }
}
