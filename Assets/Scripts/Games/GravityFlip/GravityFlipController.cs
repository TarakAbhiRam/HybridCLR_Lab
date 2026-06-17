using UnityEngine;
using UnityEngine.UI;
using GameCommons;

namespace GravityFlip
{
    /// <summary>
    /// GravityFlip — a white ball on a stark grey/white platform.
    /// WASD flips gravity direction (up/down/left/right).
    /// Score = number of gravity flips before the ball falls off.
    /// The SharedScorePillar (from game_commons.dll) stands in the corner.
    /// Visually minimal — bright white/grey, no dark room, opposite of ColorBurst.
    /// </summary>
    public sealed class GravityFlipController : MonoBehaviour
    {
        // ── Config ───────────────────────────────────────────────────────────────
        private const float PlatformSize  = 10f;
        private const float WallHeight    = 7f;
        private const float BallSpawnY    = 1.2f;
        private const float ResetY        = -8f;
        private const float GravityMag    = 14f;

        // ── State ────────────────────────────────────────────────────────────────
        private const float GameDuration = 20f;

        private bool  _running;
        private bool  _gameOver;
        private int   _flipCount;
        private int   _wallHits;   // wall/ceiling/floor collision points
        private float _timeLeft;

        private Transform  _ballTransform;  // primary (null-check guard)
        private Rigidbody  _ballRb;
        private readonly System.Collections.Generic.List<Transform>  _ballTransforms = new System.Collections.Generic.List<Transform>();
        private readonly System.Collections.Generic.List<Rigidbody>  _ballRbs        = new System.Collections.Generic.List<Rigidbody>();
        private Vector3    _currentGravity = new Vector3(0f, -GravityMag, 0f);

        private SharedScorePillar _pillar;

        // UI
        private Text _directionLabel;
        private Text _hudScore;
        private Text _hudBreakdown; // flips + hits sub-line
        private Text _hudTimer;
        private Text _hudGameOver;

        private void Awake()
        {
            BuildArena();
            BuildBall();
            _pillar = gameObject.AddComponent<SharedScorePillar>();
            // Disable the pillar's own score overlay — GravityFlip has its own HUD
            var pillarCanvas = _pillar.GetComponentInChildren<Canvas>();
            if (pillarCanvas != null) pillarCanvas.gameObject.SetActive(false);
            BuildUI();
        }

        public void SetRunning(bool run)
        {
            _running = run;
            if (run)
            {
                _flipCount      = 0;
                _wallHits       = 0;
                _timeLeft       = GameDuration;
                _gameOver       = false;
                _currentGravity = new Vector3(0f, -GravityMag, 0f);
                Physics.gravity = _currentGravity;
                _pillar.SetScore(0);
                if (_hudScore     != null) { _hudScore.text = "0"; _hudScore.gameObject.SetActive(true); }
                if (_hudBreakdown != null) { _hudBreakdown.text = "flips: 0   hits: 0"; }
                if (_hudTimer     != null) _hudTimer.text = Mathf.CeilToInt(GameDuration).ToString();
                if (_hudGameOver  != null) _hudGameOver.gameObject.SetActive(false);
                UpdateDirectionLabel();
                ResetBall();
            }
            else
            {
                Physics.gravity = new Vector3(0f, -9.81f, 0f);
            }
        }

        public void Tick()
        {
            if (!_running || _ballTransform == null) return;
            _pillar.Tick();

            if (_gameOver) return;

            _timeLeft -= Time.deltaTime;
            if (_hudTimer != null)
                _hudTimer.text = Mathf.CeilToInt(Mathf.Max(0f, _timeLeft)).ToString();

            if (_timeLeft <= 0f)
            {
                _gameOver = true;
                if (_hudGameOver != null)
                {
                    _hudGameOver.text = "TIME'S UP!";
                    _hudGameOver.gameObject.SetActive(true);
                }
                return;
            }

            HandleInput();

            // Reset if any ball left the arena
            bool anyOut = false;
            foreach (var bt in _ballTransforms)
            {
                if (bt == null) continue;
                var p = bt.localPosition;
                if (p.y < ResetY || p.y > WallHeight + 1f ||
                    Mathf.Abs(p.x) > PlatformSize * 1.5f ||
                    Mathf.Abs(p.z) > PlatformSize * 1.5f)
                { anyOut = true; break; }
            }
            if (anyOut) ResetBall();
        }

        // ── Input ────────────────────────────────────────────────────────────────
        private void HandleInput()
        {
            Vector3 newGrav = _currentGravity;

            if (Input.GetKeyDown(KeyCode.W))      newGrav = new Vector3(0f,  GravityMag, 0f);
            else if (Input.GetKeyDown(KeyCode.S)) newGrav = new Vector3(0f, -GravityMag, 0f);
            else if (Input.GetKeyDown(KeyCode.A)) newGrav = new Vector3(-GravityMag, 0f, 0f);
            else if (Input.GetKeyDown(KeyCode.D)) newGrav = new Vector3( GravityMag, 0f, 0f);

            if (newGrav != _currentGravity)
            {
                _currentGravity = newGrav;
                Physics.gravity  = _currentGravity;
                _flipCount++;
                RefreshScore();
                UpdateDirectionLabel();
            }
        }

