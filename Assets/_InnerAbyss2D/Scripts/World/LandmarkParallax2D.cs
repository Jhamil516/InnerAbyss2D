using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// A huge distant structure (e.g. the organism's heart) placed in the world with its own
    /// parallax: it appears behind a specific area and drifts slowly, conveying scale.
    /// Decor data: x,y = where it appears, h = height, scale = parallax (0 = fixed in world, 1 = glued to camera).
    /// </summary>
    public sealed class LandmarkParallax2D : MonoBehaviour
    {
        private Vector2 anchor;
        private float parallax;
        private Camera cam;
        private SpriteRenderer r;
        private float pulse;

        public static LandmarkParallax2D Create(Transform parent, GeoDecor2D d)
        {
            // style = an illustrated distant view of the village (Resources/Npcs/Village), else the organism's heart
            bool painted = VillagePiece2D.Exists(d.style);
            Sprite sprite;
            if (painted)
            {
                var tex = Resources.Load<Texture2D>("Npcs/Village/" + d.style);
                sprite = NpcArt2D.Get("Village/" + d.style, new Vector2(.5f, .5f), tex.height / Mathf.Max(.1f, d.h));
            }
            else sprite = AmbientLife2D.LayerSprite("distant_heart", new Vector2(.5f, .5f));
            if (sprite == null) return null;
            var go = new GameObject(painted ? "Landmark - " + d.style : "Landmark - distant heart");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<LandmarkParallax2D>();
            l.anchor = new Vector2(d.x, d.y);
            l.parallax = Mathf.Clamp01(d.scale);
            l.r = go.AddComponent<SpriteRenderer>();
            l.r.sprite = sprite;
            l.r.sortingOrder = d.order;
            // distant: veiled by the organism's haze (painted views keep their colours, slightly dimmed)
            l.r.color = painted ? (!string.IsNullOrEmpty(d.color) && ColorUtility.TryParseHtmlString(d.color, out var tint) ? tint : new Color(.82f, .74f, .8f, .9f))
                                : new Color(.5f, .34f, .4f, .72f);
            go.transform.localScale = Vector3.one * (d.h / sprite.bounds.size.y);
            if (painted) return l;
            var light = WorldPickup2D.AddGlow(go, new Color(1f, .45f, .4f), d.h * .35f, .35f);
            go.AddComponent<DecorAnimator2D>().SetupLight(light, .45f);
            return l;
        }

        private void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Vector2 c = cam.transform.position;
            transform.position = new Vector3(Mathf.Lerp(anchor.x, c.x, parallax), Mathf.Lerp(anchor.y, c.y, parallax), 28f);
            pulse += Time.deltaTime;
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(pulse * 2.6f)), 8f);   // slow heartbeat swell
            transform.localScale = Vector3.one * (transform.localScale.x / Mathf.Max(.0001f, lastBeat)) * (1f + .025f * beat);
            lastBeat = 1f + .025f * beat;
        }

        private float lastBeat = 1f;
    }
}
