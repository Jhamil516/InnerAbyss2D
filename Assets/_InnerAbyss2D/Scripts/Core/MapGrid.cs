using UnityEngine;

namespace InnerAbyss2D.Core
{
    /// <summary>Pure helpers for automatic map discovery by world cells.</summary>
    public static class MapGrid
    {
        public const float CellSize = 4f;
        /// <summary>Cells revealed around the player (in cells) horizontally / vertically.</summary>
        public const int RevealRadiusX = 2;
        public const int RevealRadiusY = 1;

        public static Vector2Int CellOf(Vector2 world) =>
            new Vector2Int(Mathf.FloorToInt(world.x / CellSize), Mathf.FloorToInt(world.y / CellSize));

        public static string Key(string scene, Vector2Int cell) => $"{scene}|{cell.x},{cell.y}";

        public static bool TryParse(string key, out string scene, out Vector2Int cell)
        {
            scene = null;
            cell = default;
            if (string.IsNullOrEmpty(key)) return false;
            int bar = key.LastIndexOf('|');
            if (bar <= 0) return false;
            string[] parts = key.Substring(bar + 1).Split(',');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int x) || !int.TryParse(parts[1], out int y)) return false;
            scene = key.Substring(0, bar);
            cell = new Vector2Int(x, y);
            return true;
        }

        /// <summary>Marks the neighbourhood of a world position as visited. Returns new cells count.</summary>
        public static int Reveal(string scene, Vector2 world)
        {
            Vector2Int center = CellOf(world);
            int added = 0;
            for (int dx = -RevealRadiusX; dx <= RevealRadiusX; dx++)
                for (int dy = -RevealRadiusY; dy <= RevealRadiusY; dy++)
                    if (GameSession.MarkCellVisited(Key(scene, new Vector2Int(center.x + dx, center.y + dy))))
                        added++;
            return added;
        }
    }
}
