using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScreenLogger : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI logText;
    [SerializeField] private ScrollRect scrollRect;

    private readonly List<string> lines = new List<string>();
    private const int MAX_LINES = 30;

    public static ScreenLogger Instance { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    public void Log(string message, Color? color = null)
    {
        Debug.Log($"[ScreenLogger] {message}");

        string hex = ColorUtility.ToHtmlStringRGB(color ?? Color.white);
        string formatted = $"<color=#{hex}>[{System.DateTime.Now:HH:mm:ss}] {message}</color>";

        lines.Add(formatted);
        if (lines.Count > MAX_LINES)
            lines.RemoveAt(0);

        logText.text = string.Join("\n", lines);

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0f;
    }

    public void LogGreen(string msg) => Log(msg, Color.green);
    public void LogRed(string msg) => Log(msg, Color.red);
    public void LogYellow(string msg) => Log(msg, Color.yellow);
}