        // Called by BallCollisionProxy when a ball hits a wall/floor/ceiling
        public void OnBallHitWall()
        {
            if (!_running || _gameOver) return;
            _wallHits++;
            RefreshScore();
        }

        private void RefreshScore()
        {
            int total = _flipCount + _wallHits;
            _pillar.SetScore(total);
            if (_hudScore     != null) _hudScore.text = total.ToString();
            if (_hudBreakdown != null) _hudBreakdown.text = $"flips: {_flipCount}   hits: {_wallHits}";
        }

        // ── Ball ─────────────────────────────────────────────────────────────────
        private void BuildBall()
        {
            // Spawn 5 balls with ToonPalette colors, staggered start positions
            Color[] ballColors = {
                Color.white,
                ToonPalette.Azure,
                ToonPalette.Coral,
                ToonPalette.Gold,
                ToonPalette.Emerald,
            };
            Vector3[] offsets = {
                new Vector3( 0f,   BallSpawnY,  0f),
                new Vector3(-2f,   BallSpawnY,  1f),
                new Vector3( 2f,   BallSpawnY,  1f),
                new Vector3(-1.5f, BallSpawnY, -1f),
                new Vector3( 1.5f, BallSpawnY, -1f),
            };

            var phys = new PhysicMaterial("GravBall")
            {
                bounciness      = 0.55f,
                dynamicFriction = 0.35f,
                staticFriction  = 0.35f,
                bounceCombine   = PhysicMaterialCombine.Average,
            };

            for (int i = 0; i < ballColors.Length; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Ball" + i;
                go.transform.SetParent(transform, false);
                go.transform.localScale    = Vector3.one * 0.55f;
                go.transform.localPosition = offsets[i];
                go.GetComponent<Renderer>().material.color = ballColors[i];
                go.GetComponent<Collider>().material = phys;

                var rb = go.AddComponent<Rigidbody>();
                rb.useGravity  = true;
                rb.drag        = 0.1f;
                rb.angularDrag = 0.3f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                _ballTransforms.Add(go.transform);
                _ballRbs.Add(rb);

                // Collision proxy — reports wall hits back to controller
                var proxy = go.AddComponent<BallCollisionProxy>();
                proxy.controller = this;
            }

            // Keep single refs for null-guard in Tick
            _ballTransform = _ballTransforms[0];
            _ballRb        = _ballRbs[0];
        }

        private void ResetBall()
        {
            Vector3[] offsets = {
                new Vector3( 0f,   BallSpawnY,  0f),
                new Vector3(-2f,   BallSpawnY,  1f),
                new Vector3( 2f,   BallSpawnY,  1f),
                new Vector3(-1.5f, BallSpawnY, -1f),
                new Vector3( 1.5f, BallSpawnY, -1f),
            };
            for (int i = 0; i < _ballTransforms.Count; i++)
            {
                if (_ballTransforms[i] == null) continue;
                _ballTransforms[i].localPosition = offsets[i];
                _ballRbs[i].velocity        = Vector3.zero;
                _ballRbs[i].angularVelocity = Vector3.zero;
            }
        }

        // ── Arena ─────────────────────────────────────────────────────────────────
        private void BuildArena()
        {
            // Bright white/grey palette — completely opposite to ColorBurst's dark room
            var floorMat = new Material(Shader.Find("Standard"));
            floorMat.color = new Color(0.07f, 0.07f, 0.09f);

            var wallMat = new Material(Shader.Find("Standard"));
            wallMat.color = new Color(0.10f, 0.10f, 0.13f);

            float s = PlatformSize;
            float h = WallHeight;

            // Floor
            CreateSlab("Floor",   new Vector3(0f,  0f,   0f),   new Vector3(s, 0.3f, s), floorMat);
            // Walls — WallS (front, camera-facing) omitted intentionally so camera
            // can view the arena from outside without a wall blocking the view.
            CreateSlab("WallN",   new Vector3(0f,  h*0.5f,  s*0.5f), new Vector3(s, h, 0.3f), wallMat);
            CreateSlab("WallE",   new Vector3( s*0.5f, h*0.5f, 0f),  new Vector3(0.3f, h, s), wallMat);
            CreateSlab("WallW",   new Vector3(-s*0.5f, h*0.5f, 0f),  new Vector3(0.3f, h, s), wallMat);
            // Ceiling — keeps ball inside when gravity flips to +Y
            CreateSlab("Ceiling", new Vector3(0f, h,  0f),   new Vector3(s, 0.3f, s), floorMat);

            // Bright directional light
            var lightGO = new GameObject("SunLight");
            lightGO.transform.SetParent(transform, false);
            var sun = lightGO.AddComponent<Light>();
            sun.type      = LightType.Directional;
            sun.color     = new Color(1f, 0.97f, 0.88f);
            sun.intensity = 1.2f;
            lightGO.transform.localRotation = Quaternion.Euler(45f, -60f, 0f);

            // Camera — exact coords from inspector
            var camGO = new GameObject("GravCamera");
            camGO.transform.SetParent(transform, false);
            camGO.transform.localPosition = new Vector3(0f, 3.95f, -8.76f);
            camGO.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            var cam = camGO.AddComponent<Camera>();
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.06f);
            cam.clearFlags      = CameraClearFlags.SolidColor;
            cam.fieldOfView     = 65f;
        }

