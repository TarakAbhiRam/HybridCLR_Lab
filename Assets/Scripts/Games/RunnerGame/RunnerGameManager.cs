using UnityEngine;

namespace RunnerGame
{
    public sealed class RunnerGameManager : MonoBehaviour
    {
        public static RunnerGameManager Instance { get; private set; }

        public float restartDelay = 2f;
        public GameObject completeLevelUI;

        private bool gameHasEnded = false;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void EndGame()
        {
            if (gameHasEnded)
            {
                return;
            }
            gameHasEnded = true;
            Debug.Log("Game Over");
            Invoke(nameof(Restart), restartDelay);
        }

        public void CompleteLevel()
        {
            Debug.Log("Level Complete");
            if (completeLevelUI != null)
            {
                completeLevelUI.SetActive(true);
            }
        }

        public void ResetState()
        {
            gameHasEnded = false;
            if (completeLevelUI != null)
            {
                completeLevelUI.SetActive(false);
            }
        }

        public void ResetGame()
        {
            ResetState();
        }

        public void Restart()
        {
            var controller = FindObjectOfType(typeof(RunnerGameController)) as RunnerGameController;
            if (controller != null)
            {
                controller.ResetRun();
            }
        }
    }
}
