using UnityEngine;

namespace RunnerGame
{
    public sealed class RunnerCollisionHandler : MonoBehaviour
    {
        // Keep legacy field name to preserve serialized wiring during migration.
        public RunnerPlayerController playerscript;

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.collider.CompareTag("Obstacle"))
            {
                if (playerscript != null)
                {
                    playerscript.enabled = false;
                }

                Debug.Log("We hit an obstacle");
                var manager = RunnerGameManager.Instance;
                if (manager == null)
                {
                    manager = FindObjectOfType(typeof(RunnerGameManager)) as RunnerGameManager;
                }
                if (manager != null)
                {
                 
                    manager.EndGame();
                }
            }
        }

        
    }
}
