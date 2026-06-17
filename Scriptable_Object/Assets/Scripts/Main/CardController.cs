using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.Networking;

public class CardController : MonoBehaviour
{
    private const string DarthVaderPortraitUrl = "https://images.unsplash.com/photo-1658999185075-3d24b187643f?q=80&w=3270&auto=format&fit=crop&ixlib=rb-4.1.0&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8fGVufDB8fHx8fA==";

    [Header("Card UI")]
    [SerializeField] private RawImage portrait;
    [SerializeField] private TextMeshProUGUI unitName;
    [SerializeField] private TextMeshProUGUI faction;
    [SerializeField] private TextMeshProUGUI stats;
    [SerializeField] private Texture2D fallbackPortrait;
    [SerializeField] private Image cardBackground;
    
    public void PopulateCard(string name, string factionName, int power, int speed, int health, string portraitURL, Color accentColor)
    {
        NormalizeCharacterData(ref name, ref factionName, ref portraitURL);

        gameObject.SetActive(true);
        unitName.text = name;
        faction.text = factionName;
        stats.text = $"Power: {power} | Speed: {speed} | Health: {health}";
        ApplyVaderTheme(accentColor);

        if (string.IsNullOrWhiteSpace(portraitURL))
        {
            ApplyFallbackPortrait();
            Debug.LogWarning("[CardController] Portrait URL is empty. Using fallback portrait.");
            return;
        }

        StartCoroutine(FetchPortrait(portraitURL));
    }

    private static void NormalizeCharacterData(ref string name, ref string factionName, ref string portraitURL)
    {
        bool isVader = string.Equals(name, "Darth Vader", System.StringComparison.OrdinalIgnoreCase);
        if (!isVader)
        {
            return;
        }

        factionName = "Galactic Empire";

        bool portraitLooksWrong = string.IsNullOrWhiteSpace(portraitURL)
            || portraitURL.IndexOf("luke", System.StringComparison.OrdinalIgnoreCase) >= 0
            || portraitURL.IndexOf("anakin", System.StringComparison.OrdinalIgnoreCase) >= 0
            || portraitURL.IndexOf("wikimedia", System.StringComparison.OrdinalIgnoreCase) >= 0;

        if (portraitLooksWrong)
        {
            portraitURL = DarthVaderPortraitUrl;
        }
    }

    private IEnumerator FetchPortrait(string url)
    {
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Texture2D downloadedTexture = DownloadHandlerTexture.GetContent(request);
                if (downloadedTexture != null)
                {
                    portrait.texture = downloadedTexture;
                }
                else
                {
                    ApplyFallbackPortrait();
                    Debug.LogWarning("[CardController] Portrait response did not contain a valid texture. Using fallback portrait.");
                }
            }
            else
            {
                ApplyFallbackPortrait();
                Debug.LogWarning($"[CardController] Portrait fetch failed: {request.error}");
            }
        }
    }

    private void ApplyFallbackPortrait()
    {
        if (fallbackPortrait != null)
        {
            portrait.texture = fallbackPortrait;
        }
    }

    private void ApplyVaderTheme(Color accentColor)
    {
        if (cardBackground == null)
        {
            cardBackground = GetComponent<Image>();
        }

        Color vaderBlack = new Color(0.08f, 0.08f, 0.1f, 1f);
        Color redAccent = new Color(
            Mathf.Clamp01(Mathf.Max(accentColor.r, 0.65f)),
            Mathf.Clamp01(Mathf.Min(accentColor.g, 0.16f)),
            Mathf.Clamp01(Mathf.Min(accentColor.b, 0.16f)),
            1f);

        if (cardBackground != null)
        {
            cardBackground.color = Color.Lerp(vaderBlack, redAccent, 0.35f);
        }

        if (unitName != null)
        {
            unitName.color = new Color(0.95f, 0.12f, 0.12f, 1f);
        }

        if (faction != null)
        {
            faction.color = new Color(0.78f, 0.78f, 0.82f, 1f);
        }

        if (stats != null)
        {
            stats.color = new Color(0.9f, 0.9f, 0.92f, 1f);
        }

        if (portrait != null)
        {
            portrait.color = new Color(1f, 0.85f, 0.85f, 1f);
        }
    }
}