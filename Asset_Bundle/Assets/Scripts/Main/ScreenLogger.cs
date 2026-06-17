using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScreenLogger : MonoBehaviour
{
    public static ScreenLogger Instance { get; private set; }

    [SerializeField] private TextMeshProUGUI logText;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private int maxLines = 500;

    private readonly StringBuilder _builder = new StringBuilder(4096);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        Application.logMessageReceived += OnLogMessageReceived;
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= OnLogMessageReceived;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public static void Section(string title)
    {
        Debug.Log($"\n========== {title} ==========");
    }

    private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
    {
        if (logText == null)
        {
            return;
        }

        string color = "#00FF00";
        if (type == LogType.Warning)
        {
            color = "#FFFF00";
        }
        else if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
        {
            color = "#FF0000";
        }

        _builder.Append("<color=").Append(color).Append('>').Append(condition).Append("</color>");
        _builder.AppendLine();

        TrimOldLinesIfNeeded();

        logText.text = _builder.ToString();
        AutoScrollToBottom();
    }

    private void TrimOldLinesIfNeeded()
    {
        if (maxLines <= 0)
        {
            return;
        }

        int lineCount = 0;
        for (int i = 0; i < _builder.Length; i++)
        {
            if (_builder[i] == '\n')
            {
                lineCount++;
            }
        }

        if (lineCount <= maxLines)
        {
            return;
        }

        int removeCount = lineCount - maxLines;
        int removeIndex = 0;

        while (removeIndex < _builder.Length && removeCount > 0)
        {
            if (_builder[removeIndex] == '\n')
            {
                removeCount--;
            }

            removeIndex++;
        }

        if (removeIndex > 0)
        {
            _builder.Remove(0, removeIndex);
        }
    }

    private void AutoScrollToBottom()
    {
        if (scrollRect == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0f;
    }
}
