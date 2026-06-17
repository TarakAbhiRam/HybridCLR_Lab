using UnityEngine;
using UnityEngine.UI;

namespace GameCommons
{
    /// <summary>
    /// A glowing 3D score pillar placed in the corner of any game scene.
    /// Built entirely from primitives at runtime — no assets required.
    /// This MonoBehaviour is the VISIBLE proof that GameCommons DLL is loaded:
    /// both ColorBurst and GravityFlip AddComponent this type at startup.
    /// If game_commons.dll is absent, TypeLoadException fires immediately.
    /// </summary>
    public sealed class SharedScorePillar : MonoBehaviour
    {
        // ── Config ────────────────────────────────────────────────────────────
        private const float PillarX      = 4.2f;
        private const float PillarZ      = 4.2f;
        private const float ColumnHeight  = 2.4f;
        private const float ColumnRadius  = 0.22f;

        // ── State ─────────────────────────────────────────────────────────────
        private Text  _labelScore;
        private Text  _labelTitle;
        private Light _pillarLight;
        private int   _score;

        // Tint cycles slowly so the pillar glows noticeably
        private float _hue;

        // ── Public API ────────────────────────────────────────────────────────
        public void SetScore(int score)
        {
            _score = score;
            if (_labelScore != null)
                _labelScore.text = score.ToString();
        }

        public void Tick()
        {
            if (_pillarLight == null) return;
            _hue = (_hue + Time.deltaTime * 0.18f) % 1f;
            _pillarLight.color = Color.HSVToRGB(_hue, 0.85f, 1f);
        }

        // ── Build ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            BuildPillar();
            BuildCanvas();
        }

        private void BuildPillar()
        {
            var root = new GameObject("ScorePillarGeometry");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(PillarX, 0f, PillarZ);

            // Base disc
            var base_ = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            base_.name = "Base";
            base_.transform.SetParent(root.transform, false);
            base_.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            base_.transform.localScale    = new Vector3(0.9f, 0.08f, 0.9f);
            ApplyColor(base_, ToonPalette.Dark);

            // Column
            var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            col.name = "Column";
            col.transform.SetParent(root.transform, false);
            col.transform.localPosition = new Vector3(0f, ColumnHeight * 0.5f, 0f);
            col.transform.localScale    = new Vector3(ColumnRadius * 2f, ColumnHeight * 0.5f, ColumnRadius * 2f);
            ApplyColor(col, new Color(0.15f, 0.15f, 0.18f));

            // Orb cap
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orb";
            orb.transform.SetParent(root.transform, false);
            orb.transform.localPosition = new Vector3(0f, ColumnHeight + 0.28f, 0f);
            orb.transform.localScale    = Vector3.one * 0.42f;
            ApplyColor(orb, Color.white);

            // Point light inside the orb
            var lightGO = new GameObject("PillarLight");
            lightGO.transform.SetParent(orb.transform, false);
            lightGO.transform.localPosition = Vector3.zero;
            _pillarLight = lightGO.AddComponent<Light>();
            _pillarLight.type      = LightType.Point;
            _pillarLight.range     = 5f;
            _pillarLight.intensity = 2.2f;
            _pillarLight.color     = ToonPalette.Azure;
        }

        private void BuildCanvas()
        {
            // ScreenSpaceOverlay avoids WorldSpace z-fighting against walls entirely.
            // The 3D pillar geometry is the visual proof; these labels just show the score.
            var canvasGO = new GameObject("PillarScoreOverlay");
            canvasGO.transform.SetParent(transform, false);

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // "SCORE" label — top-left corner
            _labelTitle = MakeScreenText(canvasGO.transform, font, "SCORE", 18,
                new Color(0.80f, 0.80f, 0.80f), FontStyle.Bold,
                new Vector2(0f, 0f), new Vector2(0.06f, 0.91f));

            // Big score number below title
            _labelScore = MakeScreenText(canvasGO.transform, font, "0", 52,
                ToonPalette.Gold, FontStyle.Bold,
                new Vector2(0f, 0f), new Vector2(0.06f, 0.84f));
        }

        private static Text MakeScreenText(Transform parent, Font font, string str, int size,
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
            rt.sizeDelta        = new Vector2(120f, 50f);
            return t;
        }

        private static void ApplyColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            r.material.color = color;
        }
    }
}
