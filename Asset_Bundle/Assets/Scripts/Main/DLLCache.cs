using System.IO;
using UnityEngine;

public static class DLLCache
{
    public static string Save(string fileName, byte[] bytes)
    {
        string path = Path.Combine(Application.persistentDataPath, fileName);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    public static byte[] Load(string fileName)
    {
        string path = Path.Combine(Application.persistentDataPath, fileName);
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }
}
