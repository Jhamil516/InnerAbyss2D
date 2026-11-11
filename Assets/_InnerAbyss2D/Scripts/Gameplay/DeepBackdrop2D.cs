using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Deep tiled backdrop behind everything, so expanded areas never show empty space. Reuses the
    /// Act I background illustration already in the scene, scrolls with strong parallax and tints
    /// toward the colour of the current area.
    /// </summary>
    public sealed class DeepBackdrop2D : MonoBehaviour
    {
        private Camera cam;
        private SpriteRenderer layer;
        private Color target = new Color(.55f, .42f, .46f, 1f);

        public static void Ensure()
        {
            if (FindAnyObjectByType<DeepBackdrop2D>() != null) return;
            Sprite source = null;
            foreach (var r in FindObjectsByType<SpriteRenderer>())
                if (r.sprite != null && r.sprite.texture != null && r.sprite.texture.name.Contains("CrimsonSea_Background")) { source = r.sprite; break; }
            if (source == null) return;
            var tex = source.texture;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), tex.height / 16f, 0, SpriteMeshType.FullRect);
            var go = new GameObject("[INNER ABYSS] Deep backdrop");
            var b = go.AddComponent<DeepBackdrop2D>();
            b.layer = go.AddComponent<SpriteRenderer>();
            b.layer.sprite = sprite;
            b.layer.drawMode = SpriteDrawMode.Tiled;
            b.layer.size = new Vector2(sprite.bounds.size.x * 8f, 16f);
            b.layer.sortingOrder = -400;
            b.layer.color = b.target;
        }

        private void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || layer == null) return;
            var c = cam.transform.position;
            transform.position = new Vector3(c.x * .88f, c.y * .9f + 1f, 30f);
            var director = GameplayDirector2D.Instance;
            if (director?.Layout != null)
            {
                var hex = director.Layout.AreaColorAt(c.x);
                if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var col))
                    target = Color.Lerp(new Color(.5f, .4f, .44f, 1f), col, .45f);
            }
            layer.color = Color.Lerp(layer.color, target, Time.deltaTime * 1.5f);
        }
    }
}
