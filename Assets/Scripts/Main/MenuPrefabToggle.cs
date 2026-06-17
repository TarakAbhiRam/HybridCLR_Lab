using UnityEngine;

/// <summary>
/// Hides the listed GameObjects only when a specific game (by ID) is running,
/// and shows them again on the menu or when any other game is loaded.
///
/// Works entirely externally — no changes to GameShell, MenuBuilder, or any main scripts.
/// Detection relies on GameRegistry.SelectedGame.id matching targetGameId.
/// </summary>
public class MenuPrefabToggle : MonoBehaviour
{
    [Tooltip("GameObjects to hide while the target game is running.")]
    public GameObject[] objectsToToggle;

    [Tooltip("The game ID from the manifest that should trigger hiding (e.g. \"runnergame\").")]
    public string targetGameId = "runnergame";

    private bool _wasHidden = false;

    private void Update()
    {
        var selected = GameRegistry.Instance.SelectedGame;
        bool shouldHide = selected != null &&
                          string.Equals(selected.id, targetGameId, System.StringComparison.OrdinalIgnoreCase);

        if (shouldHide == _wasHidden) return;

        _wasHidden = shouldHide;
        SetVisible(!shouldHide);
    }

    private void SetVisible(bool visible)
    {
        foreach (var obj in objectsToToggle)
        {
            if (obj != null)
                obj.SetActive(visible);
        }

        Debug.Log($"[MenuPrefabToggle] Objects set {(visible ? "visible" : "hidden (runner game active)")}.");
    }
}
