using System;
using UnityEngine;

namespace Clicker
{
    public sealed class ClickerV2Game : IGame
    {
        private bool isActive;
        private ClickerV2Controller controller;

        public string GetGameName()
        {
            return "Clicker v2";
        }

        public void Initialize()
        {
            var root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
                throw new InvalidOperationException("[ClickerV2] Root prefab not instantiated.");

            // RULE 4 — use typeof() overload, then cast
            var found = root.GetComponentsInChildren(typeof(ClickerV2Controller), true);
            controller = found != null && found.Length > 0 ? found[0] as ClickerV2Controller : null;

            if (controller == null)
            {
                // component_bindings may fail in Editor (type resolution race with Unity recompile).
                // Fall back to adding the component directly from hot-update context.
                Debug.LogWarning("[ClickerV2] ClickerV2Controller not added by component_bindings — adding manually as fallback.");
                controller = root.AddComponent(typeof(ClickerV2Controller)) as ClickerV2Controller;
            }

            if (controller == null)
                throw new InvalidOperationException("[ClickerV2] Could not obtain ClickerV2Controller even after fallback AddComponent.");

            controller.SetupFromRoot(root);
            Debug.Log("[ClickerV2] Initialized OK.");
        }

        public void StartGame()
        {
            isActive = true;
            controller.StartSession();
            Debug.Log("[ClickerV2] StartGame.");
        }

        public void UpdateGame()
        {
            // MonoBehaviour.Update() on ClickerV2Controller handles all per-frame logic.
            if (!isActive) return;
        }

        public void EndGame()
        {
            isActive = false;
            controller.EndSession();
            Debug.Log("[ClickerV2] EndGame.");
        }

        public bool IsGameActive()
        {
            return isActive;
        }
    }
}
