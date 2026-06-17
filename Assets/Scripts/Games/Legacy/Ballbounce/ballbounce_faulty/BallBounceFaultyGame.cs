#if false
// Legacy archive — Ball Bounce Faulty version (ballbounce.asmdef build).
// To build ballbounce_faulty.dll:
//   1. Move this file + BallBounceFaultyController.cs to Assets/Scripts/Games/BallBounce/
//   2. Archive BallBounceV2Game.cs + BallBounceV2Controller.cs back here with #if false
//   3. HybridCLR → Generate → All → copy ScriptAssemblies/ballbounce.dll → Server/games/BallBounce/ballbounce_faulty.dll

using System;
using UnityEngine;

namespace BallBounce
{
    public sealed class BallBounceFaultyGame : IGame
    {
        private const float FreezeDelaySeconds = 5f;

        private BallBounceFaultyController controller;
        private bool isActive;
        private bool hasFrozen;
        private float freezeAtRealtime;

        public string GetGameName()
        {
            return "Ball Bounce (Faulty)";
        }

        public void Initialize()
        {
            var root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
            {
                throw new InvalidOperationException("BallBounce Faulty root prefab was not instantiated from AssetBundle.");
            }

            controller = root.GetComponentInChildren<BallBounceFaultyController>(true);
            if (controller == null)
            {
                controller = root.AddComponent<BallBounceFaultyController>();
            }
        }

        public void StartGame()
        {
            isActive = true;
            hasFrozen = false;
            freezeAtRealtime = Time.realtimeSinceStartup + FreezeDelaySeconds;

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

            if (!hasFrozen && Time.realtimeSinceStartup >= freezeAtRealtime)
            {
                hasFrozen = true;
                controller.FreezeSimulation();
                return;
            }

            if (!hasFrozen)
            {
                controller.Tick();
            }
        }

        public void EndGame()
        {
            isActive = false;
            hasFrozen = false;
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
