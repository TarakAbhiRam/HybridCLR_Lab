using System.Reflection;

public class GameLoader
{
    private Assembly hotUpdateAssembly;

    public Assembly Load(byte[] dllBytes)
    {
        hotUpdateAssembly = Assembly.Load(dllBytes);
        return hotUpdateAssembly;
    }

    public Assembly GetHotUpdateAssembly()
    {
        return hotUpdateAssembly;
    }
}
