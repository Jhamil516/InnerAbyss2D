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
    public sealed class VillagePiece2D : MonoBehaviour, IViewTick2D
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
            // the file name decides (Act III pieces live in act3/): lamps, capsules and lab windows give light too
            string leaf = d.style.Substring(d.style.LastIndexOf('/') + 1);
            bool cityLight = d.style.StartsWith("act3/") && (leaf.StartsWith("lamp") || leaf.StartsWith("capsule") || leaf.StartsWith("window"));
            // a city lamp tinted dark is switched off (the Distrito del Silencio after the disaster)
            if (cityLight && !string.IsNullOrEmpty(d.color) && ColorUtility.TryParseHtmlString(d.color, out var off) && off.grayscale < .42f) cityLight = false;
            piece.kind = d.style.StartsWith("home") ? Kind.Home
                : d.style.StartsWith("banner") ? Kind.Banner
                : d.style.StartsWith("mushroom") || d.style.StartsWith("heart") || cityLight ? Kind.Glow : Kind.Static;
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
                // the tree's heart sits around two thirds of its height; mushrooms glow from the cap;
                // city lamps from the cap (violet / rose), capsules and lab windows from their middle (surgical blue)
                Color glowColor = tree ? new Color(.55f, 1f, .95f) : new Color(1f, .72f, .55f);
                float anchorV = tree ? .62f : .7f, size = h * (tree ? .45f : 1.4f), intensity = tree ? .7f : .55f;
                if (cityLight)
                {
                    bool cold = leaf.StartsWith("capsule") || leaf.StartsWith("window");
                    glowColor = cold ? new Color(.5f, .95f, 1f) : leaf.Contains("violet") ? new Color(.78f, .6f, 1f) : new Color(1f, .62f, .78f);
                    anchorV = cold ? .5f : .72f;
                    size = h * (cold ? 1.1f : 1.5f);
                    intensity = cold ? .5f : .6f;
                }
                var glowAnchor = new GameObject("Glow");
                glowAnchor.transform.SetParent(parent, false);
                glowAnchor.transform.localPosition = new Vector3(0f, h * anchorV, 0f);
                var light = WorldPickup2D.AddGlow(glowAnchor, glowColor, size, intensity);
                glowAnchor.AddComponent<DecorAnimator2D>().SetupLight(light, tree ? .35f : .6f);
            }
            return piece;
        }

        // animated by ViewTicker2D only while near the camera (hundreds of pieces live in the one-scene world)
        private void OnEnable() => ViewTicker2D.Add(this, transform.position);
        private void OnDisable() => ViewTicker2D.Remove(this);

        public void ViewTick(float time)
        {
            if (art == null) return;
            float t = time + phase;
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
