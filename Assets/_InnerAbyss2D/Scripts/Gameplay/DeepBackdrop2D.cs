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
            DepthLayers2D.Ensure();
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

    /// <summary>
    /// Generated depth planes between the painted backdrop and the playfield, plus a foreground
    /// plane in front of the characters: far organs and arteries (slow parallax), mid branching
    /// vessels with luminous cells, and out-of-focus tendrils/lumps along the screen edges that
    /// pass in front of the camera and turn translucent when the active protagonist nears them.
    /// </summary>
    public sealed class DepthLayers2D : MonoBehaviour
    {
        private sealed class Plane
        {
            public SpriteRenderer Renderer;
            public float ParallaxX, ParallaxY, OffsetY, Height;
            public bool ScreenAnchored;
            public Color Base;
        }

        private readonly System.Collections.Generic.List<Plane> planes = new System.Collections.Generic.List<Plane>();
        private Camera cam;
        private Plane foreground;
        private Color areaTint = Color.white;

        public static void Ensure()
        {
            if (FindAnyObjectByType<DepthLayers2D>() != null) return;
            var go = new GameObject("[INNER ABYSS] Depth layers");
            var d = go.AddComponent<DepthLayers2D>();
            // the scene's painted backgrounds are single images with hard edges: reuse their art as
            // endless tiled planes instead (the scene asset on disk is not modified)
            foreach (var name in new[] { "Far vessels and cell walls", "Mid membrane and bioluminescence" })
            {
                var obj = GameObject.Find(name);
                if (obj == null || !obj.TryGetComponent(out SpriteRenderer sr) || sr.sprite == null) continue;
                bool far = name.StartsWith("Far");
                d.AddTexture(name + " (tiled)", sr.sprite.texture, far ? 15f : 12f, far ? .9f : .76f, far ? .9f : .8f, far ? -1.5f : -2.2f, far ? -370 : -335,
                    far ? new Color(.6f, .48f, .55f, 1f) : new Color(.72f, .56f, .62f, .85f));
                sr.enabled = false;
            }
            d.Add("Far organs", "far_organs", 17f, .84f, .86f, -2.5f, -355, new Color(.78f, .6f, .66f, .9f), false);
            d.Add("Mid vessels", "mid_vessels", 13f, .6f, .72f, -1.2f, -320, new Color(.86f, .7f, .76f, .92f), false);
            d.foreground = d.Add("Foreground tendrils", "fg_tendrils", 10f, -.32f, 0f, 0f, 90, new Color(1f, 1f, 1f, .72f), true);
        }

        private Plane AddTexture(string name, Texture2D tex, float height, float px, float py, float oy, int order, Color tint) =>
            AddPlane(name, tex, height, px, py, oy, order, tint, false);

        private Plane Add(string name, string texture, float height, float px, float py, float oy, int order, Color tint, bool screenAnchored) =>
            AddPlane(name, Resources.Load<Texture2D>("World/Layers/" + texture), height, px, py, oy, order, tint, screenAnchored);

        private Plane AddPlane(string name, Texture2D tex, float height, float px, float py, float oy, int order, Color tint, bool screenAnchored)
        {
            if (tex == null) return null;
            tex.wrapMode = TextureWrapMode.Repeat;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), tex.height / height, 0, SpriteMeshType.FullRect);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.drawMode = SpriteDrawMode.Tiled;
            r.size = new Vector2(sprite.bounds.size.x * 6f, height);
            r.sortingOrder = order;
            r.color = tint;
            var plane = new Plane { Renderer = r, ParallaxX = px, ParallaxY = py, OffsetY = oy, Height = height, ScreenAnchored = screenAnchored, Base = tint };
            planes.Add(plane);
            return plane;
        }

        private void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Vector3 c = cam.transform.position;
            var director = GameplayDirector2D.Instance;
            if (director?.Layout != null)
            {
                var hex = director.Layout.AreaColorAt(c.x);
                if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var col))
                    areaTint = Color.Lerp(areaTint, Color.Lerp(Color.white, col, .3f), Time.deltaTime * 1.2f);
            }
            float ortho = cam.orthographic ? cam.orthographicSize : 5f;
            foreach (var p in planes)
            {
                if (p == null || p.Renderer == null) continue;
                var t = p.Renderer.transform;
                float w = p.Renderer.size.x;
                // wrap the tiled strip around the camera so it never runs out
                float x = c.x * p.ParallaxX;
                float rel = Mathf.Repeat(c.x - x + w * .5f, p.Renderer.sprite.bounds.size.x) - p.Renderer.sprite.bounds.size.x * .5f;
                if (p.ScreenAnchored)
                {
                    // foreground: always framing the screen edges, scaled to the current zoom
                    float h = ortho * 2.15f;
                    p.Renderer.size = new Vector2(p.Renderer.size.x, h);
                    t.position = new Vector3(c.x - rel, c.y, 0f);
                    float fade = 1f;
                    if (director != null && director.Active != null)
                    {
                        float vy = (director.Active.transform.position.y - c.y) / Mathf.Max(.1f, ortho);
                        fade = Mathf.Lerp(1f, .32f, Mathf.Clamp01((Mathf.Abs(vy + .15f) - .45f) / .35f));
                    }
                    var fc = p.Base; fc.a *= fade;
                    p.Renderer.color = Color.Lerp(p.Renderer.color, fc, Time.deltaTime * 5f);
                }
                else
                {
                    t.position = new Vector3(c.x - rel, c.y * p.ParallaxY + p.OffsetY * (1f - p.ParallaxY) + (c.y - c.y * p.ParallaxY) * 0f, 32f);
                    t.position = new Vector3(c.x - rel, Mathf.Lerp(p.OffsetY, c.y, p.ParallaxY), 32f);
                    p.Renderer.color = p.Base * areaTint;
                }
            }
        }
    }
}
