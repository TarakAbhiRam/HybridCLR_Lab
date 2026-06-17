using UnityEngine;
using UnityEngine.UI;
using GameCommons;

namespace ColorBurst
{
    /// <summary>
    /// ColorBurst — click anywhere to shoot coloured spheres into a dark enclosed
    /// cube room. Score = total spheres still alive. The SharedScorePillar (from
    /// game_commons.dll) stands in the corner and displays the live count.
    /// </summary>
    public sealed class ColorBurstController : MonoBehaviour
    {
        // ── Config ──────────────────────────────────────────────────────────────
        private const float RoomSize      = 9f;
        private const float SphereRadius  = 0.28f;
        private const float SpawnForce    = 9f;
        private const float MaxSpheres    = 60;

        private static readonly Color[] Palette =
        {
            ToonPalette.Azure,
            ToonPalette.Coral,
            ToonPalette.Gold,
            ToonPalette.Emerald,
            ToonPalette.Lilac,
            ToonPalette.Orange,
        };

        // ── Timer / combo config ─────────────────────────────────────────────────
        private const float GameDuration = 20f;

        // ── State ────────────────────────────────────────────────────────────────
        private bool  _running;
        private bool  _gameOver;
        private int   _score;
        private int   _colorIndex;
        private int   _burstCount;
        private float _timeLeft;
        private int   _clickCount;      // total clicks this round
        private int   _nextComboAt;     // next milestone click for bonus
        private float _comboDisplayTimer;

        private Camera            _cam;
        private SharedScorePillar _pillar;

        // HUD refs
        private Text _hudScore;
        private Text _hudTimer;
        private Text _hudCombo;
        private Text _hudGameOver;

        private void Awake()
        {
            BuildRoom();
            BuildCamera();
            _pillar = gameObject.AddComponent<SharedScorePillar>();
            // Disable pillar's own score overlay — ColorBurst has its own HUD
            var pillarCanvas = _pillar.GetComponentInChildren<Canvas>();
            if (pillarCanvas != null) pillarCanvas.gameObject.SetActive(false);
            BuildHUD();
        }

        public void SetRunning(bool run)
        {
            _running = run;
            if (run)
            {
                foreach (Transform child in transform)
                {
                    if (child.name.StartsWith("Burst_"))
                        Destroy(child.gameObject);
                }
                _score             = 0;
                _colorIndex        = 0;
                _burstCount        = 0;
                _timeLeft          = GameDuration;
                _gameOver          = false;
                _clickCount        = 0;
                _comboDisplayTimer = 0f;
                _nextComboAt       = Random.Range(5, 11); // first bonus at 5-10 clicks
                _pillar.SetScore(0);
                if (_hudScore    != null) { _hudScore.text = "0"; _hudScore.gameObject.SetActive(true); }
                if (_hudTimer    != null) _hudTimer.text = Mathf.CeilToInt(GameDuration).ToString();
                if (_hudCombo    != null) _hudCombo.gameObject.SetActive(false);
                if (_hudGameOver != null) _hudGameOver.gameObject.SetActive(false);
            }
        }

        public void Tick()
        {
            if (!_running) return;
            _pillar.Tick();

            if (_gameOver) return;

            _timeLeft -= Time.deltaTime;
            if (_hudTimer != null)
                _hudTimer.text = Mathf.CeilToInt(Mathf.Max(0f, _timeLeft)).ToString();

            if (_timeLeft <= 0f)
            {
                _gameOver = true;
                // Keep score visible; show TIME'S UP above it
                if (_hudGameOver != null)
                {
                    _hudGameOver.text = "TIME'S UP!";
                    _hudGameOver.gameObject.SetActive(true);
                }
                if (_hudCombo != null)
                    _hudCombo.gameObject.SetActive(false);
                return;
            }

            // Decay combo flash
            if (_comboDisplayTimer > 0f)
            {
                _comboDisplayTimer -= Time.deltaTime;
                if (_comboDisplayTimer <= 0f && _hudCombo != null)
                    _hudCombo.gameObject.SetActive(false);
            }

            if (Input.GetMouseButtonDown(0))
                HandleClick();
        }

        // ── Click / combo logic ──────────────────────────────────────────────────
        private void HandleClick()
        {
            _clickCount++;

            int gained = 1; // base score per click

            // Bonus fires at milestone clicks (every 5-10, random)
            if (_clickCount >= _nextComboAt)
            {
                // Pick a random multiplier: x2, x3, or x5
                int[] mults  = { 2, 3, 5 };
                int   mult   = mults[Random.Range(0, mults.Length)];
                gained = mult;

                // Schedule next milestone: 5-10 clicks from now
                _nextComboAt = _clickCount + Random.Range(5, 11);

                if (_hudCombo != null)
                {
                    _hudCombo.text = $"BONUS x{mult}!  +{gained}";
                    _hudCombo.gameObject.SetActive(true);
                    _comboDisplayTimer = 1.2f;
                }
            }

            _score += gained;
            _pillar.SetScore(_score);
            if (_hudScore != null) _hudScore.text = _score.ToString();

            SpawnSphere();
        }

