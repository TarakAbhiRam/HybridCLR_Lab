using System;
using UnityEngine;

namespace Clicker
{
    public sealed class ClickerPrefabResolver : IGamePrefabResolver
    {
        public GameObject ResolveRootPrefab(AssetBundle assetBundle, GameManifest manifest)
        {
            if (assetBundle == null)
            {
                return null;
            }

            var requestedName = manifest == null ? null : manifest.prefab_name;
            if (string.IsNullOrWhiteSpace(requestedName))
            {
                requestedName = "ClickerRoot";
            }

            var direct = assetBundle.LoadAsset<GameObject>(requestedName);
            if (direct != null)
            {
                return direct;
            }

            foreach (var assetName in assetBundle.GetAllAssetNames())
            {
                if (assetName.EndsWith("/" + requestedName, StringComparison.OrdinalIgnoreCase) ||
                    assetName.EndsWith("/" + requestedName + ".prefab", StringComparison.OrdinalIgnoreCase) ||
                    assetName.Equals(requestedName, StringComparison.OrdinalIgnoreCase))
                {
                    return assetBundle.LoadAsset<GameObject>(assetName);
                }
            }

            return null;
        }
    }
}