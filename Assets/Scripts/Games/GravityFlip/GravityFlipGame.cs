using System;
using UnityEngine;

namespace GravityFlip
{
    public sealed class GravityFlipGame : IGame
    {
        private GravityFlipController _controller;
        private bool _active;

        public string GetGameName() => "Gravity Flip";

        public void Initialize()
        {
            var root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
                throw new InvalidOperationException("GravityFlip: root prefab not found.");

            _controller = root.GetComponentInChildren<GravityFlipController>(true);
            if (_controller == null)
                _controller = root.AddComponent<GravityFlipController>();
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
