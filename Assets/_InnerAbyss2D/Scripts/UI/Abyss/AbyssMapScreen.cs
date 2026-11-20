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
        private float zoom = 1f, targetZoom = 1f;
        private Vector2 pan;
        private readonly List<TextMeshProUGUI> roomLabels = new List<TextMeshProUGUI>();
        private readonly List<GameObject> icons = new List<GameObject>();
        private float iconTimer;
        private Texture2D organicTexture;
        private List<OrganicMapRenderer.Chamber> chambers = new List<OrganicMapRenderer.Chamber>();
        private static readonly Vector2 ContentSize = new Vector2(1500, 620);
        private int texW = 1800, texH = 744;
        private Vector2 contentSize = ContentSize;
        private TextMeshProUGUI objectiveLabel;

        protected override void Build()
        {
            // full-screen painted cartography (no boxed panel): the map is the whole view
            var dim = AbyssTheme.Image("Dim", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.025f, .008f, .018f, 1f));
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
            dim.raycastTarget = true;
            viewport = AbyssTheme.Stretch("Viewport", transform);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = AbyssTheme.Rect("Content", viewport, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1500, 600));
            terrain = content.gameObject.AddComponent<RawImage>();
            terrain.raycastTarget = false;
            roomLayer = AbyssTheme.Stretch("Rooms", content);
            iconLayer = AbyssTheme.Stretch("Icons", content);
            // soft vignette so the edges of the map melt into darkness
            var vignetteTex = Vignette();
            var vignette = AbyssTheme.Stretch("Vignette", transform).gameObject.AddComponent<RawImage>();
            vignette.texture = vignetteTex;
            vignette.raycastTarget = false;
            var frame = AbyssTheme.Stretch("Overlay", transform);
            title = AbyssTheme.TextAt("Title", frame, "MAPA", 44, true, new Vector2(0f, 1f), new Vector2(0f, .5f), new Vector2(70, -60), new Vector2(1300, 56), TextAlignmentOptions.Left);
            title.outlineWidth = .15f;
            title.outlineColor = new Color32(10, 2, 6, 230);
            progress = AbyssTheme.TextAt("Progress", frame, string.Empty, 20, true, new Vector2(0f, 1f), new Vector2(0f, .5f), new Vector2(72, -102), new Vector2(1300, 28), TextAlignmentOptions.Left, AbyssTheme.IvoryDim);
            objectiveLabel = AbyssTheme.TextAt("Objective", frame, string.Empty, 24, true, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 86), new Vector2(1500, 34), TextAlignmentOptions.Center, new Color(1f, .86f, .55f, 1f));
            objectiveLabel.outlineWidth = .2f;
            objectiveLabel.outlineColor = new Color32(10, 2, 6, 230);
            legend = AbyssTheme.TextAt("Legend", frame,
                "Rueda / + −  zoom   ·   WASD / flechas  desplazar   ·   Clic  marcador (clic derecho quita)   ·   M / Esc  cerrar",
                19, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 44), new Vector2(1600, 28), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
        }

        protected override void OnOpened()
        {
            var director = Root.Director;
            if (director?.Map == null) return;
            // topological record: the organism is stretched to the frame (readability over geography)
            if (organicTexture != null) Destroy(organicTexture);
            Vector2 size = ContentSize;
            if (CaveTerrain2D.HasCave)
            {
                // Ori-style geography: the real carved caves, aspect-correct, revealed by exploration
                var b = director.Map.WorldBounds;
                float aspect = b.height / Mathf.Max(1f, b.width);
                size = new Vector2(1780f, 1780f * aspect);
                texW = 1600; texH = Mathf.Clamp(Mathf.RoundToInt(1600 * aspect), 64, 1200);
                organicTexture = OrganicMapRenderer.BuildGeographic(director, texW, texH, out chambers);
            }
            else
            {
                texW = 1800; texH = 744;
                organicTexture = OrganicMapRenderer.Build(director, texW, texH, out chambers);
            }
            terrain.texture = organicTexture;
            contentSize = size;
            content.sizeDelta = size;
            string region = director.Layout != null ? director.Layout.regionName : director.SceneName;
            string area = director.Layout != null && director.Active != null ? director.Layout.AreaNameAt(director.Active.transform.position.x) : null;
            title.text = (region ?? "MAPA").ToUpperInvariant() + (string.IsNullOrEmpty(area) ? string.Empty : "  ·  " + area.ToUpperInvariant());
            // center on player
            zoom = targetZoom = Mathf.Max(zoom, 1.25f);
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
            roomLabels.Clear();
            var director = Root.Director;
            int visited = 0, total = director.Layout?.rooms?.Length ?? 0;
            foreach (var c in chambers)
            {
                if (!c.Visited) continue;
                visited++;
                var tint = c.Tint;
                var local = new Vector2(c.Center.x / texW - .5f, c.Center.y / texH - .5f);
                var label = AbyssTheme.TextAt("Chamber " + c.Room.id, roomLayer, c.Room.name.ToUpperInvariant(), 12, true,
                    new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(local.x * size.x, local.y * size.y), new Vector2(260, 24),
                    TextAlignmentOptions.Center, Color.Lerp(tint, Color.white, .55f));
                label.characterSpacing = 2f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.outlineWidth = .2f;
                label.outlineColor = new Color32(20, 4, 10, 220);
                roomObjects.Add(label.gameObject);
                roomLabels.Add(label);
            }
            // region names, large and calligraphic, over the explored part of each area
            if (director.Layout?.areas != null)
                foreach (var area in director.Layout.areas)
                {
                    Vector2 sum = Vector2.zero; int count = 0;
                    foreach (var c in chambers)
                        if (c.Visited && c.Room.Rect.center.x >= area.minX && c.Room.Rect.center.x < area.maxX) { sum += c.Center; count++; }
                    if (count == 0) continue;
                    var at = sum / count;
                    var local = new Vector2(at.x / texW - .5f, at.y / texH - .5f);
                    var name = AbyssTheme.TextAt("Area " + area.id, roomLayer, area.name.ToUpperInvariant(), 30, true,
                        new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(local.x * size.x, local.y * size.y + 26f), new Vector2(700, 44),
                        TextAlignmentOptions.Center, new Color(1f, .93f, .82f, .92f));
                    name.characterSpacing = 6f;
                    name.textWrappingMode = TextWrappingModes.NoWrap;
                    name.outlineWidth = .22f;
                    name.outlineColor = new Color32(14, 3, 8, 235);
                    roomObjects.Add(name.gameObject);
                }
            var d = InnerAbyss2D.Core.GameSession.Data;
            var objective = StoryObjectives2D.Current(director.Layout);
            progress.text = $"HABITACIONES {visited}/{total}   ·   FRAGMENTOS DE MEMORIA {d?.memoryFragments ?? 0}   ·   MUTÁGENO {d?.mutagen ?? 0}";
            if (objectiveLabel != null) objectiveLabel.text = objective != null ? "OBJETIVO  ·  " + objective.text.ToUpperInvariant() : string.Empty;
        }

        protected override void OnClosed() => ObjectiveGuide2D.Ensure().Pulse(4f);

        private void ApplyTransform()
        {
            content.localScale = Vector3.one * zoom;
            content.anchoredPosition = pan;
            // chamber names appear only when looking closer; region names carry the overview
            float roomAlpha = Mathf.Clamp01((zoom - 1.6f) / .5f);
            foreach (var l in roomLabels) if (l != null) l.alpha = roomAlpha;
        }

        private static Texture2D vignetteTexture;

        private static Texture2D Vignette()
        {
            if (vignetteTexture != null) return vignetteTexture;
            const int S = 128;
            vignetteTexture = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Map vignette" };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + .5f) / S * 2f - 1f, v = (y + .5f) / S * 2f - 1f;
                    float d = Mathf.Sqrt(u * u * .8f + v * v * 1.1f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - .62f) / .5f)) * .92f;
                    px[y * S + x] = new Color(.02f, .006f, .014f, a);
                }
            vignetteTexture.SetPixels32(px);
            vignetteTexture.Apply();
            return vignetteTexture;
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
                if (Mathf.Abs(scroll) > .01f) targetZoom = Mathf.Clamp(targetZoom * (scroll > 0 ? 1.18f : 1f / 1.18f), .7f, 4f);
            }
            if (keyboard != null)
            {
                if (keyboard.equalsKey.isPressed || keyboard.numpadPlusKey.isPressed) targetZoom = Mathf.Clamp(targetZoom * (1f + dt * 1.8f), .7f, 4f);
                if (keyboard.minusKey.isPressed || keyboard.numpadMinusKey.isPressed) targetZoom = Mathf.Clamp(targetZoom / (1f + dt * 1.8f), .7f, 4f);
                Vector2 move = Vector2.zero;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x += 1;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x -= 1;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y -= 1;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y += 1;
                pan += move * 700f * dt;
            }
            // eased zoom that keeps the point under the cursor (or the centre) fixed
            if (Mathf.Abs(targetZoom - zoom) > .0005f)
            {
                Vector2 focus = Vector2.zero;
                if (mouse != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, mouse.position.ReadValue(), null, out var local)
                    && viewport.rect.Contains(local)) focus = local - viewport.rect.center;
                float next = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-dt * 12f));
                pan = focus + (pan - focus) * (next / zoom);
                zoom = next;
            }
            // never lose the map off-screen
            Vector2 half = contentSize * zoom * .5f, view = viewport.rect.size * .5f;
            pan.x = Mathf.Clamp(pan.x, -half.x - view.x * .4f, half.x + view.x * .4f);
            pan.y = Mathf.Clamp(pan.y, -half.y - view.y * .4f, half.y + view.y * .4f);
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
            // where to go now (Ori-style): a pulsing golden marker with its short line
            var objective = StoryObjectives2D.Current(director.Layout);
            if (objective != null)
            {
                float pulse = 1f + .25f * Mathf.Sin(Time.unscaledTime * 5f);
                var at = new Vector2(objective.x, objective.y + .6f);
                AddIcon(map, at, "orb_empty", 70 * inv * pulse, new Color(1f, .82f, .45f, .55f));
                AddIcon(map, at, "map_marker", 44 * inv, new Color(1f, .86f, .5f, 1f));
                // the objective's text lives in the footer only: an in-map label collided with region names
            }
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
