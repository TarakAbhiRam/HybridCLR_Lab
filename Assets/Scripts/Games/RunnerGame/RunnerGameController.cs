using UnityEngine;

namespace RunnerGame
{
    public sealed class RunnerGameController : MonoBehaviour
    {
        // Parallel arrays of AOT-native types only — no generic containers
        // with hot-update DLL types as parameters (IL2CPP AOT restriction).
        private Transform[]  trackedTransforms;
        private Vector3[]    initialPositions;
        private Quaternion[] initialRotations;
        private Vector3[]    initialScales;
        private bool[]       initialActives;

        private Rigidbody[] trackedBodies;
        private Vector3[]   initialVelocities;
        private Vector3[]   initialAngularVelocities;

        private bool running;
        private GameObject root;

        public void InitializeFromRoot(GameObject gameRoot)
        {
            root = gameRoot;
            WireComponents();
            CaptureInitialState();
        }

        // GameShell already attached all hot-update MonoBehaviours via manifest
        // component_bindings. This method only wires cross-component references
        // (fields that point to other components or GameObjects).
        private void WireComponents()
        {
            if (root == null) return;

            var transforms = root.GetComponentsInChildren<Transform>(true);

            Transform playerTransform = null;
            foreach (var t in transforms)
                if (t.gameObject.name == "Player") { playerTransform = t; break; }

            if (playerTransform == null) return;

            // RunnerPlayerController.rb
            var pc = playerTransform.GetComponent(typeof(RunnerPlayerController)) as RunnerPlayerController;
            if (pc != null) pc.rb = playerTransform.GetComponent<Rigidbody>();

            // RunnerCollisionHandler.playerscript
            var ch = playerTransform.GetComponent(typeof(RunnerCollisionHandler)) as RunnerCollisionHandler;
            if (ch != null) ch.playerscript = pc;

            // RunnerGameManager.completeLevelUI → LevelComplete GameObject
            foreach (var t in transforms)
            {
                if (t.gameObject.name == "GameManager")
                {
                    var gm = t.GetComponent(typeof(RunnerGameManager)) as RunnerGameManager;
                    if (gm != null)
                        foreach (var t2 in transforms)
                            if (t2.gameObject.name == "LevelComplete")
                            { gm.completeLevelUI = t2.gameObject; break; }
                    break;
                }
            }

            // RunnerCameraFollow.player  |  RunnerScoreDisplay.player + scoreText
            foreach (var t in transforms)
            {
                if (t.gameObject.name == "Main Camera")
                {
                    var cf = t.GetComponent(typeof(RunnerCameraFollow)) as RunnerCameraFollow;
                    if (cf != null) cf.player = playerTransform;
                }
                else if (t.gameObject.name == "Text (Legacy)")
                {
                    var sd = t.GetComponent(typeof(RunnerScoreDisplay)) as RunnerScoreDisplay;
                    if (sd != null)
                    {
                        sd.player    = playerTransform;
                        sd.scoreText = t.GetComponent<UnityEngine.UI.Text>();
                    }
                }
            }
        }

        public void SetRunning(bool value)
        {
            running = value;
            SetGameplayEnabled(value);
        }

        public void Tick()
        {
            if (!running)
            {
                return;
            }
        }

        public void ResetRun()
        {
            RestoreInitialState();

            var manager = RunnerGameManager.Instance;
            if (manager == null)
            {
                manager = FindObjectOfType(typeof(RunnerGameManager)) as RunnerGameManager;
            }
            if (manager != null)
            {
                manager.ResetState();
            }

            SetRunning(true);
        }

        private void CaptureInitialState()
        {
            if (root == null)
            {
                return;
            }

            trackedTransforms = root.GetComponentsInChildren<Transform>(true);
            int tCount = trackedTransforms.Length;
            initialPositions = new Vector3[tCount];
            initialRotations = new Quaternion[tCount];
            initialScales    = new Vector3[tCount];
            initialActives   = new bool[tCount];
            for (int i = 0; i < tCount; i++)
            {
                initialPositions[i] = trackedTransforms[i].localPosition;
                initialRotations[i] = trackedTransforms[i].localRotation;
                initialScales[i]    = trackedTransforms[i].localScale;
                initialActives[i]   = trackedTransforms[i].gameObject.activeSelf;
            }

            trackedBodies             = root.GetComponentsInChildren<Rigidbody>(true);
            int rCount                = trackedBodies.Length;
            initialVelocities         = new Vector3[rCount];
            initialAngularVelocities  = new Vector3[rCount];
            for (int i = 0; i < rCount; i++)
            {
                initialVelocities[i]        = trackedBodies[i].velocity;
                initialAngularVelocities[i] = trackedBodies[i].angularVelocity;
            }
        }

        private void RestoreInitialState()
        {
            if (trackedTransforms != null)
            {
                for (int i = 0; i < trackedTransforms.Length; i++)
                {
                    if (trackedTransforms[i] == null)
                    {
                        continue;
                    }
                    trackedTransforms[i].localPosition = initialPositions[i];
                    trackedTransforms[i].localRotation = initialRotations[i];
                    trackedTransforms[i].localScale    = initialScales[i];
                    trackedTransforms[i].gameObject.SetActive(initialActives[i]);
                }
            }

            if (trackedBodies != null)
            {
                for (int i = 0; i < trackedBodies.Length; i++)
                {
                    if (trackedBodies[i] == null)
                    {
                        continue;
                    }
                    trackedBodies[i].velocity        = initialVelocities[i];
                    trackedBodies[i].angularVelocity = initialAngularVelocities[i];
                    trackedBodies[i].Sleep();
                }
            }
        }

        private void SetGameplayEnabled(bool enabled)
        {
            if (root == null)
            {
                return;
            }

            foreach (var component in root.GetComponentsInChildren(typeof(RunnerPlayerController), true))
            {
                var playerController = component as RunnerPlayerController;
                if (playerController != null)
                {
                    playerController.enabled = enabled;
                }
            }

            foreach (var component in root.GetComponentsInChildren(typeof(RunnerCollisionHandler), true))
            {
                var collisionHandler = component as RunnerCollisionHandler;
                if (collisionHandler != null)
                {
                    collisionHandler.enabled = enabled;
                }
            }

            foreach (var component in root.GetComponentsInChildren(typeof(RunnerEndTrigger), true))
            {
                var endTrigger = component as RunnerEndTrigger;
                if (endTrigger != null)
                {
                    endTrigger.enabled = enabled;
                }
            }

            foreach (var component in root.GetComponentsInChildren(typeof(RunnerCameraFollow), true))
            {
                var follow = component as RunnerCameraFollow;
                if (follow != null)
                {
                    follow.enabled = enabled;
                }
            }

            foreach (var component in root.GetComponentsInChildren(typeof(RunnerScoreDisplay), true))
            {
                var score = component as RunnerScoreDisplay;
                if (score != null)
                {
                    score.enabled = enabled;
                }
            }
        }
    }
}
