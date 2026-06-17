using System;
using UnityEngine;

namespace RunnerGame
{
    public sealed class RunnerGameGame : IGame
    {
        private RunnerGameController controller;
        private bool isActive;

        public string GetGameName()
        {
            return "Runner Game";
        }

        public void Initialize()
        {
            var root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
            {
                throw new InvalidOperationException("RunnerGame root prefab was not instantiated from AssetBundle.");
            }

            controller = root.GetComponentInChildren(typeof(RunnerGameController), true) as RunnerGameController;
            if (controller == null)
            {
                controller = root.AddComponent(typeof(RunnerGameController)) as RunnerGameController;
            }

            if (controller == null)
            {
                throw new InvalidOperationException("RunnerGameController could not be resolved from root prefab.");
            }

            controller.InitializeFromRoot(root);
        }

        public void StartGame()
        {
            isActive = true;
            if (controller != null)
            {
                controller.SetRunning(true);
            }
        }

        public void UpdateGame()
        {
            if (!isActive || controller == null)
            {
                return;
            }

            controller.Tick();
        }

        public void EndGame()
        {
            isActive = false;
            if (controller != null)
            {
                controller.SetRunning(false);
            }
        }

        public bool IsGameActive()
        {
            return isActive;
        }
    }
}
