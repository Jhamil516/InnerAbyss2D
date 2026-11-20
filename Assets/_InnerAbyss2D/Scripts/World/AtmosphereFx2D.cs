using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Cinematic atmosphere for the playfield, built at runtime (no scene/profile asset is modified):
    /// a global post-process volume (soft bloom on bioluminescence, crimson vignette, gentle
    /// contrast) and out-of-focus foreground silhouettes framing every room. The silhouettes live
    /// in front of the characters with a fast parallax and fade when the active protagonist or an
    /// enemy is behind them, so they frame the shot without hiding play.
    /// Silhouette art in Resources/World/Layers/fg_*.png is generated transition art.
    /// </summary>
    public sealed class AtmosphereFx2D : MonoBehaviour
    {
        private const float Parallax = .3f;      // foreground moves 30 % faster than the world
        private const int SortingOrder = 95;     // in front of characters, below UI
        private const float GameplayHalfHeight = 4.5f;
        private static int ForegroundLayer
        {
            get { int id = SortingLayer.NameToID("Foreground"); return SortingLayer.IsValid(id) ? id : 0; }
        }

        private sealed class Silhouette
        {
            public SpriteRenderer Renderer;
            public Vector2 Anchor;
            public float BaseAlpha;
            public Rect Room;          // shown only while the camera is inside this room
            public Edge Edge;          // the cut edge that must always stay off-screen
            public float BaseScale;    // world scale at the gameplay zoom (ortho 4.5)
        }

        private enum Edge { Top, Bottom, Left, Right }

        private readonly List<Silhouette> silhouettes = new List<Silhouette>();
        private Camera cam;
        private Volume volume;
        private InnerAbyss2D.UI.AbyssUiRoot ui;
        private float uiLookup;

        public static AtmosphereFx2D Instance { get; private set; }
        public int SilhouetteCount => silhouettes.Count;
        public bool PostProcessingActive => volume != null && volume.isActiveAndEnabled;

        public static AtmosphereFx2D Ensure(LayoutRoom2D[] rooms)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[INNER ABYSS] Atmosphere");
            var fx = go.AddComponent<AtmosphereFx2D>();
            Instance = fx;
            fx.BuildVolume();
            if (rooms != null) fx.BuildSilhouettes(rooms);
            return fx;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (volume != null && volume.sharedProfile != null) Destroy(volume.sharedProfile);
        }

        // ---------------------------------------------------------------- post-processing
        private void BuildVolume()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Inner Abyss runtime atmosphere";

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(.82f);
            bloom.intensity.Override(.75f);
            bloom.scatter.Override(.72f);
            bloom.tint.Override(new Color(1f, .86f, .84f));

            var vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(.09f, .01f, .03f));
            vignette.intensity.Override(.36f);
            vignette.smoothness.Override(.52f);
            vignette.rounded.Override(false);

            var grade = profile.Add<ColorAdjustments>(true);
            grade.contrast.Override(12f);
            grade.saturation.Override(6f);
            grade.postExposure.Override(.05f);

            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
            EnableCameraPostProcessing();
        }

        private void EnableCameraPostProcessing()
        {
            var c = Camera.main;
            if (c == null) return;
            cam = c;
            var data = c.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
        }

        // ---------------------------------------------------------------- foreground silhouettes
        private void BuildSilhouettes(LayoutRoom2D[] rooms)
        {
            foreach (var room in rooms)
            {
                if (room == null) continue;
                // the Aldea del Flujo is a lit, open community (village concept art): no dark masses over it
                if (room.id == "village") continue;
                var r = room.Rect;
                if (r.width < 6f) continue;
                var rnd = new System.Random(StableHash(room.id));
                // hanging masses along the ceiling and mounds along the floor, roughly one of each
                // per screen width, staggered so top and bottom never mirror each other
                float step = 9f + (float)rnd.NextDouble() * 3f;
                for (float x = r.xMin + 2f + (float)rnd.NextDouble() * 4f; x < r.xMax - 1f; x += step)
                    AddSilhouette("fg_hang_" + rnd.Next(3), new Vector2(x, r.yMax + 1.4f + (float)rnd.NextDouble() * .6f), 3.6f + (float)rnd.NextDouble() * 1.2f, new Vector2(.5f, 1f), rnd, .95f, r, Edge.Top);
                for (float x = r.xMin + 2f + step * .5f + (float)rnd.NextDouble() * 2f; x < r.xMax - 1f; x += step)
                    AddSilhouette("fg_mound_" + rnd.Next(3), new Vector2(x, r.yMin - 1.3f), 3.3f + (float)rnd.NextDouble() * .8f, new Vector2(.5f, 0f), rnd, .95f, r, Edge.Bottom);
                // tall rooms get a root curtain on one side
                if (r.height > 8f)
                {
                    bool sideLeft = rnd.NextDouble() < .5;
                    var s = AddSilhouette("fg_side_" + rnd.Next(2), new Vector2(sideLeft ? r.xMin - 1.2f : r.xMax + 1.2f, r.center.y), Mathf.Min(9f, r.height * .8f), new Vector2(0f, .5f), rnd, .9f, r, sideLeft ? Edge.Left : Edge.Right);
                    if (s != null && !sideLeft) s.Renderer.flipX = true;
                }
            }
        }

        private Silhouette AddSilhouette(string texture, Vector2 anchor, float height, Vector2 pivot, System.Random rnd, float alpha, Rect room, Edge edge)
        {
            var sprite = AmbientLife2D.LayerSprite(texture, pivot);
            if (sprite == null) return null;
            var go = new GameObject("Foreground silhouette - " + texture);
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerID = ForegroundLayer;
            renderer.sortingOrder = SortingOrder;
            renderer.color = new Color(1f, 1f, 1f, 0f);   // fades in when its room is on screen
            if (pivot.x == .5f && rnd.NextDouble() < .5) renderer.flipX = true;
            float baseScale = (height / sprite.bounds.size.y) * (.9f + .2f * (float)rnd.NextDouble());
            go.transform.localScale = Vector3.one * baseScale;
            var s = new Silhouette { Renderer = renderer, Anchor = anchor, BaseAlpha = alpha, Room = room, Edge = edge, BaseScale = baseScale };
            renderer.enabled = false;
            silhouettes.Add(s);
            return s;
        }

        private static void Place(Silhouette s, Vector2 camPos, float halfW, float halfH)
        {
            // sized relative to the frame: cinematic close-ups must not be swallowed by a mound
            s.Renderer.transform.localScale = Vector3.one * s.BaseScale * Mathf.Clamp(halfH / GameplayHalfHeight, .5f, 1.6f);
            Vector2 p = s.Anchor + (s.Anchor - camPos) * Parallax;
            // the anchored edge is a cut: it rides just beyond the screen border (Ori-style framing:
            // ceiling masses and floor mounds always intrude the same amount, parallax is horizontal)
            const float m = .3f;
            switch (s.Edge)
            {
                case Edge.Top: p.y = camPos.y + halfH + m; break;
                case Edge.Bottom: p.y = camPos.y - halfH - m; break;
                case Edge.Left: p.x = Mathf.Min(p.x, camPos.x - halfW - m); break;
                case Edge.Right: p.x = Mathf.Max(p.x, camPos.x + halfW + m); break;
            }
            s.Renderer.transform.position = new Vector3(p.x, p.y, -1f);
        }

        private void LateUpdate()
        {
            if (cam == null) { EnableCameraPostProcessing(); if (cam == null) return; }
            Vector2 c = cam.transform.position;
            float halfH = cam.orthographic ? cam.orthographicSize : 5f, halfW = halfH * cam.aspect;
            var director = GameplayDirector2D.Instance;
            Vector2? hero = director != null && director.Active != null ? (Vector2)director.Active.transform.position + Vector2.up * .8f : (Vector2?)null;
            // full-screen menus (map, pause, trees) sit over a translucent backdrop: no foreground clutter behind them
            if (ui == null && Time.unscaledTime >= uiLookup) { ui = FindAnyObjectByType<InnerAbyss2D.UI.AbyssUiRoot>(); uiLookup = Time.unscaledTime + 1f; }
            bool menuOpen = ui != null && ui.Top != null && ui.Top.PausesTime;
            foreach (var s in silhouettes)
            {
                if (s.Renderer == null) continue;
                var room = s.Room;
                bool inRoom = c.x >= room.xMin - 1f && c.x <= room.xMax + 1f && c.y >= room.yMin - 1f && c.y <= room.yMax + 1f;
                bool near = inRoom && Mathf.Abs(s.Anchor.x - c.x) < halfW + 8f && Mathf.Abs(s.Anchor.y - c.y) < halfH + 8f;
                if (!near && s.Renderer.color.a <= .01f) { if (s.Renderer.enabled) s.Renderer.enabled = false; continue; }
                if (!s.Renderer.enabled) s.Renderer.enabled = true;
                Place(s, c, halfW, halfH);
                // never hide the protagonist: fade the mass while the hero is behind it
                float target = near && !menuOpen ? s.BaseAlpha : 0f;
                if (hero.HasValue)
                {
                    var b = s.Renderer.bounds;
                    b.Expand(new Vector3(.8f, .8f, 10f));
                    if (b.Contains(new Vector3(hero.Value.x, hero.Value.y, b.center.z))) target = Mathf.Min(target, s.BaseAlpha * .28f);
                }
                var col = s.Renderer.color;
                col.a = menuOpen ? 0f : Mathf.MoveTowards(col.a, target, Time.deltaTime * 2f);
                s.Renderer.color = col;
            }
        }

        private static int StableHash(string s)
        {
            unchecked
            {
                int h = 23;
                if (s != null) foreach (char ch in s) h = h * 31 + ch;
                return h & 0x7fffffff;
            }
        }
    }
}
