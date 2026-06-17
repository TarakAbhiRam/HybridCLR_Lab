using UnityEngine;

namespace RunnerGame
{
    public sealed class RunnerCameraFollow : MonoBehaviour
    {
        public Transform player;
        public Vector3 offset = new Vector3(0f, 1f, -4f);

        private void Update()
        {
            if (player != null)
            {
                transform.position = player.position + offset;
            }
        }
    }
}
