using UnityEngine;

public interface IGamePrefabResolver
{
    GameObject ResolveRootPrefab(AssetBundle assetBundle, GameManifest manifest);
}
