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
    /// Full map (M): the explored organism as a topological record — organic chambers tinted by
    /// region joined by veins (passages, vertical passages, opened shortcuts, found secret
    /// passages), faint outlines for chambers known but not entered, chamber names, sanctuaries,
    /// checkpoints, the main objective, the protagonists and custom markers. It never draws
    /// platforms or collision geometry.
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
        private Texture2D organicTexture;
        private List<OrganicMapRenderer.Chamber> chambers = new List<OrganicMapRenderer.Chamber>();
        private static readonly Vector2 ContentSize = new Vector2(1500, 620);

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
            tissueImage.color = new Color(.35f, .2f, .24f, .12f);
            tissueImage.raycastTarget = false;
            content = AbyssTheme.Rect("Content", viewport, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1500, 600));
            terrain = content.gameObject.AddComponent<RawImage>();
            terrain.raycastTarget = false;
            roomLayer = AbyssTheme.Stretch("Rooms", content);
            iconLayer = AbyssTheme.Stretch("Icons", content);
            progress = AbyssTheme.TextAt("Progress", frame, string.Empty, 22, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -132), new Vector2(1400, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            legend = AbyssTheme.TextAt("Legend", frame,
                "Vena: pasaje   ·   Vena dorada: atajo abierto   ·   Puntos: pasaje secreto   ·   Contorno discontinuo: cámara sin explorar        Rueda / + −  zoom   ·   WASD  desplazar   ·   Clic  marcador   ·   M / Esc  cerrar",
                20, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 50), new Vector2(1600, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
        }

        protected override void OnOpened()
        {
            var director = Root.Director;
            if (director?.Map == null) return;
            // topological record: the organism is stretched to the frame (readability over geography)
            if (organicTexture != null) Destroy(organicTexture);
            organicTexture = OrganicMapRenderer.Build(director, 1800, 744, out chambers);
            terrain.texture = organicTexture;
            Vector2 size = ContentSize;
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
            int visited = 0, total = director.Layout?.rooms?.Length ?? 0;
            foreach (var c in chambers)
            {
                if (!c.Visited) continue;
                visited++;
                var tint = c.Tint;
                var local = new Vector2(c.Center.x / 1800f - .5f, c.Center.y / 744f - .5f);
                var label = AbyssTheme.TextAt("Chamber " + c.Room.id, roomLayer, c.Room.name.ToUpperInvariant(), 12, true,
                    new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(local.x * size.x, local.y * size.y), new Vector2(260, 24),
                    TextAlignmentOptions.Center, Color.Lerp(tint, Color.white, .55f));
                label.characterSpacing = 2f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.outlineWidth = .2f;
                label.outlineColor = new Color32(20, 4, 10, 220);
                roomObjects.Add(label.gameObject);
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
            float inv = 1f / Mathf.Max(.2f, zoom);
            foreach (var (position, kind, label) in map.KnownPoints())
                AddIcon(map, position, kind == "blocked" ? "map_blocked" : kind == "core" ? "icon_barrier" : "map_rest", 34 * inv, Color.white);
            // checkpoints in explored space, the main objective and suggested secrets
            if (director.Layout?.entries != null)
                foreach (var e in director.Layout.entries)
                    if (e.type == "checkpoint" && map.IsWorldVisited(new Vector2(e.x, e.y)))
                        AddIcon(map, new Vector2(e.x, e.y), "orb_energy", 16 * inv, new Color(.6f, 1f, .9f, .9f));
            var boss = director.Layout?.boss;
            if (boss != null && !InnerAbyss2D.Core.GameSession.HasFlag(boss.id))
                AddIcon(map, new Vector2(boss.x, boss.y + 1f), "icon_barrier", 40 * inv, new Color(1f, .45f, .45f, .9f));
            foreach (var c in chambers)
                if (c.Room.secret && !c.Visited && SecretSuggested(c.Room))
                    AddIcon(map, c.Room.Rect.center, "map_blocked", 20 * inv, new Color(.7f, 1f, .85f, .45f));
            foreach (var marker in map.Markers())
                AddIcon(map, new Vector2(marker.x, marker.y), "map_marker", 34 * inv, AbyssTheme.Ivory);
            if (director.Companion != null)
                AddIcon(map, director.Companion.transform.position, "orb_empty", 22 * inv, director.Companion == director.Kael ? AbyssTheme.KaelAccent : AbyssTheme.CeroAccent);
            if (director.Active != null)
                AddIcon(map, director.Active.transform.position, "map_player", 38 * inv, director.Active == director.Kael ? AbyssTheme.KaelAccent : AbyssTheme.CeroAccent);
        }

        /// <summary>A secret chamber is hinted once a chamber next to it has been explored.</summary>
        private bool SecretSuggested(LayoutRoom2D secret)
        {
            var links = Root.Director.Layout?.links;
            if (links == null) return false;
            foreach (var l in links)
            {
                string other = l.a == secret.id ? l.b : l.b == secret.id ? l.a : null;
                if (other == null) continue;
                foreach (var c in chambers) if (c.Room.id == other && c.Visited) return true;
            }
            return false;
        }

        private void AddIcon(MapSystem2D map, Vector2 world, string sprite, float size, Color tint)
        {
            var n = map.WorldToNormalized(world);
            var image = AbyssTheme.Image("Icon " + sprite, iconLayer, sprite, n, Vector2.zero, new Vector2(size, size), tint);
            icons.Add(image.gameObject);
        }
    }
}
