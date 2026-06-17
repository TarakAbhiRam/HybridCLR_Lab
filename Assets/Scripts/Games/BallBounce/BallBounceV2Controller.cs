using UnityEngine;
using UnityEngine.UI;

namespace BallBounce
{
    public sealed class BallBounceV2Controller : MonoBehaviour
    {
        [SerializeField] private float spawnHeight = 2.4f;
        [SerializeField] private float resetHeight = -6f;
        [SerializeField] private float launchX = 1.2f;
        [SerializeField] private float launchY = 6.4f;
        [SerializeField] private float bounciness = 1.0f;
        [SerializeField] private float moveForce = 20f;
        [SerializeField] private float orbitForceX = 4.2f;
        [SerializeField] private float orbitForceZ = 2.3f;

        private Transform ballTransform;
        private Rigidbody ballRigidbody;
        private Renderer ballRenderer;
        private bool running;
        private float orbitAngle;
        private int launchDirectionSign = 1;

        // ── Toon visuals ──
        private Material ballMatInstance;
        private static readonly Color BallBaseColor   = new Color(0.22f, 0.62f, 1.00f);
        private static readonly Color BallChargeColor = new Color(1.00f, 0.92f, 0.20f);

        // ── Score / streak ──
        private int bounceScore;
        private int bounceStreak;
        private Canvas  bbCanvas;
        private Text    scoreText;
        private Text    streakText;

        private void Awake()
        {
            var planeObject = FindBestCandidate(true);
            var ballObject = FindBestCandidate(false);

            if (planeObject == null)
            {
                planeObject = GameObject.CreatePrimitive(PrimitiveType.Plane);
                planeObject.name = "Plane";
                planeObject.transform.SetParent(transform, false);
                planeObject.transform.localPosition = Vector3.zero;
                planeObject.transform.localScale = new Vector3(10f, 1f, 10f);
            }

            if (ballObject == null)
            {
                ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ballObject.name = "Sphere";
                ballObject.transform.SetParent(transform, false);
                ballObject.transform.localPosition = new Vector3(0f, spawnHeight, 0f);
                ballObject.transform.localScale = Vector3.one * 0.68f;
            }

            ballTransform = ballObject.transform;
            ballRigidbody = ballObject.GetComponent<Rigidbody>();
            if (ballRigidbody == null)
            {
                ballRigidbody = ballObject.AddComponent<Rigidbody>();
            }

            var ballCollider = ballObject.GetComponent<Collider>();
            if (ballCollider == null)
            {
                ballCollider = ballObject.AddComponent<SphereCollider>();
            }

            var planeCollider = planeObject.GetComponent<Collider>();
            if (planeCollider == null)
            {
                planeCollider = planeObject.AddComponent<BoxCollider>();
            }

            ballRigidbody.useGravity = true;
            ballRigidbody.drag = 0.04f;
            ballRigidbody.angularDrag = 0.02f;
            ballRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            ballRigidbody.interpolation = RigidbodyInterpolation.Interpolate;

            var material = new PhysicMaterial("BallBounceV2")
            {
                bounciness = Mathf.Clamp01(bounciness),
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounceCombine = PhysicMaterialCombine.Maximum,
                frictionCombine = PhysicMaterialCombine.Minimum
            };

            ballCollider.material = material;
            planeCollider.material = material;
            Physics.bounceThreshold = 0f;

            ballRenderer = ballObject.GetComponent<Renderer>();
            BuildToonMaterials(planeObject, ballObject);
            BuildUI();

            // Attach a thin proxy script on the ball so Unity fires OnCollision* on it.
            // The controller is on the root GameObject, not the ball, so collision callbacks
            // would never reach the controller directly.
            var proxy = ballObject.AddComponent<BallCollisionProxy>();
            proxy.controller = this;

            ResetBall();
        }

        public void SetRunning(bool shouldRun)
        {
            running = shouldRun;
            if (running)
            {
                bounceScore  = 0;
                bounceStreak = 0;
                UpdateScoreUI();
                if (bbCanvas != null) bbCanvas.gameObject.SetActive(true);
                ResetBall();
            }
            else
            {
                if (bbCanvas != null) bbCanvas.gameObject.SetActive(false);
            }
        }

        public void Tick()
        {
            if (!running || ballTransform == null || ballRigidbody == null)
            {
                return;
            }

            HandleMovementInput();
            ApplyOrbitForce();

            if (ballMatInstance != null)
                ballMatInstance.color = BallBaseColor;

            if (ballTransform.localPosition.y < resetHeight) ResetBall();
        }

        private void HandleMovementInput()
        {
            var moveX = Input.GetAxisRaw("Horizontal");
            var moveZ = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(moveX) > 0.01f || Mathf.Abs(moveZ) > 0.01f)
            {
                ballRigidbody.AddForce(new Vector3(moveX * moveForce, 0f, moveZ * moveForce), ForceMode.Acceleration);
            }
        }