        private void CreateSlab(string slabName, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = slabName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale    = scale;
            go.GetComponent<Renderer>().material = mat;
        }

        // ── UI ───────────────────────────────────────────────────────────────────
        private void BuildUI()
        {
            var canvasGO = new GameObject("GravUICanvas");
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Timer — top-right, below the debug bar
            MakeText(canvasGO.transform, font, "TIME", 16,
                new Color(0.6f, 0.6f, 0.6f), FontStyle.Normal,
                Vector2.zero, new Vector2(0.88f, 0.88f));
            _hudTimer = MakeText(canvasGO.transform, font, "30", 48,
                Color.white, FontStyle.Bold,
                Vector2.zero, new Vector2(0.88f, 0.82f));

            // Score — center screen
            MakeText(canvasGO.transform, font, "SCORE", 22,
                new Color(0.75f, 0.75f, 0.75f), FontStyle.Bold,
                Vector2.zero, new Vector2(0.5f, 0.72f));
            _hudScore = MakeText(canvasGO.transform, font, "0", 90,
                ToonPalette.Azure, FontStyle.Bold,
                Vector2.zero, new Vector2(0.5f, 0.60f));
            // Sub-label: breakdown of flips vs hits
            _hudBreakdown = MakeText(canvasGO.transform, font, "flips: 0   hits: 0", 18,
                new Color(0.6f, 0.6f, 0.6f), FontStyle.Normal,
                Vector2.zero, new Vector2(0.5f, 0.51f));

            // Gravity direction — below debug bar
            _directionLabel = MakeText(canvasGO.transform, font, "↓ GRAVITY: DOWN", 26,
                new Color(0.55f, 0.55f, 1f), FontStyle.Bold,
                Vector2.zero, new Vector2(0.5f, 0.88f));

            // Game-over — above score in red
            _hudGameOver = MakeText(canvasGO.transform, font, "", 52,
                new Color(1f, 0.35f, 0.35f), FontStyle.Bold,
                Vector2.zero, new Vector2(0.5f, 0.78f));
            _hudGameOver.gameObject.SetActive(false);

            // Hint — bottom
            MakeText(canvasGO.transform, font, "W/S/A/D = flip gravity", 17,
                new Color(0.4f, 0.4f, 0.4f), FontStyle.Italic,
                new Vector2(0f, 14f), new Vector2(0.5f, 0.05f));
        }

        private static Text MakeText(Transform parent, Font font, string str, int size,
            Color color, FontStyle style, Vector2 anchoredPos, Vector2 anchor)
        {
            var go = new GameObject(str);
            go.transform.SetParent(parent, false);
            var t           = go.AddComponent<Text>();
            t.font          = font;
            t.fontSize      = size;
            t.color         = color;
            t.fontStyle     = style;
            t.text          = str;
            t.alignment     = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchorMin        = anchor;
            rt.anchorMax        = anchor;
            rt.pivot            = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            // Height scales with font size so large text is never clipped
            rt.sizeDelta        = new Vector2(600f, size * 1.8f + 20f);
            return t;
        }

        private void UpdateDirectionLabel()
        {
            if (_directionLabel == null) return;
            var g = _currentGravity;
            string label;
            if      (g.y < 0) label = "↓  GRAVITY: DOWN";
            else if (g.y > 0) label = "↑  GRAVITY: UP";
            else if (g.x < 0) label = "←  GRAVITY: LEFT";
            else               label = "→  GRAVITY: RIGHT";
            _directionLabel.text = label;
        }

        // ── Collision proxy inner class ───────────────────────────────────────────
        private sealed class BallCollisionProxy : MonoBehaviour
        {
            public GravityFlipController controller;

            private void OnCollisionEnter(Collision col)
            {
                // Only count hits on arena surfaces (not other balls)
                var n = col.gameObject.name;
                if (n == "Floor" || n == "Ceiling" ||
                    n == "WallN" || n == "WallE"   || n == "WallW")
                {
                    controller?.OnBallHitWall();
                }
            }
        }
    }
}
