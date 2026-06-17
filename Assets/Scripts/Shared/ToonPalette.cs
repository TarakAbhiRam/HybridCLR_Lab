using UnityEngine;

namespace GameCommons
{
    /// <summary>
    /// Shared color palette used by all games that reference GameCommons.
    /// Centralised here so the shared DLL is a hard runtime dependency —
    /// removing game_commons.dll causes TypeLoadException in any dependent game.
    /// </summary>
    public static class ToonPalette
    {
        public static readonly Color Azure   = new Color(0.22f, 0.62f, 1.00f);
        public static readonly Color Coral   = new Color(1.00f, 0.35f, 0.35f);
        public static readonly Color Gold    = new Color(1.00f, 0.82f, 0.18f);
        public static readonly Color Emerald = new Color(0.18f, 0.82f, 0.46f);
        public static readonly Color Lilac   = new Color(0.72f, 0.45f, 1.00f);
        public static readonly Color Orange  = new Color(1.00f, 0.55f, 0.12f);
        public static readonly Color White   = Color.white;
        public static readonly Color Dark    = new Color(0.08f, 0.08f, 0.10f);
    }
}
