using System;
using UnityEngine;

namespace ColorBurst
{
    public sealed class ColorBurstGame : IGame
    {
        private ColorBurstController _controller;
        private bool _active;

        public string GetGameName() => "Color Burst";

        public void Initialize()
        {
            var root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
                throw new InvalidOperationException("ColorBurst: root prefab not found.");

            _controller = root.GetComponentInChildren<ColorBurstController>(true);
            if (_controller == null)
                _controller = root.AddComponent<ColorBurstController>();
        }

        public void StartGame()
        {
            _active = true;
            _controller?.SetRunning(true);
        }

        public void UpdateGame()
        {
            if (!_active || _controller == null) return;
            _controller.Tick();
        }

        public void EndGame()
        {
            _active = false;
            _controller?.SetRunning(false);
        }

        public bool IsGameActive() => _active;
    }
}
