using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Illustrated piece of the Aldea del Flujo (decor type "piece", style = file in
    /// Resources/Npcs/Village): leaf-roofed homes, the pod home, the heart tree, banners and lumen
    /// mushrooms cut from the user's village concept art. h = world height, order = sorting order,
    /// a negative scale mirrors the piece (so a home never repeats identically), color tints it.
    /// Each kind has a small sign of life: homes breathe, banners sway from their rod, mushrooms and
    /// the heart tree glow with a slow pulse. Banners hang from their top; everything else stands on y.
    /// </summary>
    public sealed class VillagePiece2D : MonoBehaviour
    {
        private Transform art;
        private Vector3 baseScale;
        private float phase;
        private Kind kind;

        private enum Kind { Home, Banner, Glow, Static }

        public static bool Exists(string style) => !string.IsNullOrEmpty(style) && NpcArt2D.Exists("Village/" + style);

        public static VillagePiece2D Create(GeoDecor2D d, Transform parent)
        {
            if (!Exists(d.style)) { Debug.LogWarning($"[VillagePiece2D] Missing Resources/Npcs/Village/{d.style}"); return null; }
            string path = "Village/" + d.style;
            var tex = Resources.Load<Texture2D>("Npcs/" + path);
            var piece = parent.gameObject.AddComponent<VillagePiece2D>();
            piece.kind = d.style.StartsWith("home") ? Kind.Home
                : d.style.StartsWith("banner") ? Kind.Banner
                : d.style.StartsWith("mushroom") || d.style.StartsWith("heart") ? Kind.Glow : Kind.Static;
            piece.phase = Mathf.Abs(d.x * .53f + d.y * .21f) % 6.28f;
            float h = Mathf.Max(.1f, d.h);
            float ppu = tex.height / h;
            var pivot = piece.kind == Kind.Banner ? new Vector2(.5f, 1f) : new Vector2(.5f, 0f);
            Color tint = !string.IsNullOrEmpty(d.color) && ColorUtility.TryParseHtmlString(d.color, out var c) ? c : Color.white;
            var r = NpcArt2D.Part(path, parent, pivot, Vector2.zero, ppu, 1f, d.order, tint);
            piece.art = r.transform;
            if (d.scale < 0f) piece.art.localScale = new Vector3(-1f, 1f, 1f);
            piece.baseScale = piece.art.localScale;
            if (piece.kind == Kind.Glow)
            {
                bool tree = d.style.StartsWith("heart");
                // the tree's heart sits around two thirds of its height; mushrooms glow from the cap
                var glowAnchor = new GameObject("Glow");
                glowAnchor.transform.SetParent(parent, false);
                glowAnchor.transform.localPosition = new Vector3(0f, h * (tree ? .62f : .7f), 0f);
                var light = WorldPickup2D.AddGlow(glowAnchor, tree ? new Color(.55f, 1f, .95f) : new Color(1f, .72f, .55f), h * (tree ? .45f : 1.4f), tree ? .7f : .55f);
                glowAnchor.AddComponent<DecorAnimator2D>().SetupLight(light, tree ? .35f : .6f);
            }
            return piece;
        }

        private void Update()
        {
            if (art == null) return;
            float t = Time.time + phase;
            switch (kind)
            {
                case Kind.Home:
                    // a slow breath of the living shell
                    float b = Mathf.Sin(t * .9f);
                    art.localScale = new Vector3(baseScale.x * (1f - .006f * b), baseScale.y * (1f + .012f * b), 1f);
                    break;
                case Kind.Banner:
                    art.localRotation = Quaternion.Euler(0f, 0f, 2.6f * Mathf.Sin(t * 1.1f) + .8f * Mathf.Sin(t * 2.7f));
                    break;
                case Kind.Glow:
                    float g = Mathf.Sin(t * 1.4f);
                    art.localScale = new Vector3(baseScale.x * (1f + .01f * g), baseScale.y * (1f + .018f * g), 1f);
                    break;
            }
        }
    }
}
