using UnityEngine;

namespace RunnerGame
{
    public sealed class RunnerEndTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            var manager = RunnerGameManager.Instance;
            if (manager == null)
            {
                manager = FindObjectOfType(typeof(RunnerGameManager)) as RunnerGameManager;
            }
            if (manager != null)
            {
                manager.CompleteLevel();
            }
        }
    }
}
