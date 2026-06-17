using UnityEngine;
using UnityEngine.UI;

namespace RunnerGame
{
    public sealed class RunnerScoreDisplay : MonoBehaviour
    {
        public Transform player;
        public Text scoreText;
        public float offset = 51.28f;

        private void Update()
        {
            if (player != null && scoreText != null)
            {
                scoreText.text = "Score: " + (player.position.z + offset).ToString("0");
            }
        }
    }
}
