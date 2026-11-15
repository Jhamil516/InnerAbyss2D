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
            var sprite = AmbientLife2D.LayerSprite(string.IsNullOrEmpty(d.color) ? "distant_heart" : "distant_heart", new Vector2(.5f, .5f));
            if (sprite == null) return null;
            var go = new GameObject("Landmark - distant heart");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<LandmarkParallax2D>();
            l.anchor = new Vector2(d.x, d.y);
            l.parallax = Mathf.Clamp01(d.scale);
            l.r = go.AddComponent<SpriteRenderer>();
            l.r.sprite = sprite;
            l.r.sortingOrder = d.order;
            l.r.color = new Color(.5f, .34f, .4f, .72f);   // distant: desaturated by the organism's haze
            go.transform.localScale = Vector3.one * (d.h / sprite.bounds.size.y);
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
