using System;
using UnityEngine;
using UnityEngine.UI;

namespace Clicker
{
    public sealed class ClickerGame : IGame
    {
        private bool isActive;
        private int score;
        private GameObject root;
        private Canvas canvas;
        private Text scoreText;
        private Button clickButton;

        public string GetGameName()
        {
            return "Clicker";
        }

        public void Initialize()
        {
            root = GameRuntimeBridge.CurrentGameRoot;
            if (root == null)
            {
                throw new InvalidOperationException("Clicker root prefab was not instantiated from AssetBundle.");
            }

            BuildUI();
            score = 0;
            UpdateScoreText();
        }

        public void StartGame()
        {
            isActive = true;
            if (canvas != null)
            {
                canvas.gameObject.SetActive(true);
            }

            score = 0;
            UpdateScoreText();
        }

        public void UpdateGame()
        {
            if (!isActive)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                OnClick();
            }
        }

        public void EndGame()
        {
            isActive = false;
            if (clickButton != null)
            {
                clickButton.onClick.RemoveListener(OnClick);
            }

            if (canvas != null)
            {
                UnityEngine.Object.Destroy(canvas.gameObject);
                canvas = null;
            }

            scoreText = null;
            clickButton = null;
        }

        public bool IsGameActive()
        {
            return isActive;
        }

        private void OnClick()
        {
            if (!isActive)
            {
                return;
            }

            score++;
            UpdateScoreText();
        }

        private void UpdateScoreText()
        {
            if (scoreText != null)
            {
                scoreText.text = "Score: " + score;
            }
        }

        private void BuildUI()
        {
            if (root == null || canvas != null)
            {
                return;
            }

            var canvasObject = new GameObject("ClickerCanvas");
            canvasObject.transform.SetParent(root.transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();

            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                var eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            var panel = CreateUIObject("Panel", canvasObject.transform);
            var panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.1f, 0.14f, 0.92f);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(420f, 240f);
            panelRect.anchoredPosition = Vector2.zero;

            var scoreObject = CreateUIObject("ScoreText", panel.transform);
            scoreText = scoreObject.AddComponent<Text>();
            scoreText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            scoreText.fontSize = 32;
            scoreText.alignment = TextAnchor.MiddleCenter;
            scoreText.color = Color.white;
            var scoreRect = scoreObject.GetComponent<RectTransform>();
            scoreRect.anchorMin = new Vector2(0f, 1f);
            scoreRect.anchorMax = new Vector2(1f, 1f);
            scoreRect.pivot = new Vector2(0.5f, 1f);
            scoreRect.anchoredPosition = new Vector2(0f, -20f);
            scoreRect.sizeDelta = new Vector2(0f, 60f);

            var buttonObject = CreateUIObject("ClickButton", panel.transform);
            var buttonImage = buttonObject.AddComponent<Image>();
            buttonImage.color = new Color(0.19f, 0.58f, 0.98f, 1f);
            clickButton = buttonObject.AddComponent<Button>();
            clickButton.onClick.AddListener(OnClick);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 0f);
            buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0f);
            buttonRect.anchoredPosition = new Vector2(0f, 20f);
            buttonRect.sizeDelta = new Vector2(320f, 84f);

            var buttonTextObject = CreateUIObject("Text", buttonObject.transform);
            var buttonText = buttonTextObject.AddComponent<Text>();
            buttonText.font = scoreText.font;
            buttonText.fontSize = 28;
            buttonText.alignment = TextAnchor.MiddleCenter;
            buttonText.color = Color.white;
            buttonText.text = "CLICK ME";
            var buttonTextRect = buttonTextObject.GetComponent<RectTransform>();
            buttonTextRect.anchorMin = Vector2.zero;
            buttonTextRect.anchorMax = Vector2.one;
            buttonTextRect.offsetMin = Vector2.zero;
            buttonTextRect.offsetMax = Vector2.zero;

            canvas.gameObject.SetActive(false);
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }
    }
}