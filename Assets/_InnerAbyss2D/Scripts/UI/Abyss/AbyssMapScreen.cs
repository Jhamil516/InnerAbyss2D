using System.Collections.Generic;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Full map (M): automatically revealed terrain, player/companion position, known sanctuaries,
    /// known blocked entrances, memory-core sector outlines and custom markers.
    /// Wheel / +/- zoom, WASD / arrows pan, left click places a marker, right click removes one.
    /// </summary>
    public sealed class AbyssMapScreen : AbyssScreen
    {
        private RectTransform viewport, content;
        private RawImage terrain;
        private RectTransform iconLayer, roomLayer;
        private TextMeshProUGUI progress;
        private readonly List<GameObject> roomObjects = new List<GameObject>();
        private TextMeshProUGUI title, legend;
        private float zoom = 1f;
        private Vector2 pan;
        private readonly List<GameObject> icons = new List<GameObject>();
        private float iconTimer;

        protected override void Build()
        {
            var dim = AbyssTheme.Image("Dim", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.04f, .01f, .02f, .9f));
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
            dim.raycastTarget = true;
            var frame = AbyssTheme.Rect("Frame", transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(1720, 900));
            AbyssTheme.Panel("Panel", frame);
            title = AbyssTheme.TextAt("Title", frame, "MAPA", 46, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -64), new Vector2(1400, 60), TextAlignmentOptions.Center);
            AbyssTheme.Divider(frame, new Vector2(.5f, 1f), new Vector2(0, -104), 560);
            viewport = AbyssTheme.Rect("Viewport", frame, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(1580, 640));
            viewport.gameObject.AddComponent<RectMask2D>();
            var bg = viewport.gameObject.AddComponent<Image>();
            bg.color = new Color(.08f, .02f, .04f, .85f);
            var tissue = AbyssTheme.Stretch("Tissue", viewport);
            var tissueImage = tissue.gameObject.AddComponent<RawImage>();
            var tissueTex = Resources.Load<Texture2D>("World/tile_tissue");
            if (tissueTex != null) tissueTex.wrapMode = TextureWrapMode.Repeat;
            tissueImage.texture = tissueTex;
            tissueImage.uvRect = new Rect(0, 0, 9f, 3.6f);
            tissueImage.color = new Color(.35f, .2f, .24f, .35f);
            tissueImage.raycastTarget = false;
            content = AbyssTheme.Rect("Content", viewport, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1500, 600));
            terrain = content.gameObject.AddComponent<RawImage>();
            terrain.raycastTarget = false;
            roomLayer = AbyssTheme.Stretch("Rooms", content);
            iconLayer = AbyssTheme.Stretch("Icons", content);
            progress = AbyssTheme.TextAt("Progress", frame, string.Empty, 22, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -132), new Vector2(1400, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            legend = AbyssTheme.TextAt("Legend", frame,
                "Rueda / + −  zoom   ·   WASD / flechas  desplazar   ·   Clic izq.  marcador   ·   Clic der.  quitar   ·   M / Esc  cerrar",
                20, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 50), new Vector2(1600, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
        }

        protected override void OnOpened()
        {
            var director = Root.Director;
            if (director?.Map == null) return;
            terrain.texture = director.Map.GetTexture();
            var bounds = director.Map.WorldBounds;
            float aspect = bounds.width / Mathf.Max(.01f, bounds.height);
            Vector2 size = new Vector2(1500, 1500 / aspect);
            if (size.y > 600) size = new Vector2(600 * aspect, 600);
            content.sizeDelta = size;
            string region = director.Layout != null ? director.Layout.regionName : director.SceneName;
            string area = director.Layout != null && director.Active != null ? director.Layout.AreaNameAt(director.Active.transform.position.x) : null;
            title.text = (region ?? "MAPA").ToUpperInvariant() + (string.IsNullOrEmpty(area) ? string.Empty : "  ·  " + area.ToUpperInvariant());
            // center on player
            if (director.Active != null)
            {
                var n = director.Map.WorldToNormalized(director.Active.transform.position);
                pan = -(n - new Vector2(.5f, .5f)) * size * zoom;
            }
            ApplyTransform();
            RebuildRooms(size);
            RebuildIcons();
        }

        private static Color AreaColor(GameplayDirector2D director, LayoutRoom2D room)
        {
            var hex = director.Layout?.AreaColorAt(room.Rect.center.x);
            return !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c) ? c : AbyssTheme.Ivory;
        }

        private void RebuildRooms(Vector2 size)
        {
            foreach (var go in roomObjects) Destroy(go);
            roomObjects.Clear();
            var director = Root.Director;
            var map = director.Map;
            int visited = 0, total = director.Layout?.rooms?.Length ?? 0;
            foreach (var (a, b) in map.DiscoveredLinks())
            {
                Vector2 na = map.WorldToNormalized(a.Rect.center), nb = map.WorldToNormalized(b.Rect.center);
                Vector2 pa = (na - new Vector2(.5f, .5f)) * size, pb = (nb - new Vector2(.5f, .5f)) * size;
                var line = AbyssTheme.Image("Link", roomLayer, null, new Vector2(.5f, .5f), (pa + pb) * .5f, new Vector2((pb - pa).magnitude, 4f),
                    new Color(1f, .62f, .6f, .55f));
                line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg);
                roomObjects.Add(line.gameObject);
            }
            foreach (var room in map.VisitedRooms())
            {
                visited++;
                Rect r = room.Rect;
                Vector2 n0 = map.WorldToNormalized(r.min), n1 = map.WorldToNormalized(r.max);
                var rt = AbyssTheme.Rect("Room " + room.id, roomLayer, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
                rt.anchorMin = n0; rt.anchorMax = n1; rt.offsetMin = rt.offsetMax = Vector2.zero;
                var outline = rt.gameObject.AddComponent<Image>();
                outline.sprite = AbyssTheme.Sprite("panel_soft");
                outline.type = Image.Type.Sliced;
                outline.pixelsPerUnitMultiplier = 3f;
                var c = AreaColor(director, room);
                outline.color = new Color(c.r, c.g, c.b, .45f);
                outline.raycastTarget = false;
                var label = AbyssTheme.Text("Name", rt, room.name.ToUpperInvariant(), 13, true, TextAlignmentOptions.Center, new Color(c.r, c.g, c.b, .9f));
                label.rectTransform.anchorMin = new Vector2(0f, 1f); label.rectTransform.anchorMax = new Vector2(1f, 1f);
                label.rectTransform.sizeDelta = new Vector2(0f, 18f); label.rectTransform.anchoredPosition = new Vector2(0f, -10f);
                label.characterSpacing = 2f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                roomObjects.Add(rt.gameObject);
            }
            var d = InnerAbyss2D.Core.GameSession.Data;
            progress.text = $"HABITACIONES {visited}/{total}   ·   FRAGMENTOS DE MEMORIA {d?.memoryFragments ?? 0}   ·   MUTÁGENO {d?.mutagen ?? 0}";
        }

        private void ApplyTransform()
        {
            content.localScale = Vector3.one * zoom;
            content.anchoredPosition = pan;
        }

        private void Update()
        {
            if (!IsOpen) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            float dt = Time.unscaledDeltaTime;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > .01f) zoom = Mathf.Clamp(zoom * (scroll > 0 ? 1.12f : 1f / 1.12f), .6f, 4f);
            }
            if (keyboard != null)
            {
                if (keyboard.equalsKey.isPressed || keyboard.numpadPlusKey.isPressed) zoom = Mathf.Clamp(zoom * (1f + dt * 1.5f), .6f, 4f);
                if (keyboard.minusKey.isPressed || keyboard.numpadMinusKey.isPressed) zoom = Mathf.Clamp(zoom / (1f + dt * 1.5f), .6f, 4f);
                Vector2 move = Vector2.zero;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x += 1;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x -= 1;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y -= 1;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y += 1;
                pan += move * 700f * dt;
            }
            ApplyTransform();
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                HandleClick(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame);
            iconTimer -= dt;
            if (iconTimer <= 0f) { iconTimer = .25f; RebuildIcons(); }
        }

        private void HandleClick(Vector2 screen, bool place)
        {
            var map = Root.Director.Map;
            if (!RectTransformUtility.RectangleContainsScreenPoint(viewport, screen, null)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(content, screen, null, out var local)) return;
            var size = content.rect.size;
            var n = new Vector2(local.x / size.x + .5f, local.y / size.y + .5f);
            var world = map.NormalizedToWorld(n);
            if (place) map.AddMarker(world, 0);
            else map.RemoveMarkerNear(world, 2.5f);
            RebuildIcons();
        }

        private void RebuildIcons()
        {
            foreach (var go in icons) Destroy(go);
            icons.Clear();
            var director = Root.Director;
            var map = director.Map;
            if (map == null) return;
            if (terrain.texture == null) terrain.texture = map.GetTexture();
            float inv = 1f / Mathf.Max(.2f, zoom);
            foreach (var (position, kind, label) in map.KnownPoints())
                AddIcon(map, position, kind == "blocked" ? "map_blocked" : kind == "core" ? "icon_barrier" : "map_rest", 34 * inv, Color.white);
            foreach (var marker in map.Markers())
                AddIcon(map, new Vector2(marker.x, marker.y), "map_marker", 34 * inv, AbyssTheme.Ivory);
            if (director.Companion != null)
                AddIcon(map, director.Companion.transform.position, "orb_empty", 22 * inv, director.Companion == director.Kael ? AbyssTheme.KaelAccent : AbyssTheme.CeroAccent);
            if (director.Active != null)
                AddIcon(map, director.Active.transform.position, "map_player", 38 * inv, director.Active == director.Kael ? AbyssTheme.KaelAccent : AbyssTheme.CeroAccent);
        }

        private void AddIcon(MapSystem2D map, Vector2 world, string sprite, float size, Color tint)
        {
            var n = map.WorldToNormalized(world);
            var image = AbyssTheme.Image("Icon " + sprite, iconLayer, sprite, n, Vector2.zero, new Vector2(size, size), tint);
            icons.Add(image.gameObject);
        }
    }
}