        private void ApplyOrbitForce()
        {
            orbitAngle += Time.deltaTime * 120f;
            var radians = orbitAngle * Mathf.Deg2Rad;
            var x = Mathf.Sin(radians) * launchDirectionSign * orbitForceX;
            var z = Mathf.Cos(radians * 0.85f) * orbitForceZ;
            ballRigidbody.AddForce(new Vector3(x, 0f, z), ForceMode.Acceleration);
        }

        private GameObject FindBestCandidate(bool isPlane)
        {
            var transforms = GetComponentsInChildren<Transform>(true);
            foreach (var t in transforms)
            {
                if (t == null || t == transform) continue;
                var lower = t.name.ToLowerInvariant();

                if (isPlane)
                {
                    if (lower.Contains("plane") || lower.Contains("ground") || lower.Contains("floor"))
                        return t.gameObject;
                }
                else
                {
                    if (lower.Contains("sphere") || lower.Contains("ball"))
                        return t.gameObject;
                }
            }

            foreach (var t in transforms)
            {
                if (t == null || t == transform) continue;
                if (isPlane && (t.GetComponent<BoxCollider>() != null || t.GetComponent<MeshCollider>() != null)) return t.gameObject;
                if (!isPlane && t.GetComponent<SphereCollider>() != null) return t.gameObject;
            }

            return null;
        }

        private void ResetBall()
        {
            if (ballTransform == null || ballRigidbody == null) return;

            bounceStreak = 0;
            UpdateScoreUI();

            launchDirectionSign = Random.value > 0.5f ? 1 : -1;
            var randomX = launchX * launchDirectionSign * (0.7f + Random.value * 0.6f);
            ballTransform.localPosition = new Vector3(0f, spawnHeight, 0f);
            ballTransform.localRotation = Quaternion.identity;
            ballRigidbody.velocity = new Vector3(randomX, launchY, Random.Range(-0.7f, 0.7f));
            ballRigidbody.angularVelocity = Vector3.zero;
            orbitAngle = Random.value * 360f;
        }

