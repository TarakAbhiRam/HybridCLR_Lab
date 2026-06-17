using System;
using UnityEngine;

namespace BallBounce
{
    public sealed class BallBounceV2Game : IGame
    {
        private BallBounceV2Controller controller;
        private bool isActive;

        public string GetGameName()
        {
            return "Ball Bounce V2";
        }

        public void Initialize()
        {
            var root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
            {
                throw new InvalidOperationException("BallBounce V2 root prefab was not instantiated from AssetBundle.");
            }

            controller = root.GetComponentInChildren<BallBounceV2Controller>(true);
            if (controller == null)
            {
                controller = root.AddComponent<BallBounceV2Controller>();
            }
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
