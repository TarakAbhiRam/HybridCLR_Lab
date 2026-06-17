using UnityEngine;
using UnityEngine.UI;

namespace Clicker
{
    /// <summary>
    /// Hot-update MonoBehaviour for Clicker v2.
    /// Added at runtime via component_bindings — never attach in the Unity editor (HybridCLR Rule 1).
    /// </summary>
    public sealed class ClickerV2Controller : MonoBehaviour
    {
        // ─── tunables ────────────────────────────────────────────────────────────

        private const int   MaxObjects        = 400;
        private const int   ComboEvery        = 10;   // every Nth click triggers a combo burst
        private const int   ComboSpawnCount   = 5;    // objects spawned on combo
        private const float ComboScale        = 1.4f; // combo object scale multiplier
        private const float ClearFlingDelay   = 0.45f;
        private const float ComboFlashSeconds = 1.4f;

        private const float PlatformTopY  = 0f;   // local Y of the platform's top surface
        private const float SpawnBaseY    = 4.0f; // min local Y to spawn from
        private const float SpawnYRange   = 2.0f; // extra random Y on top of SpawnBaseY
        private const float SpawnXRange   = 1.6f; // local X spread
        private const float SpawnZRange   = 0.4f; // keep shallow — most cameras look along Z

        // ─── colour palette ───────────────────────────────────────────────────────

        // Vibrant 6-colour palette cycling per object
        private static readonly Color[] Palette = new Color[]
        {
            new Color(1.00f, 0.32f, 0.32f), // coral red
            new Color(0.32f, 0.95f, 0.45f), // lime
            new Color(0.22f, 0.62f, 1.00f), // azure
            new Color(1.00f, 0.84f, 0.12f), // gold
            new Color(0.78f, 0.28f, 1.00f), // violet
            new Color(1.00f, 0.52f, 0.10f), // orange
        };

        private static readonly Color ComboColor    = new Color(1.00f, 0.92f, 0.20f, 1f);
        private static readonly Color PlatformColor = new Color(0.06f, 0.07f, 0.11f, 1f);

        // Shared materials — created once per session, destroyed in EndSession
        // Using Unlit/Color so colours are never stripped from a build
        private Material[] _paletteMats;
        private Material   _comboMat;
        private Material   _platformMat;

        // Simple Toon model templates loaded from Resources — null = fall back to CreatePrimitive
        private GameObject _modelBear;
        private GameObject _modelCone;

        // True when _paletteMats/_comboMat/_platformMat were created at runtime (must Destroy on exit).
        // False when loaded from Resources (Unity owns them — must NOT Destroy).
        private bool _materialsOwned;

        // ─── scene refs ──────────────────────────────────────────────────────────

        private GameObject rootRef;
        private GameObject platform;

        // ─── spawned objects (fixed array — RULE 2: no List<T> with hot-update type params) ──

        private GameObject[] spawnedObjects;
        private int          spawnCount;
        private int          totalEverSpawned; // never resets, drives palette cycling

        // Reusable PhysicMaterials — created once per session (one per shape)
        private PhysicMaterial physMatSphere;
        private PhysicMaterial physMatCube;
        private PhysicMaterial physMatCapsule;
        private PhysicMaterial physMatPlatform;

        // ─── state ───────────────────────────────────────────────────────────────

        private bool  running;
        private int   score;
        private bool  clearInProgress;
        private float clearTimer;
        private float comboFlashTimer;
        private float savedBounceThreshold;

        // ─── ui refs ─────────────────────────────────────────────────────────────

        private Canvas canvas;
        private Text   scoreText;
        private Text   comboText;
        private Button clickButton;
        private Button shakeButton;
        private Button clearButton;

        // ═════════════════════════════════════════════════════════════════════════
        // Public API — called by ClickerV2Game
        // ═════════════════════════════════════════════════════════════════════════