        // Called by BallCollisionProxy on the ball child object
        public void OnBallCollisionEnter(Collision collision)
        {
            if (!running || collision == null) return;
            launchDirectionSign = -launchDirectionSign;

            for (var i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.35f)
                {
                    bounceStreak++;
                    bounceScore += Mathf.Min(bounceStreak, 5);
                    UpdateScoreUI();
                    break;
                }
            }
        }

        public void OnBallCollisionStay(Collision collision) { }
        public void OnBallCollisionExit() { }

        private void OnCollisionEnter(Collision collision) { }  // disabled — proxy handles this
        private void OnCollisionStay(Collision collision)  { }  // disabled — proxy handles this
        private void OnCollisionExit(Collision collision)  { }  // disabled — proxy handles this

        private void OnDestroy()
        {
            if (ballMatInstance != null) Destroy(ballMatInstance);
        }

        // ─────────────────────────────────────────────────────────────────────────
        // Visual setup
        // ─────────────────────────────────────────────────────────────────────────

        private void BuildToonMaterials(GameObject planeObj, GameObject ballObj)
        {
            // Reuse the same Resources folder as Clicker — no extra files needed
            var platformMat = Resources.Load<Material>("ClickerAssets/ClickerMat_Platform");
            var ballBaseMat = Resources.Load<Material>("ClickerAssets/ClickerMat_2_Azure");

            if (platformMat != null)
            {
                var rend = planeObj.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = platformMat;
            }

            if (ballBaseMat != null)
            {
                // Instance material so charge colour lerp never mutates the shared asset
                ballMatInstance = new Material(ballBaseMat);
                ballMatInstance.color = BallBaseColor;
                if (ballRenderer != null) ballRenderer.sharedMaterial = ballMatInstance;
            }
            else if (ballRenderer != null)
            {
                ballRenderer.material.color = BallBaseColor;
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        // UI
        // ─────────────────────────────────────────────────────────────────────────

        private void BuildUI()
        {
            var canvasGO = new GameObject("BallBounceCanvas");
            canvasGO.transform.SetParent(transform, false);

            bbCanvas              = canvasGO.AddComponent<Canvas>();
            bbCanvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            bbCanvas.sortingOrder = 500;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight  = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                var esGO = new GameObject("EventSystem");
                esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // ── Score pill — top centre ──
            var cardGO  = new GameObject("ScoreCard", typeof(RectTransform));
            cardGO.transform.SetParent(canvasGO.transform, false);
            var cardImg   = cardGO.AddComponent<Image>();
            cardImg.color = new Color(0f, 0f, 0f, 0.62f);
            var cardRt    = cardGO.GetComponent<RectTransform>();
            cardRt.anchorMin        = new Vector2(0.5f, 1f);
            cardRt.anchorMax        = new Vector2(0.5f, 1f);
            cardRt.pivot            = new Vector2(0.5f, 1f);
            cardRt.anchoredPosition = new Vector2(0f, -18f);
            cardRt.sizeDelta        = new Vector2(340f, 110f);

            var title = MakeBBText(cardGO.transform, "BounceTitle", font, 20,
                new Color(0.75f, 0.75f, 0.75f), FontStyle.Normal);
            title.text      = "BOUNCES";
            title.alignment = TextAnchor.UpperCenter;
            var tr = title.rectTransform;
            tr.anchorMin        = new Vector2(0f, 1f);
            tr.anchorMax        = new Vector2(1f, 1f);
            tr.pivot            = new Vector2(0.5f, 1f);
            tr.anchoredPosition = new Vector2(0f, -10f);
            tr.sizeDelta        = new Vector2(0f, 30f);

            scoreText = MakeBBText(cardGO.transform, "ScoreNumber", font, 56,
                new Color(0.22f, 0.62f, 1.00f), FontStyle.Bold);
            scoreText.alignment = TextAnchor.LowerCenter;
            var sr = scoreText.rectTransform;
            sr.anchorMin = new Vector2(0f, 0f);
            sr.anchorMax = new Vector2(1f, 1f);
            sr.pivot     = new Vector2(0.5f, 0.5f);
            sr.offsetMin = new Vector2(8f, 6f);
            sr.offsetMax = new Vector2(-8f, -30f);

            // ── Streak pill — top right ──
            var streakGO  = new GameObject("StreakCard", typeof(RectTransform));
            streakGO.transform.SetParent(canvasGO.transform, false);
            var streakImg = streakGO.AddComponent<Image>();
            streakImg.color = new Color(0f, 0f, 0f, 0.55f);
            var stRt = streakGO.GetComponent<RectTransform>();
            stRt.anchorMin        = new Vector2(1f, 1f);
            stRt.anchorMax        = new Vector2(1f, 1f);
            stRt.pivot            = new Vector2(1f, 1f);
            stRt.anchoredPosition = new Vector2(-18f, -18f);
            stRt.sizeDelta        = new Vector2(180f, 70f);

            streakText = MakeBBText(streakGO.transform, "StreakLabel", font, 24,
                new Color(0.75f, 0.75f, 0.75f), FontStyle.Bold);
            streakText.text      = "×1";
            streakText.alignment = TextAnchor.MiddleCenter;
            var stxt = streakText.rectTransform;
            stxt.anchorMin = Vector2.zero;
            stxt.anchorMax = Vector2.one;
            stxt.offsetMin = Vector2.zero;
            stxt.offsetMax = Vector2.zero;

            // ── Controls hint — bottom centre ──
            var hint = MakeBBText(canvasGO.transform, "HintLabel", font, 17,
                new Color(0.80f, 0.80f, 0.80f), FontStyle.Italic);
            hint.text      = "WASD = move";
            hint.alignment = TextAnchor.LowerCenter;
            var hr = hint.rectTransform;
            hr.anchorMin        = new Vector2(0.5f, 0f);
            hr.anchorMax        = new Vector2(0.5f, 0f);
            hr.pivot            = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 18f);
            hr.sizeDelta        = new Vector2(700f, 36f);

            bbCanvas.gameObject.SetActive(false);
            UpdateScoreUI();
        }

        private void UpdateScoreUI()
        {
            if (scoreText != null)
                scoreText.text = bounceScore.ToString();

            if (streakText != null)
            {
                int m = Mathf.Min(bounceStreak, 5);
                streakText.text  = "×" + m;
                streakText.color = m >= 5
                    ? new Color(1.00f, 0.35f, 0.10f)   // max → orange-red
                    : m >= 3
                        ? new Color(1.00f, 0.92f, 0.20f)  // high → gold
                        : new Color(0.75f, 0.75f, 0.75f); // low → grey
            }
        }

        private static Text MakeBBText(Transform parent, string name, Font font,
            int size, Color color, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t       = go.AddComponent<Text>();
            t.font      = font;
            t.fontSize  = size;
            t.color     = color;
            t.fontStyle = style;
            return t;
        }

    }

    // ──────────────────────────────────────────────────────────────────────────
    // Proxy — lives on the ball child so OnCollision* actually fires for the ball.
    // ──────────────────────────────────────────────────────────────────────────
    public sealed class BallCollisionProxy : MonoBehaviour
    {
        public BallBounceV2Controller controller;

        private void OnCollisionEnter(Collision c) { if (controller != null) controller.OnBallCollisionEnter(c); }
        private void OnCollisionStay(Collision c)  { if (controller != null) controller.OnBallCollisionStay(c); }
        private void OnCollisionExit(Collision c)  { if (controller != null) controller.OnBallCollisionExit(); }
    }
}
