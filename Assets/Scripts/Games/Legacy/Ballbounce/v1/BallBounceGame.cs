#if false
// Legacy archive — Ball Bounce v1 (stable). Not compiled.
// To restore: move to Assets/Scripts/Games/BallBounce/ and remove the #if false wrapper.
// Archive faulty files (BallBounceFaultyGame/Controller) back to Legacy/ballbounce_faulty/ first.

using System;
using UnityEngine;

namespace BallBounce
{
    public sealed class BallBounceGame : IGame
    {
        private BallBounceController controller;
        private bool isActive;

        public string GetGameName()
        {
            return "Ball Bounce";
        }

        public void Initialize()
        {
            var root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
            {
                throw new InvalidOperationException("BallBounce root prefab was not instantiated from AssetBundle.");
            }

            controller = root.GetComponentInChildren<BallBounceController>(true);
            if (controller == null)
            {
                controller = root.AddComponent<BallBounceController>();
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

#endif