        public void SetupFromRoot(GameObject root)
        {
            rootRef = root;

            // Destroy any Canvas objects baked into the prefab from previous versions
            // (Canvas is an AOT type — GetComponentsInChildren<Canvas> is safe here)
            var oldCanvases = root.GetComponentsInChildren<Canvas>(true);
            int removed = 0;
            foreach (var c in oldCanvases)
            {
                if (c != null)
                {
                    Destroy(c.gameObject);
                    removed++;
                }
            }
            if (removed > 0)
                Debug.Log("[ClickerV2Controller] Removed " + removed + " pre-existing Canvas(es) from prefab.");

            // Destroy any EventSystem baked into the prefab — host scene already has one (RULE 7)
            var oldEventSystems = root.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true);
            foreach (var es in oldEventSystems)
            {
                if (es != null)
                {
                    Debug.Log("[ClickerV2Controller] Destroying duplicate EventSystem from prefab: " + es.gameObject.name);
                    Destroy(es.gameObject);
                }
            }

            BuildSharedMaterials();
            LoadToonAssets();
            BuildPhysicMaterials();
            BuildPlatform();
            BuildUI();
            Debug.Log("[ClickerV2Controller] Setup complete. Root: " + root.name);
        }

        public void StartSession()
        {
            running          = true;
            score            = 0;
            totalEverSpawned = 0;
            clearInProgress  = false;
            clearTimer       = 0f;
            comboFlashTimer  = 0f;

            // Lower bounce threshold so low-velocity objects still bounce
            savedBounceThreshold  = Physics.bounceThreshold;
            Physics.bounceThreshold = 0.4f;

            spawnedObjects = new GameObject[MaxObjects];
            spawnCount     = 0;

            UpdateScoreText();
            SetComboAlpha(0f);
            SetButtonsInteractable(true);

            if (canvas != null) canvas.gameObject.SetActive(true);
            Debug.Log("[ClickerV2Controller] Session started.");
        }

        public void EndSession()
        {
            running = false;

            // Restore physics
            Physics.bounceThreshold = savedBounceThreshold;

            DestroyAllSpawned();
            RemoveListeners();

            if (canvas != null)
            {
                Destroy(canvas.gameObject);
                canvas = null;
            }
            if (platform != null)
            {
                Destroy(platform);
                platform = null;
            }

            // Destroy physic materials
            if (physMatSphere  != null) { Destroy(physMatSphere);   physMatSphere  = null; }
            if (physMatCube    != null) { Destroy(physMatCube);     physMatCube    = null; }
            if (physMatCapsule != null) { Destroy(physMatCapsule);  physMatCapsule = null; }
            if (physMatPlatform!= null) { Destroy(physMatPlatform); physMatPlatform= null; }

            // Destroy shared render materials (only destroy if we created them at runtime)
            if (_materialsOwned && _paletteMats != null)
                foreach (var m in _paletteMats) if (m != null) Destroy(m);
            if (_materialsOwned && _comboMat    != null) { Destroy(_comboMat);    _comboMat    = null; }
            if (_materialsOwned && _platformMat != null) { Destroy(_platformMat); _platformMat = null; }
            _paletteMats    = null;
            _materialsOwned = false;

            // Toon model refs are resource handles — just null them, do not Destroy
            _modelBear = _modelCone = null;

            scoreText   = null;
            comboText   = null;
            clickButton = null;
            shakeButton = null;
            clearButton = null;

            Debug.Log("[ClickerV2Controller] Session ended and cleaned up.");
        }

        // ═════════════════════════════════════════════════════════════════════════
        // MonoBehaviour
        // ═════════════════════════════════════════════════════════════════════════

