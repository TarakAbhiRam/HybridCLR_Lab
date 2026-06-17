using System;
using UnityEngine;

namespace ColorBurst
{
    public sealed class ColorBurstPrefabResolver : IGamePrefabResolver
    {
        public GameObject ResolveRootPrefab(AssetBundle assetBundle, GameManifest manifest)
        {
            if (assetBundle == null) return null;

            var requestedName = (manifest == null || string.IsNullOrWhiteSpace(manifest.prefab_name))
                ? "ColorBurstRoot"
                : manifest.prefab_name;

            var direct = assetBundle.LoadAsset<GameObject>(requestedName);
            if (direct != null) return direct;

            foreach (var assetName in assetBundle.GetAllAssetNames())
            {
                if (assetName.EndsWith("/" + requestedName, StringComparison.OrdinalIgnoreCase) ||
                    assetName.EndsWith("/" + requestedName + ".prefab", StringComparison.OrdinalIgnoreCase) ||
                    assetName.Equals(requestedName, StringComparison.OrdinalIgnoreCase))
                    return assetBundle.LoadAsset<GameObject>(assetName);
            }

            return null;
        }
    }
}
