using UnityEngine;

namespace RunnerGame
{
    public sealed class RunnerPlayerController : MonoBehaviour
    {
        public float forwardforce = 2000f;
        public float sidewaysforce = 500f;
        public Rigidbody rb;

        // Recorded on Start so the fall threshold is relative to wherever
        // the game is positioned in the host app's world space.
        private float initialY;

        private void Start()
        {
            initialY = rb != null ? rb.position.y : transform.position.y;
            if (rb != null)
            {
                rb.AddForce(0f, 20f, 200f);
            }
        }

        private void FixedUpdate()
        {
            if (rb == null)
            {
                return;
            }

            rb.AddForce(0f, 0f, forwardforce * Time.deltaTime);

            if (Input.GetKey("d"))
            {
                rb.AddForce(sidewaysforce * Time.deltaTime, 0f, 0f, ForceMode.VelocityChange);
            }

            if (Input.GetKey("a"))
            {
                rb.AddForce(-sidewaysforce * Time.deltaTime, 0f, 0f, ForceMode.VelocityChange);
            }

            // Use relative threshold — absolute world Y breaks when the host
            // instantiates the prefab under a container with a Y offset.
            if (rb.position.y < initialY - 5f)
            {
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