        private void Update()
        {
            if (!running) return;

            // ── clear fling delay ────────────────────────────────────────────────
            if (clearInProgress)
            {
                clearTimer -= Time.deltaTime;
                if (clearTimer <= 0f)
                {
                    clearInProgress = false;
                    DestroyAllSpawned();
                    SetButtonsInteractable(true);
                    Debug.Log("[ClickerV2Controller] Fling complete — objects destroyed.");
                }
            }

            // ── combo flash (pulse + fade) ────────────────────────────────────────
            if (comboFlashTimer > 0f)
            {
                comboFlashTimer -= Time.deltaTime;
                float t     = Mathf.Clamp01(comboFlashTimer / ComboFlashSeconds);
                float pulse = 1f + 0.18f * Mathf.Sin(comboFlashTimer * 14f);

                if (comboText != null)
                {
                    comboText.transform.localScale = Vector3.one * pulse;
                    SetComboAlpha(t);
                }

                if (comboFlashTimer <= 0f)
                    SetComboAlpha(0f);
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Button callbacks
        // ═════════════════════════════════════════════════════════════════════════

        private void OnClickButton()
        {
            if (!running || clearInProgress) return;

            score++;
            UpdateScoreText();

            bool isCombo = (score % ComboEvery == 0);
            if (isCombo)
            {
                for (int i = 0; i < ComboSpawnCount; i++)
                    SpawnObject(isCombo: true);
                ShowComboFlash();
                Debug.Log("[ClickerV2Controller] COMBO at score " + score + "!");
            }
            else
            {
                SpawnObject(isCombo: false);
                SpawnObject(isCombo: false);
            }
        }

        private void OnShakeButton()
        {
            if (!running) return;

            int shaken = 0;
            for (int i = 0; i < spawnCount; i++)
            {
                if (spawnedObjects[i] == null) continue;
                // RULE 2 — GetComponent<T> with AOT type is fine; Rigidbody is AOT
                var rb = spawnedObjects[i].GetComponent<Rigidbody>();
                if (rb == null) continue;

                var impulse = new Vector3(
                    Random.Range(-9f,  9f),
                    Random.Range(5f,   14f),
                    Random.Range(-3f,  3f)
                );
                rb.AddForce(impulse, ForceMode.Impulse);
                shaken++;
            }
            Debug.Log("[ClickerV2Controller] Shake: " + shaken + " objects launched.");
        }

        private void OnClearButton()
        {
            if (!running || clearInProgress || spawnCount == 0)
            {
                Debug.Log("[ClickerV2Controller] Clear skipped (nothing to clear or already clearing).");
                return;
            }

            SetButtonsInteractable(false);

            // Fling every object outward + upward — dramatic sweep-away
            for (int i = 0; i < spawnCount; i++)
            {
                if (spawnedObjects[i] == null) continue;
                var rb = spawnedObjects[i].GetComponent<Rigidbody>();
                if (rb == null) continue;

                var dir = new Vector3(
                    Random.Range(-1f, 1f),
                    Random.Range(0.5f, 1.0f),
                    Random.Range(-0.5f, 0.5f)
                ).normalized;
                rb.AddForce(dir * 20f, ForceMode.Impulse);
            }

            clearInProgress = true;
            clearTimer      = ClearFlingDelay;
            Debug.Log("[ClickerV2Controller] Clear — fling started, destroy in " + ClearFlingDelay + "s.");
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Spawning
        // ═════════════════════════════════════════════════════════════════════════

        private void SpawnObject(bool isCombo)
        {
            if (spawnCount >= MaxObjects)
            {
                Debug.LogWarning("[ClickerV2Controller] MaxObjects (" + MaxObjects + ") reached — skipping.");
                return;
            }

            // Pool of 5: 0=Bear(FBX), 1=Cone(FBX), 2=Sphere, 3=Cube, 4=Cylinder
            int shapeIdx = Random.Range(0, 5);

            // Resolve toon palette material
            var targetMat = (_paletteMats != null)
                ? (isCombo ? _comboMat : _paletteMats[totalEverSpawned % _paletteMats.Length])
                : null;

            GameObject go;
            bool isFbx = shapeIdx <= 1;

            if (isFbx)
            {
                // ── FBX model: physics-sphere root + toon visual child ──────────────
                // Using a sphere primitive as root guarantees a clean SphereCollider
                // with no MeshCollider surprises from the FBX importer.
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = (shapeIdx == 0 ? "Bear" : "Cone") + "_" + totalEverSpawned;

                var modelTemplate = shapeIdx == 0 ? _modelBear : _modelCone;
                if (modelTemplate != null)
                {
                    // Hide the sphere renderer — only the toon model will be visible
                    var primRend = go.GetComponent<Renderer>();
                    if (primRend != null) primRend.enabled = false;

                    var visual = UnityEngine.Object.Instantiate(modelTemplate);
                    visual.transform.SetParent(go.transform, false);
                    visual.transform.localPosition = Vector3.zero;

                    // Synchronously strip FBX colliders so they never join the compound collider
                    foreach (var c in visual.GetComponentsInChildren<Collider>())
                        UnityEngine.Object.DestroyImmediate(c);

                    if (targetMat != null)
                        foreach (var rend in visual.GetComponentsInChildren<Renderer>())
                            rend.sharedMaterial = targetMat;
                }
                else
                {
                    // Model not loaded — show toon-shaded sphere instead
                    var primRend = go.GetComponent<Renderer>();
                    if (primRend != null && targetMat != null)
                        primRend.sharedMaterial = targetMat;
                }
            }
            else
            {
                // ── Primitive: sphere / cube / cylinder with toon shader directly ───
                PrimitiveType pType = shapeIdx == 2 ? PrimitiveType.Sphere
                                    : shapeIdx == 3 ? PrimitiveType.Cube
                                    :                 PrimitiveType.Cylinder;
                go = GameObject.CreatePrimitive(pType);
                go.name = pType.ToString() + "_" + totalEverSpawned;

                var primRend = go.GetComponent<Renderer>();
                if (primRend != null && targetMat != null)
                    primRend.sharedMaterial = targetMat;
            }

            go.transform.SetParent(rootRef.transform, false);
            go.transform.localPosition = new Vector3(
                Random.Range(-SpawnXRange, SpawnXRange),
                SpawnBaseY + Random.Range(0f, SpawnYRange),
                Random.Range(-SpawnZRange, SpawnZRange)
            );

            float scale = isCombo
                ? ComboScale * Random.Range(0.9f, 1.1f)
                : Random.Range(0.35f, 0.65f);
            go.transform.localScale = Vector3.one * scale;

            // Rigidbody — always on the physics root
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.useGravity             = true;
            rb.mass                   = (shapeIdx == 3) ? 2.0f : 0.7f;  // cube heavier
            rb.drag                   = (shapeIdx == 3) ? 0.1f  : 0.03f;
            rb.interpolation          = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // Physics material: spheres + FBX bounce, cubes stick, cylinders roll
            PhysicMaterial physMat = (shapeIdx == 3) ? physMatCube
                                   : (shapeIdx == 4) ? physMatCapsule
                                   :                   physMatSphere;
            var col = go.GetComponent<Collider>();
            if (col != null) col.material = physMat;

            // Slight random scatter on spawn
            rb.AddForce(new Vector3(
                Random.Range(-4f, 4f),
                0f,
                Random.Range(-1f, 1f)
            ), ForceMode.Impulse);

            spawnedObjects[spawnCount++] = go;
            totalEverSpawned++;
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Scene setup helpers
        // ═════════════════════════════════════════════════════════════════════════

        // ─── toon asset loading ───────────────────────────────────────────────────

        private void LoadToonAssets()
        {
            _modelBear = Resources.Load<GameObject>("ClickerAssets/Models/Bear");
            _modelCone = Resources.Load<GameObject>("ClickerAssets/Models/Cone");

            string bearStr = _modelBear != null ? "found" : "MISSING (will use primitive)";
            string coneStr = _modelCone != null ? "found" : "MISSING (will use primitive)";
            Debug.Log("[ClickerV2Controller] LoadToonAssets: Bear=" + bearStr + ", Cone=" + coneStr);
        }

        private void BuildSharedMaterials()
        {
            // Prefer pre-authored Simple Toon materials from Resources — these have the shader
            // reference baked into the .mat asset, so no Shader.Find() call is needed at runtime
            // (Shader.Find is unreliable from hot-update interpreted code — HybridCLR constraint).
            var mat0 = Resources.Load<Material>("ClickerAssets/ClickerMat_0_Coral");
            var mat1 = Resources.Load<Material>("ClickerAssets/ClickerMat_1_Lime");
            var mat2 = Resources.Load<Material>("ClickerAssets/ClickerMat_2_Azure");
            var mat3 = Resources.Load<Material>("ClickerAssets/ClickerMat_3_Gold");
            var mat4 = Resources.Load<Material>("ClickerAssets/ClickerMat_4_Violet");
            var mat5 = Resources.Load<Material>("ClickerAssets/ClickerMat_5_Orange");
            var matC = Resources.Load<Material>("ClickerAssets/ClickerMat_Combo");
            var matP = Resources.Load<Material>("ClickerAssets/ClickerMat_Platform");

            bool allFound = mat0 && mat1 && mat2 && mat3 && mat4 && mat5 && matC && matP;
            if (allFound)
            {
                // Materials already authored with the correct shader — no runtime copies needed
                _paletteMats    = new Material[] { mat0, mat1, mat2, mat3, mat4, mat5 };
                _comboMat       = matC;
                _platformMat    = matP;
                _materialsOwned = false;  // loaded from Resources — Unity owns them
                Debug.Log("[ClickerV2Controller] BuildSharedMaterials: Simple Toon materials loaded.");
                return;
            }

            // ── Fallback: build runtime materials from Unity built-in base ───────────
            // (original behaviour, kept intact so game still runs without the Resources folder)
            Debug.LogWarning("[ClickerV2Controller] BuildSharedMaterials: some Simple Toon materials missing from Resources — falling back to Default-Material.");

            var baseMat = Resources.GetBuiltinResource<Material>("Default-Material.mat");

            if (baseMat == null)
            {
                // Last-resort fallback: grab any Renderer already in the scene
                var sceneRend = UnityEngine.Object.FindObjectOfType<Renderer>();
                if (sceneRend != null) baseMat = sceneRend.sharedMaterial;
            }

            if (baseMat == null)
            {
                // Cannot get any valid material — set fields to null so the game still starts
                // (objects will appear with Unity's pink error material, but won't crash)
                Debug.LogError("[ClickerV2Controller] BuildSharedMaterials: could not find any valid base material. Objects will be pink.");
                _paletteMats = new Material[Palette.Length];
                _comboMat    = null;
                _platformMat = null;
                return;
            }

            Debug.Log("[ClickerV2Controller] BuildSharedMaterials using shader: " + baseMat.shader.name);

            _paletteMats = new Material[Palette.Length];
            for (var i = 0; i < Palette.Length; i++)
            {
                _paletteMats[i]       = new Material(baseMat);
                _paletteMats[i].color = Palette[i];
            }
            _comboMat          = new Material(baseMat);
            _comboMat.color    = ComboColor;
            _platformMat       = new Material(baseMat);
            _platformMat.color = PlatformColor;
            _materialsOwned    = true;  // we created these — we must Destroy them on exit
        }

        private void BuildPhysicMaterials()
        {
            physMatSphere = new PhysicMaterial("Clicker_Sphere")
            {
                bounciness      = 0.82f,
                dynamicFriction = 0.2f,
                staticFriction  = 0.2f,
                bounceCombine   = PhysicMaterialCombine.Maximum,
                frictionCombine = PhysicMaterialCombine.Average,
            };
            physMatCube = new PhysicMaterial("Clicker_Cube")
            {
                bounciness      = 0.12f,
                dynamicFriction = 0.6f,
                staticFriction  = 0.6f,
                bounceCombine   = PhysicMaterialCombine.Maximum,
                frictionCombine = PhysicMaterialCombine.Average,
            };
            physMatCapsule = new PhysicMaterial("Clicker_Capsule")
            {
                bounciness      = 0.45f,
                dynamicFriction = 0.35f,
                staticFriction  = 0.35f,
                bounceCombine   = PhysicMaterialCombine.Maximum,
                frictionCombine = PhysicMaterialCombine.Average,
            };
            physMatPlatform = new PhysicMaterial("Clicker_Platform")
            {
                bounciness      = 0.3f,
                dynamicFriction = 0.5f,
                staticFriction  = 0.5f,
                bounceCombine   = PhysicMaterialCombine.Maximum,
                frictionCombine = PhysicMaterialCombine.Average,
            };
        }

        private void BuildPlatform()
        {
            // Dark stage slab — thin cube, no Rigidbody
            platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = "ClickerPlatform";
            platform.transform.SetParent(rootRef.transform, false);
            platform.transform.localPosition = new Vector3(0f, PlatformTopY - 0.075f, 0f);
            platform.transform.localScale    = new Vector3(6f, 0.15f, 4f);

            // Prefer Simple Toon platform material; _platformMat may already be the toon asset
            // if BuildSharedMaterials loaded it from Resources — no extra lookup needed here.
            var rend = platform.GetComponent<Renderer>();
            if (rend != null && _platformMat != null) rend.sharedMaterial = _platformMat;

            var col = platform.GetComponent<Collider>();
            if (col != null) col.material = physMatPlatform;
        }

        private void DestroyAllSpawned()
        {
            int destroyed = 0;
            for (int i = 0; i < spawnCount; i++)
            {
                if (spawnedObjects[i] != null)
                {
                    Destroy(spawnedObjects[i]);
                    destroyed++;
                }
            }
            spawnCount = 0;
            Debug.Log("[ClickerV2Controller] DestroyAllSpawned: removed " + destroyed + " objects.");
        }

        // ═════════════════════════════════════════════════════════════════════════
        // UI
        // ═════════════════════════════════════════════════════════════════════════

        private void BuildUI()
        {
            var canvasGO = new GameObject("ClickerV2Canvas");
            canvasGO.transform.SetParent(rootRef.transform, false);

            canvas              = canvasGO.AddComponent<Canvas>();
            canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight  = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // Guard — do not duplicate host EventSystem (RULE 7)
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                var esGO = new GameObject("EventSystem");
                esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // ── Score card — top-centre pill with dark background ─────────────────
            // Background panel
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

            // "SCORE" title label inside card
            var title = MakeText(cardGO.transform, "ScoreTitle", font, 20,
                new Color(0.75f, 0.75f, 0.75f), FontStyle.Normal);
            title.text      = "SCORE";
            title.alignment = TextAnchor.UpperCenter;
            var tr = title.rectTransform;
            tr.anchorMin        = new Vector2(0f, 1f);
            tr.anchorMax        = new Vector2(1f, 1f);
            tr.pivot            = new Vector2(0.5f, 1f);
            tr.anchoredPosition = new Vector2(0f, -10f);
            tr.sizeDelta        = new Vector2(0f, 30f);

            // Big score number inside card
            scoreText = MakeText(cardGO.transform, "ScoreNumber", font, 56,
                new Color(1f, 0.92f, 0.20f), FontStyle.Bold);
            scoreText.alignment = TextAnchor.LowerCenter;
            var sr = scoreText.rectTransform;
            sr.anchorMin        = new Vector2(0f, 0f);
            sr.anchorMax        = new Vector2(1f, 1f);
            sr.pivot            = new Vector2(0.5f, 0.5f);
            sr.offsetMin        = new Vector2(8f, 6f);
            sr.offsetMax        = new Vector2(-8f, -30f);

            // ── Hint — small text just below the score card ───────────────────────
            var hint = MakeText(canvasGO.transform, "HintLabel", font, 17,
                new Color(0.80f, 0.80f, 0.80f), FontStyle.Italic);
            hint.text      = "Every " + ComboEvery + " clicks = COMBO \ud83d\udca5";
            hint.alignment = TextAnchor.UpperCenter;
            var hr = hint.rectTransform;
            hr.anchorMin        = new Vector2(0.5f, 1f);
            hr.anchorMax        = new Vector2(0.5f, 1f);
            hr.pivot            = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0f, -136f);
            hr.sizeDelta        = new Vector2(380f, 36f);

            // ── COMBO flash — screen centre ───────────────────────────────────────
            comboText = MakeText(canvasGO.transform, "ComboFlash", font, 60, ComboColor, FontStyle.Bold);
            comboText.text      = "COMBO!";
            comboText.alignment = TextAnchor.MiddleCenter;
            var cr = comboText.rectTransform;
            cr.anchorMin        = new Vector2(0.5f, 0.5f);
            cr.anchorMax        = new Vector2(0.5f, 0.5f);
            cr.pivot            = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = new Vector2(0f, 80f);
            cr.sizeDelta        = new Vector2(500f, 120f);

            // ── Bottom button bar (all anchored bottom-centre) ────────────────────
            shakeButton = MakeButton(canvasGO.transform, "ShakeBtn", "SHAKE", font, 22,
                new Color(0.20f, 0.68f, 0.50f),
                new Vector2(-220f, 32f), new Vector2(190f, 64f));
            shakeButton.onClick.AddListener(OnShakeButton);

            clickButton = MakeButton(canvasGO.transform, "ClickBtn", "CLICK ME", font, 32,
                new Color(0.18f, 0.48f, 1.00f),
                new Vector2(0f,   28f), new Vector2(250f, 80f));
            clickButton.onClick.AddListener(OnClickButton);

            clearButton = MakeButton(canvasGO.transform, "ClearBtn", "CLEAR", font, 22,
                new Color(0.80f, 0.22f, 0.22f),
                new Vector2(220f,  32f), new Vector2(190f, 64f));
            clearButton.onClick.AddListener(OnClearButton);

            canvas.gameObject.SetActive(false);
            Debug.Log("[ClickerV2Controller] UI built.");
        }

        private void RemoveListeners()
        {
            if (clickButton != null) clickButton.onClick.RemoveAllListeners();
            if (shakeButton != null) shakeButton.onClick.RemoveAllListeners();
            if (clearButton != null) clearButton.onClick.RemoveAllListeners();
        }

        private void UpdateScoreText()
        {
            if (scoreText != null)
                scoreText.text = score.ToString();
        }

        private void ShowComboFlash()
        {
            comboFlashTimer = ComboFlashSeconds;
            if (comboText != null)
                comboText.transform.localScale = Vector3.one * 1.35f;
        }

        private void SetComboAlpha(float alpha)
        {
            if (comboText == null) return;
            var c = comboText.color;
            c.a = alpha;
            comboText.color = c;
        }

        private void SetButtonsInteractable(bool on)
        {
            if (clickButton != null) clickButton.interactable = on;
            if (shakeButton != null) shakeButton.interactable = on;
            if (clearButton != null) clearButton.interactable = on;
        }

        // ─── UI factory helpers ───────────────────────────────────────────────────

        private static Text MakeText(Transform parent, string name, Font font, int size,
            Color color, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font      = font;
            t.fontSize  = size;
            t.color     = color;
            t.fontStyle = style;
            return t;
        }

        /// <summary>All buttons anchored to bottom-centre; anchoredPos.x offsets them left/right.</summary>
        private static Button MakeButton(Transform parent, string name, string label,
            Font font, int fontSize, Color bgColor, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var img   = go.AddComponent<Image>();
            img.color = bgColor;

            var btn             = go.AddComponent<Button>();
            btn.targetGraphic   = img;

            // Subtle press tint
            var cb                 = btn.colors;
            cb.normalColor         = Color.white;
            cb.highlightedColor    = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor        = new Color(0.70f, 0.70f, 0.70f, 1f);
            cb.disabledColor       = new Color(0.50f, 0.50f, 0.50f, 0.60f);
            btn.colors             = cb;

            var rt              = go.GetComponent<RectTransform>();
            rt.anchorMin        = new Vector2(0.5f, 0f);
            rt.anchorMax        = new Vector2(0.5f, 0f);
            rt.pivot            = new Vector2(0.5f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta        = sizeDelta;

            // Label
            var labelGO = new GameObject("Label", typeof(RectTransform));
            labelGO.transform.SetParent(go.transform, false);
            var txt       = labelGO.AddComponent<Text>();
            txt.font      = font;
            txt.fontSize  = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color     = Color.white;
            txt.text      = label;
            var lrt       = labelGO.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            return btn;
        }
    }
}
