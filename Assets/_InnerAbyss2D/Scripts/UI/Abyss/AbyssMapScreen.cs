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
    /// Wheel / +/- zoom (from the whole map to 4x), WASD / arrows or a left-button drag pan, a left click places a marker
    /// (12 at most) that the in-world guide follows with a cyan arrow (a click on a marker follows it or stops following
    /// it; near a sanctuary or a known place the marker settles on it), right click removes one. Gamepad: stick pans,
    /// triggers zoom, A marks / follows under the centre reticle, X removes, Y clears all.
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

        // region names keep a constant size on screen and are laid out by priority (the region the protagonist is in, then
        // the most explored): a name that would collide with one already shown waits until the zoom spreads them apart.
        // Before, they scaled with the map, so twelve names over ~1100 px overlapped at every zoom level.
        private sealed class AreaLabel { public TextMeshProUGUI Text; public Vector2 Position; public float Width; public int Priority; public string Id; }
        private readonly List<AreaLabel> areaLabels = new List<AreaLabel>();
        // chamber names: the same rule at a smaller size, ordered by closeness to the protagonist
        private readonly List<AreaLabel> chamberLabels = new List<AreaLabel>();
        private const float RoomFontOnScreen = 15f, RoomFontAuthored = 12f;

        /// <summary>Chamber names currently shown (tests: none overlaps another name).</summary>
        public List<(string id, Rect screen)> VisibleChamberLabels()
        {
            var list = new List<(string, Rect)>();
            foreach (var a in chamberLabels)
                if (a.Text != null && a.Text.alpha > .5f) list.Add((a.Id, LabelRect(a, RoomFontOnScreen / RoomFontAuthored, 24f)));
            return list;
        }

        private Rect LabelRect(AreaLabel a, float scale, float height)
        {
            Vector2 c = a.Position * zoom;
            Vector2 s = new Vector2(a.Width * scale, height * scale);
            return new Rect(c - s * .5f, s);
        }
        private const float AreaFontOnScreen = 22f, AreaFontAuthored = 30f, LabelPadding = 14f;

        /// <summary>Region names currently shown (tests: no two overlap on screen).</summary>
        public List<(string id, Rect screen)> VisibleAreaLabels()
        {
            var list = new List<(string, Rect)>();
            foreach (var a in areaLabels)
                if (a.Text != null && a.Text.alpha > .5f) list.Add((a.Id, AreaScreenRect(a)));
            return list;
        }

        public int AreaLabelCount => areaLabels.Count;

        public float Zoom { get => zoom; set { zoom = targetZoom = Mathf.Clamp(value, MinZoom, MaxZoom); ClampPan(); ApplyTransform(); } }

        /// <summary>
        /// The farthest zoom frames what has been explored, not the whole world: early in Act I the whole organism made
        /// the known caves a speck in a dark strip. Never farther than the whole map, never closer than 3x.
        /// </summary>
        public float MinZoom
        {
            get
            {
                Vector2 view = viewport != null ? viewport.rect.size : Vector2.zero;
                if (view.x <= 1f || view.y <= 1f || contentSize.x <= 1f || contentSize.y <= 1f) return 1f;
                float whole = Mathf.Min(view.x / contentSize.x, view.y / contentSize.y);
                Vector2 known = explored.size;
                float fit = known.x > 1f && known.y > 1f ? Mathf.Min(view.x / known.x, view.y / known.y) : whole;
                // the map always spans the whole width of the view: no dark band beside the organism (the report)
                float cover = view.x / contentSize.x;
                // (capped at 3x as when the closest zoom was 4x: early on the explored caves fill the view, not a corner)
                return Mathf.Clamp(Mathf.Max(fit, cover), whole, 3f);
            }
        }

        /// <summary>The explored part of the map, in map units at zoom 1 (centre origin): rooms visited and the protagonist.</summary>
        public Rect Explored => explored;
        private Rect explored;
        // the painted map is kept between openings and rebuilt only when exploration changed (it took ~1 s every time)
        private string textureKey;
        private List<OrganicMapRenderer.Chamber> cachedChambers;
        public int TextureBuilds { get; private set; }
        public long LastPaintMs { get; private set; }

        // QA 2026-12-09: 4x was not close enough to read a dense district; chamber names and icons keep a constant
        // size on screen at any zoom, so a closer look only spreads them apart
        public const float MaxZoom = 7f;
        public Vector2 Pan => pan;
        /// <summary>Size of the view and of the map at zoom 1 (tests).</summary>
        public Vector2 ViewSize => viewport != null ? viewport.rect.size : Vector2.zero;
        public Vector2 MapSize => contentSize;

        /// <summary>Drag / click state of the left button (a drag pans, a click without moving places a marker).</summary>
        private bool leftDown, dragging;
        private Vector2 pressAt, lastPointer;
        private const float DragThreshold = 8f, EdgeMargin = 80f;
        private float legendFlash;
        private const string LegendText =
            "Rueda / + −  zoom   ·   Arrastra / WASD  desplazar   ·   C  centrar en ti   ·   O  centrar en el objetivo   ·   Clic  marcar y seguir   ·   Clic derecho  quitar   ·   Supr  borrar todas   ·   M / Esc  cerrar";
        private const string PadLegendText =
            "Stick  desplazar   ·   Gatillos  zoom   ·   L3 / R3  centrar en ti / en el objetivo   ·   A  marcar y seguir   ·   X  quitar   ·   Y  borrar todas   ·   B  cerrar";
        private RectTransform reticle;
        private TextMeshProUGUI followLabel;
        private bool usingPad;

        private Rect AreaScreenRect(AreaLabel a)
        {
            float scale = AreaFontOnScreen / AreaFontAuthored;
            Vector2 c = a.Position * zoom;
            Vector2 s = new Vector2(a.Width * scale, 44f * scale);
            return new Rect(c - s * .5f, s);
        }
        private readonly List<GameObject> icons = new List<GameObject>();
        private float iconTimer;
        private Texture2D organicTexture;
        private List<OrganicMapRenderer.Chamber> chambers = new List<OrganicMapRenderer.Chamber>();
        private static readonly Vector2 ContentSize = new Vector2(1500, 620);
        private int texW = 1800, texH = 744;
        private Vector2 contentSize = ContentSize;
        private TextMeshProUGUI objectiveLabel;
        private Image dimImage;

        protected override void Build()
        {
            // full-screen painted cartography (no boxed panel): the map is the whole view
            var dim = AbyssTheme.Image("Dim", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.025f, .008f, .018f, 1f));
            dimImage = dim;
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
                LegendText,
                19, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 44), new Vector2(1600, 28), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            legend.textWrappingMode = TextWrappingModes.NoWrap;
            legend.enableAutoSizing = true; legend.fontSizeMin = 14f; legend.fontSizeMax = 19f;
            followLabel = AbyssTheme.TextAt("Followed mark", frame, string.Empty, 21, true, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 124), new Vector2(1500, 30), TextAlignmentOptions.Center, new Color(.6f, 1f, .94f, 1f));
            followLabel.outlineWidth = .2f;
            followLabel.outlineColor = new Color32(10, 2, 6, 230);
            // the gamepad's pointer: a reticle at the centre of the view (A marks there)
            reticle = AbyssTheme.Image("Reticle", frame, "orb_empty", new Vector2(.5f, .5f), Vector2.zero, new Vector2(40, 40), new Color(.6f, 1f, .94f, .85f)).rectTransform;
            AbyssTheme.Image("Reticle dot", reticle, "orb_energy", new Vector2(.5f, .5f), Vector2.zero, new Vector2(9, 9), new Color(.8f, 1f, .97f, 1f));
            reticle.gameObject.SetActive(false);
        }

        protected override void OnOpened()
        {
            var director = Root.Director;
            if (director?.Map == null) return;
            // topological record: the organism is stretched to the frame (readability over geography)
            Vector2 size = ContentSize;
            bool geographic = CaveTerrain2D.HasCave;
            if (geographic)
            {
                // Ori-style geography: the real carved caves, aspect-correct, revealed by exploration
                var b = director.Map.WorldBounds;
                float aspect = b.height / Mathf.Max(1f, b.width);
                size = new Vector2(1780f, 1780f * aspect);
                // 1200 px across: half the pixels of 1600 for a first painting of ~1 s instead of ~2 s (the map is
                // shown upscaled when zoomed in anyway)
                texW = 1200; texH = Mathf.Clamp(Mathf.RoundToInt(1200 * aspect), 64, 1200);
            }
            else { texW = 1800; texH = 744; }
            string key = $"{director.SceneName}|{GameSession.Data?.visitedCells.Count}|{texW}x{texH}|{geographic}";
            if (organicTexture == null || key != textureKey)
            {
                if (organicTexture != null) Destroy(organicTexture);
                var paint = System.Diagnostics.Stopwatch.StartNew();
                organicTexture = geographic ? OrganicMapRenderer.BuildGeographic(director, texW, texH, out chambers)
                                            : OrganicMapRenderer.Build(director, texW, texH, out chambers);
                textureKey = key;
                cachedChambers = chambers;
                TextureBuilds++;
                LastPaintMs = paint.ElapsedMilliseconds;
                Debug.Log($"[LoadTiming] map paint {texW}x{texH}: {LastPaintMs} ms");
            }
            else chambers = cachedChambers;
            terrain.texture = organicTexture;
            // what lies beyond the painted organism takes the colour of its unexplored edge, never a black slab
            if (dimImage != null && organicTexture != null && organicTexture.isReadable)
            {
                Color edge = organicTexture.GetPixel(2, organicTexture.height / 2);
                if (edge.a > .5f) dimImage.color = new Color(edge.r, edge.g, edge.b, 1f);
            }
            contentSize = size;
            content.sizeDelta = size;
            explored = ExploredRect(director, size);
            string region = director.Layout != null ? director.Layout.regionName : director.SceneName;
            string area = director.Layout != null && director.Active != null ? director.Layout.AreaNameAt(director.Active.transform.position.x) : null;
            title.text = (region ?? "MAPA").ToUpperInvariant() + (string.IsNullOrEmpty(area) ? string.Empty : "  ·  " + area.ToUpperInvariant());
            // center on player
            zoom = targetZoom = Mathf.Clamp(Mathf.Max(zoom, 1.25f), MinZoom, MaxZoom);
            leftDown = dragging = false;
            if (director.Active != null)
            {
                var n = director.Map.WorldToNormalized(director.Active.transform.position);
                pan = -(n - new Vector2(.5f, .5f)) * size * zoom;
            }
            ClampPan();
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
            areaLabels.Clear();
            chamberLabels.Clear();
            var director = Root.Director;
            Vector2 heroWorld = director.Active != null ? (Vector2)director.Active.transform.position : Vector2.zero;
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
                float closeness = Vector2.Distance(c.Room.Rect.center, heroWorld);
                chamberLabels.Add(new AreaLabel
                {
                    Text = label, Id = c.Room.id, Position = label.rectTransform.anchoredPosition,
                    Width = Mathf.Min(260f, label.GetPreferredValues(label.text).x),
                    Priority = (c.Room.Rect.Contains(heroWorld) ? 100000 : 0) - Mathf.RoundToInt(closeness * 10f),
                });
            }
            chamberLabels.Sort((a, b) => b.Priority.CompareTo(a.Priority));
            // region names, large and calligraphic, over the explored part of each area
            string here = director.Layout != null && director.Active != null ? director.Layout.AreaAt(director.Active.transform.position.x)?.id : null;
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
                    areaLabels.Add(new AreaLabel
                    {
                        Text = name, Id = area.id, Position = name.rectTransform.anchoredPosition,
                        Width = Mathf.Min(700f, name.GetPreferredValues(name.text).x),
                        Priority = (area.id == here ? 10000 : 0) + count,
                    });
                }
            areaLabels.Sort((a, b) => b.Priority.CompareTo(a.Priority));
            ApplyTransform();
            var d = InnerAbyss2D.Core.GameSession.Data;
            var objective = StoryObjectives2D.Current(director.Layout);
            progress.text = $"HABITACIONES {visited}/{total}   ·   FRAGMENTOS DE MEMORIA {d?.memoryFragments ?? 0}   ·   MUTÁGENO {d?.mutagen ?? 0}";
            if (objectiveLabel != null) objectiveLabel.text = objective != null ? "OBJETIVO  ·  " + objective.text.ToUpperInvariant() : string.Empty;
        }

        protected override void OnClosed() => ObjectiveGuide2D.Ensure().Pulse(4f);

        /// <summary>Puts a world point at the centre of the view (at the current zoom; clamped to the map).</summary>
        public void CenterOnWorld(Vector2 world)
        {
            var director = Root != null ? Root.Director : null;
            if (director?.Map == null) return;
            var n = director.Map.WorldToNormalized(world);
            pan = -(n - new Vector2(.5f, .5f)) * contentSize * zoom;
            ClampPan();
            ApplyTransform();
        }

        /// <summary>C / L3: back to where the protagonist stands.</summary>
        public void CenterOnPlayer()
        {
            var director = Root != null ? Root.Director : null;
            if (director?.Active != null) CenterOnWorld(director.Active.transform.position);
        }

        /// <summary>O / R3: the current story objective (or the followed mark when there is none).</summary>
        public void CenterOnObjective()
        {
            var director = Root != null ? Root.Director : null;
            if (director == null) return;
            var o = StoryObjectives2D.Current(director.Layout);
            if (o != null) { CenterOnWorld(new Vector2(o.x, o.y)); return; }
            var mark = director.Map != null ? director.Map.FollowedMarker : null;
            if (mark != null) CenterOnWorld(new Vector2(mark.x, mark.y));
        }

        private void ApplyTransform()
        {
            content.localScale = Vector3.one * zoom;
            content.anchoredPosition = pan;
            // chamber names appear only when looking closer; region names carry the overview
            LayoutAreaLabels();
        }

        private void LayoutAreaLabels()
        {
            float scale = AreaFontOnScreen / AreaFontAuthored / Mathf.Max(.01f, zoom);
            var shown = new List<Rect>();
            foreach (var a in areaLabels)
            {
                if (a.Text == null) continue;
                a.Text.rectTransform.localScale = Vector3.one * scale;   // constant size on screen
                Rect r = AreaScreenRect(a);
                Rect padded = new Rect(r.x - LabelPadding, r.y - LabelPadding * .5f, r.width + LabelPadding * 2f, r.height + LabelPadding);
                bool free = true;
                foreach (var s in shown) if (s.Overlaps(padded)) { free = false; break; }
                a.Text.alpha = free ? .92f : 0f;
                if (free) shown.Add(padded);
            }
            // chamber names appear only when looking closer (region names carry the overview), at a constant size,
            // never over a region name or another chamber name
            float roomAlpha = Mathf.Clamp01((zoom - 1.6f) / .5f);
            float roomScale = RoomFontOnScreen / RoomFontAuthored;
            foreach (var a in chamberLabels)
            {
                if (a.Text == null) continue;
                a.Text.rectTransform.localScale = Vector3.one * (roomScale / Mathf.Max(.01f, zoom));
                if (roomAlpha <= 0f) { a.Text.alpha = 0f; continue; }
                Rect r = LabelRect(a, roomScale, 24f);
                Rect padded = new Rect(r.x - 6f, r.y - 2f, r.width + 12f, r.height + 4f);
                bool free = true;
                foreach (var s in shown) if (s.Overlaps(padded)) { free = false; break; }
                a.Text.alpha = free ? roomAlpha : 0f;
                if (free) shown.Add(padded);
            }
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
                if (Mathf.Abs(scroll) > .01f) targetZoom = Mathf.Clamp(targetZoom * (scroll > 0 ? 1.18f : 1f / 1.18f), MinZoom, MaxZoom);
            }
            if (keyboard != null)
            {
                if (keyboard.equalsKey.isPressed || keyboard.numpadPlusKey.isPressed) targetZoom = Mathf.Clamp(targetZoom * (1f + dt * 1.8f), MinZoom, MaxZoom);
                if (keyboard.minusKey.isPressed || keyboard.numpadMinusKey.isPressed) targetZoom = Mathf.Clamp(targetZoom / (1f + dt * 1.8f), MinZoom, MaxZoom);
                Vector2 move = Vector2.zero;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x += 1;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x -= 1;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y -= 1;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y += 1;
                pan += move * 700f * dt;
                if (keyboard.deleteKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame) ClearAllMarkers();
                if (keyboard.cKey.wasPressedThisFrame) CenterOnPlayer();
                if (keyboard.oKey.wasPressedThisFrame) CenterOnObjective();
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                // left stick / d-pad look around, triggers zoom, Y clears the player's own marks
                Vector2 look = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
                if (look.sqrMagnitude > .04f) pan -= Vector2.ClampMagnitude(look, 1f) * 700f * dt;
                float zoomIn = pad.rightTrigger.ReadValue(), zoomOut = pad.leftTrigger.ReadValue();
                if (zoomIn > .1f) targetZoom = Mathf.Clamp(targetZoom * (1f + dt * 1.8f * zoomIn), MinZoom, MaxZoom);
                if (zoomOut > .1f) targetZoom = Mathf.Clamp(targetZoom / (1f + dt * 1.8f * zoomOut), MinZoom, MaxZoom);
                if (pad.buttonNorth.wasPressedThisFrame) ClearAllMarkers();
                if (pad.buttonSouth.wasPressedThisFrame) HandleClick(ViewCentreOnScreen(), true);
                if (pad.buttonWest.wasPressedThisFrame) HandleClick(ViewCentreOnScreen(), false);
                if (pad.leftStickButton.wasPressedThisFrame) { CenterOnPlayer(); SetPadMode(true); }
                if (pad.rightStickButton.wasPressedThisFrame) { CenterOnObjective(); SetPadMode(true); }
                if (look.sqrMagnitude > .04f || zoomIn > .1f || zoomOut > .1f || pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
                    || pad.buttonNorth.wasPressedThisFrame) SetPadMode(true);
            }
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.wasPressedThisFrame)) SetPadMode(false);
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
            if (mouse != null) HandlePointer(mouse);
            ClampPan();
            ApplyTransform();
            if (legendFlash > 0f && (legendFlash -= dt) <= 0f) { legend.text = usingPad ? PadLegendText : LegendText; legend.color = AbyssTheme.IvoryDim; }
            iconTimer -= dt;
            if (iconTimer <= 0f) { iconTimer = .25f; RebuildIcons(); }
        }

        /// <summary>Left button: press, then a drag pans the map with the pointer; a release without moving places a marker.
        /// Right button: removes the marker under the pointer.</summary>
        private void HandlePointer(Mouse mouse)
        {
            Vector2 at = mouse.position.ReadValue();
            if (mouse.rightButton.wasPressedThisFrame) HandleClick(at, false);
            if (mouse.leftButton.wasPressedThisFrame && RectTransformUtility.RectangleContainsScreenPoint(viewport, at, null))
            {
                leftDown = true;
                dragging = false;
                pressAt = lastPointer = at;
            }
            if (!leftDown) return;
            if (mouse.leftButton.isPressed)
            {
                if (!dragging && (at - pressAt).sqrMagnitude > DragThreshold * DragThreshold) dragging = true;
                if (dragging) DragBy(at - lastPointer);
                lastPointer = at;
                return;
            }
            leftDown = false;
            if (!dragging) HandleClick(at, true);
            dragging = false;
        }

        /// <summary>Moves the map with the pointer (screen pixels to canvas units), as a drag of the paper.</summary>
        public void DragBy(Vector2 screenDelta)
        {
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            pan += screenDelta / Mathf.Max(.01f, scale);
            ClampPan();
            ApplyTransform();
        }

        /// <summary>The map never leaves the view: larger than the view, its edges stop a margin inside it; smaller, it stays centred.</summary>
        /// <summary>The view never leaves the explored part: wider than the view, its edges stop a margin inside it;
        /// narrower, it stays centred.</summary>
        private void ClampPan()
        {
            if (viewport == null) return;
            Rect area = explored.width > 1f && explored.height > 1f ? explored : new Rect(-contentSize * .5f, contentSize);
            Vector2 halfView = viewport.rect.size * .5f / Mathf.Max(.01f, zoom);
            float margin = EdgeMargin / Mathf.Max(.01f, zoom);
            Vector2 c = -pan / Mathf.Max(.01f, zoom);   // map point at the centre of the view
            c.x = area.width * .5f + margin > halfView.x ? Mathf.Clamp(c.x, area.xMin + halfView.x - margin, area.xMax - halfView.x + margin) : area.center.x;
            c.y = area.height * .5f + margin > halfView.y ? Mathf.Clamp(c.y, area.yMin + halfView.y - margin, area.yMax - halfView.y + margin) : area.center.y;
            // and never past the edge of the organism itself: the view starts at the limit of the map (a black band
            // showed beside the caves of the Despertar, at the western end of the world)
            Rect whole = new Rect(-contentSize * .5f, contentSize);
            c.x = whole.width > halfView.x * 2f ? Mathf.Clamp(c.x, whole.xMin + halfView.x, whole.xMax - halfView.x) : whole.center.x;
            c.y = whole.height > halfView.y * 2f ? Mathf.Clamp(c.y, whole.yMin + halfView.y, whole.yMax - halfView.y) : whole.center.y;
            pan = -c * zoom;
        }

        /// <summary>Visited rooms and the protagonist, in map units at zoom 1 (centre origin), with a little air around.</summary>
        private static Rect ExploredRect(GameplayDirector2D director, Vector2 size)
        {
            var map = director.Map;
            bool any = false;
            Vector2 min = Vector2.zero, max = Vector2.zero;
            void Add(Vector2 world)
            {
                Vector2 local = (map.WorldToNormalized(world) - new Vector2(.5f, .5f)) * size;
                if (!any) { min = max = local; any = true; return; }
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            foreach (var room in map.VisitedRooms()) { var r = room.Rect; Add(r.min); Add(r.max); }
            if (director.Active != null) Add(director.Active.transform.position);
            if (!any) return new Rect(-size * .5f, size);
            Vector2 pad = new Vector2(Mathf.Max(60f, (max.x - min.x) * .06f), Mathf.Max(40f, (max.y - min.y) * .08f));
            min -= pad; max += pad;
            // never smaller than a readable frame (a single room is not a map)
            Vector2 minSize = new Vector2(380f, 200f), c = (min + max) * .5f, s = Vector2.Max(max - min, minSize);
            return new Rect(c - s * .5f, s);
        }

        /// <summary>Removes every mark the player placed on this map (Supr / Backspace / gamepad Y).</summary>
        public int ClearAllMarkers()
        {
            var map = Root.Director?.Map;
            if (map == null) return 0;
            int removed = map.ClearMarkers();
            FlashLegend(removed > 0 ? $"Marcas borradas ({removed})" : "No hay marcas que borrar");
            RebuildIcons();
            return removed;
        }

        private void FlashLegend(string text)
        {
            legend.text = text;
            legend.color = new Color(1f, .78f, .55f, 1f);
            legendFlash = 3f;
        }

        private void SetPadMode(bool pad)
        {
            if (usingPad == pad) return;
            usingPad = pad;
            if (reticle != null) reticle.gameObject.SetActive(pad);
            if (legendFlash <= 0f) legend.text = pad ? PadLegendText : LegendText;
        }

        /// <summary>The centre of the view in screen pixels (where the gamepad reticle sits).</summary>
        private Vector2 ViewCentreOnScreen() => RectTransformUtility.WorldToScreenPoint(null, viewport.TransformPoint(viewport.rect.center));

        private void HandleClick(Vector2 screen, bool place)
        {
            var map = Root.Director.Map;
            if (!RectTransformUtility.RectangleContainsScreenPoint(viewport, screen, null)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(content, screen, null, out var local)) return;
            var size = content.rect.size;
            var n = new Vector2(local.x / size.x + .5f, local.y / size.y + .5f);
            if (n.x < 0f || n.x > 1f || n.y < 0f || n.y > 1f) return;   // outside the organism: no marker in the void
            // the pin under the pointer: a radius of ~22 px on screen (2.5 world units was a speck next to a 34 px pin)
            float radius = 22f / Mathf.Max(.2f, zoom) / Mathf.Max(1f, size.x) * map.WorldBounds.width;
            if (place) MarkOrFollowAt(map.NormalizedToWorld(n), radius);
            else map.RemoveMarkerNear(map.NormalizedToWorld(n), radius);
            RebuildIcons();
        }

        /// <summary>
        /// A click (or A) on the map: on a marker, follow it or stop following it; elsewhere a new marker that the guide
        /// follows at once, settled on a sanctuary or known place when one is under the pointer.
        /// </summary>
        public void MarkOrFollowAt(Vector2 world, float radius)
        {
            var map = Root.Director.Map;
            if (AccessibilitySettings.MapSignals != AccessibilitySettings.SignalsAll)
            {
                FlashLegend("Las señales del mapa están ocultas (Opciones · Guía)");
                return;
            }
            var existing = map.MarkerNear(world, radius);
            if (existing != null)
            {
                bool stop = existing.type == MapSystem2D.FollowedType;
                map.Follow(stop ? null : existing);
                FlashLegend(stop ? "Ya no sigues esa marca" : "Sigues esta marca: la flecha cian te guía hasta ella");
            }
            else
            {
                foreach (var (position, _, _) in map.KnownPoints())
                    if (Vector2.Distance(position, world) <= radius) { world = position; break; }
                if (!map.AddFollowedMarker(world))
                    FlashLegend($"Ya hay {MapSystem2D.MaxMarkers} marcas: quita una (clic derecho / X) o bórralas todas (Supr / Y)");
                else FlashLegend("Marca puesta: la flecha cian te guía hasta ella");
            }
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
            int signals = AccessibilitySettings.MapSignals;
            if (signals == AccessibilitySettings.SignalsAll)
                AddPlaceSigns(director, map, inv);
            // where to go now (Ori-style): a pulsing golden marker with its short line
            var objective = StoryObjectives2D.Current(director.Layout);
            if (objective != null && signals != AccessibilitySettings.SignalsNone)
            {
                float pulse = 1f + .25f * Mathf.Sin(Time.unscaledTime * 5f);
                var at = new Vector2(objective.x, objective.y + .6f);
                AddIcon(map, at, "orb_empty", 70 * inv * pulse, new Color(1f, .82f, .45f, .55f));
                AddIcon(map, at, "map_marker", 44 * inv, new Color(1f, .86f, .5f, 1f));
                // the objective's text lives in the footer only: an in-map label collided with region names
            }
            // the mark the guide follows (cyan, like its arrow): shown unless every sign is hidden
            var followed = map.FollowedMarker;
            if (followed != null && signals != AccessibilitySettings.SignalsNone)
            {
                float pulse = 1f + .22f * Mathf.Sin(Time.unscaledTime * 4f);
                var at = new Vector2(followed.x, followed.y);
                AddIcon(map, at, "orb_empty", 62 * inv * pulse, new Color(.55f, 1f, .94f, .55f));
                AddIcon(map, at, "map_marker", 40 * inv, new Color(.6f, 1f, .94f, 1f));
            }
            if (followLabel != null)
                followLabel.text = followed != null ? "SIGUES TU MARCA  ·  LA FLECHA CIAN TE GUÍA" : string.Empty;
            if (director.Companion != null)
                AddIcon(map, director.Companion.transform.position, "orb_empty", 22 * inv, director.Companion == director.Kael ? AbyssTheme.KaelAccent : AbyssTheme.CeroAccent);
            if (director.Active != null)
                AddIcon(map, director.Active.transform.position, "map_player", 38 * inv, director.Active == director.Kael ? AbyssTheme.KaelAccent : AbyssTheme.CeroAccent);
        }

        /// <summary>Rests, sealed passages, checkpoints, the boss, hinted secrets and the player's own marks.</summary>
        private void AddPlaceSigns(GameplayDirector2D director, MapSystem2D map, float inv)
        {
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
                if (marker.type != MapSystem2D.FollowedType)
                    AddIcon(map, new Vector2(marker.x, marker.y), "map_marker", 34 * inv, AbyssTheme.Ivory);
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