        // ── Sphere spawn (visual) ────────────────────────────────────────────────
        private void SpawnSphere()
        {
            var color = Palette[_colorIndex % Palette.Length];
            _colorIndex++;

            float half = RoomSize * 0.5f - 0.6f;
            var pos = new Vector3(
                Random.Range(-half, half),
                Random.Range(0.5f, RoomSize - 0.8f),
                Random.Range(-half, half));

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Burst_" + _burstCount;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale    = Vector3.one * (SphereRadius * 2f);
            go.GetComponent<Renderer>().material.color = color;

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = true;
            rb.drag       = 0.05f;

            var phys = new PhysicMaterial("BurstBounce")
            {
                bounciness      = 0.82f,
                dynamicFriction = 0.1f,
                staticFriction  = 0.1f,
                bounceCombine   = PhysicMaterialCombine.Maximum,
            };
            go.GetComponent<Collider>().material = phys;

            var dir = (pos - Vector3.zero).normalized + Random.insideUnitSphere * 0.4f;
            rb.AddForce(dir.normalized * SpawnForce, ForceMode.Impulse);
            _burstCount++;
        }

        // ── Room construction ────────────────────────────────────────────────────
        private void BuildRoom()
        {
            float h = RoomSize;
            float w = RoomSize;

            // All walls use a near-black material
            var wallMat = new Material(Shader.Find("Standard"));
            wallMat.color = new Color(0.07f, 0.07f, 0.09f);

            CreateWall("Floor",   new Vector3(0, 0,      0), new Vector3(w, 0.2f, w), wallMat);
            CreateWall("Ceiling", new Vector3(0, h,      0), new Vector3(w, 0.2f, w), wallMat);
            CreateWall("WallN",   new Vector3(0, h*0.5f,  w*0.5f), new Vector3(w, h, 0.2f), wallMat);
            CreateWall("WallS",   new Vector3(0, h*0.5f, -w*0.5f), new Vector3(w, h, 0.2f), wallMat);
            CreateWall("WallE",   new Vector3( w*0.5f, h*0.5f, 0), new Vector3(0.2f, h, w), wallMat);
            CreateWall("WallW",   new Vector3(-w*0.5f, h*0.5f, 0), new Vector3(0.2f, h, w), wallMat);

            // Ambient light — dim purple tint
            var lightGO = new GameObject("AmbientLight");
            lightGO.transform.SetParent(transform, false);
            var ambient = lightGO.AddComponent<Light>();
            ambient.type      = LightType.Directional;
            ambient.color     = new Color(0.28f, 0.18f, 0.45f);
            ambient.intensity = 0.55f;
            lightGO.transform.localRotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private void CreateWall(string wallName, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = wallName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale    = scale;
            go.GetComponent<Renderer>().material = mat;
        }

        private void BuildCamera()
        {
            var camGO = new GameObject("ColorBurstCamera");
            camGO.transform.SetParent(transform, false);
            // Lower and further back along -Z, tilted up more for wide floor view
            camGO.transform.localPosition = new Vector3(0f, RoomSize * 0.28f, -RoomSize * 0.42f);
            camGO.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            _cam = camGO.AddComponent<Camera>();
            _cam.backgroundColor = new Color(0.04f, 0.04f, 0.06f);
            _cam.clearFlags      = CameraClearFlags.SolidColor;
            _cam.fieldOfView     = 80f;
            _cam.nearClipPlane   = 0.05f;
            _cam.farClipPlane    = 60f;
        }

        private void BuildHUD()
        {
            var canvasGO = new GameObject("HUD");
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Timer — top-right
            MakeLabel(canvasGO.transform, font, "TIME", 16,
                new Color(0.6f, 0.6f, 0.6f), FontStyle.Normal,
                new Vector2(0.88f, 0.97f), Vector2.zero);
            _hudTimer = MakeLabel(canvasGO.transform, font, "30", 48,
                Color.white, FontStyle.Bold,
                new Vector2(0.88f, 0.91f), Vector2.zero);

            // Score — center screen, high enough to clear the pillar overlay
            MakeLabel(canvasGO.transform, font, "SCORE", 22,
                new Color(0.75f, 0.75f, 0.75f), FontStyle.Bold,
                new Vector2(0.5f, 0.84f), Vector2.zero);
            _hudScore = MakeLabel(canvasGO.transform, font, "0", 90,
                ToonPalette.Gold, FontStyle.Bold,
                new Vector2(0.5f, 0.75f), Vector2.zero);

            // Combo flash — below score, only appears on bonus milestones
            _hudCombo = MakeLabel(canvasGO.transform, font, "", 34,
                ToonPalette.Coral, FontStyle.Bold,
                new Vector2(0.5f, 0.51f), Vector2.zero);
            _hudCombo.gameObject.SetActive(false);

            // Hint — bottom
            MakeLabel(canvasGO.transform, font, "Click to burst spheres \u2014 watch for bonus rounds!", 17,
                new Color(0.55f, 0.55f, 0.55f), FontStyle.Italic,
                new Vector2(0.5f, 0.05f), Vector2.zero);

            // Game-over — sits above the score number (red so it stands out)
            _hudGameOver = MakeLabel(canvasGO.transform, font, "", 52,
                new Color(1f, 0.35f, 0.35f), FontStyle.Bold,
                new Vector2(0.5f, 0.80f), Vector2.zero);
            _hudGameOver.gameObject.SetActive(false);
        }

        private static Text MakeLabel(Transform parent, Font font, string str, int size,
            Color color, FontStyle style, Vector2 anchor, Vector2 anchoredPos)
        {
            var go = new GameObject("Lbl");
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
            rt.sizeDelta        = new Vector2(600f, size * 1.8f + 20f);
            return t;
        }
    }
}
