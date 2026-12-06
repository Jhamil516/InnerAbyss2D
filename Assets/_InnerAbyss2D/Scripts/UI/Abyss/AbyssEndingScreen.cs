using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Acto IV · the presentation of an ending (guion FC-04/05, FK-04/05): a veil over the world, full-screen plates that
    /// cross-fade (the montage), one caption at a time, the title card «FINAL — …» and the final menu — «Revive la
    /// decisión», Créditos, Menú principal. Driven step by step by FinalEnding2D; it never closes by Esc.
    /// </summary>
    public sealed class AbyssEndingScreen : AbyssScreen
    {
        public override bool PausesTime => false;
        public override bool ClosableByBack => false;

        private Image veil, plateA, plateB;

        // ------------------------------------------------------------------ shots: layered plates with a camera (Ken Burns), particles, alarm
        public struct ShotLayer
        {
            public Sprite sprite;
            public Color tint;
            public float scale0, scale1;          // relative to «cover the screen»
            public Vector2 pan0, pan1;            // offset in reference pixels
            public float fit;                     // > 0: a centred illustration of this height (px) instead of covering the screen
            public float rot;                     // degrees
            public bool framed;                   // a camera on the illustration: focus + zoom (see Frame)
            public Vector2 focus0, focus1;        // point of the picture at the centre of the screen (0..1, origin bottom-left)
            public static ShotLayer Cover(Sprite s, Color tint, float scale0 = 1.04f, float scale1 = 1.12f, Vector2 pan0 = default, Vector2 pan1 = default)
                => new ShotLayer { sprite = s, tint = tint, scale0 = scale0, scale1 = scale1, pan0 = pan0, pan1 = pan1 };
            public static ShotLayer Fit(Sprite s, Color tint, float height, float scale0 = 1f, float scale1 = 1.06f)
                => new ShotLayer { sprite = s, tint = tint, scale0 = scale0, scale1 = scale1, fit = height };

            /// <summary>
            /// A camera on a cinematic plate: the picture covers the screen (aspect kept, never stretched) and travels from
            /// <paramref name="focus0"/> at <paramref name="zoom0"/> to <paramref name="focus1"/> at <paramref name="zoom1"/>
            /// (zoom 1 = the whole picture). The focus is clamped on the real screen so an edge of the picture never shows.
            /// </summary>
            public static ShotLayer Frame(Sprite s, Color tint, Vector2 focus0, float zoom0, Vector2 focus1, float zoom1)
                => new ShotLayer { sprite = s, tint = tint, scale0 = Mathf.Max(1f, zoom0), scale1 = Mathf.Max(1f, zoom1), framed = true, focus0 = focus0, focus1 = focus1 };
        }

        private sealed class ShotGroup
        {
            public RectTransform root;
            public CanvasGroup group;
            public readonly Image[] images = new Image[3];
            public ShotLayer[] layers = new ShotLayer[0];
            public float u;                       // progress of its camera (kept to re-place it when the screen changes size)
        }

        private ShotGroup shotA, shotB, shotFront;
        private Image captionShade;
        private float shotT, shotSeconds = 6f, alarmLevel;
        private string particleKind;
        private Image alarm;
        private RectTransform particleRoot;
        private readonly System.Collections.Generic.List<(RectTransform rt, Image img, Vector2 v, float life, float age, float spin)> particles =
            new System.Collections.Generic.List<(RectTransform, Image, Vector2, float, float, float)>();
        private float particleTimer;
        public int ShotsShown { get; private set; }
        public string ParticleKind => particleKind;
        public bool AlarmOn => alarmLevel > 0f;
        public Sprite CurrentShot => shotFront != null && shotFront.layers.Length > 0 ? shotFront.layers[0].sprite : null;
        public float ShotProgress => shotSeconds > 0f ? Mathf.Clamp01(shotT / shotSeconds) : 1f;
        private TextMeshProUGUI caption, title, subtitle;
        private RectTransform menu;
        private Button revive, mainMenu;
        private RectTransform creditsHolder;
        private float veilTarget, veilSpeed = 1f, plateTargetA, plateTargetB, captionTarget, titleTarget;
        private bool frontIsA;
        private Color veilColor = Color.black;

        public bool MenuShown => menu != null && menu.gameObject.activeSelf;
        public bool CreditsShown => creditsHolder != null && creditsHolder.childCount > 0 && creditsHolder.gameObject.activeSelf;
        public string Caption => caption != null ? caption.text : string.Empty;
        public string TitleText => title != null ? title.text : string.Empty;
        public float VeilAlpha => veil != null ? veil.color.a : 0f;
        public Sprite CurrentPlate => frontIsA ? plateA.sprite : plateB.sprite;

        protected override void Build()
        {
            veil = Full("Veil", new Color(0f, 0f, 0f, 0f));
            plateA = Full("Plate A", new Color(1f, 1f, 1f, 0f));
            plateB = Full("Plate B", new Color(1f, 1f, 1f, 0f));
            shotA = BuildShotGroup("Shot A");
            shotB = BuildShotGroup("Shot B");
            particleRoot = AbyssTheme.Stretch("Particles", transform);
            alarm = Full("Alarm", new Color(.9f, .05f, .08f, 0f));
            alarm.raycastTarget = false;
            var shade = captionShade = AbyssTheme.Image("Caption shade", transform, null, new Vector2(.5f, 0f), new Vector2(0, 110), new Vector2(1920, 220), new Color(0f, 0f, 0f, .45f));
            shade.raycastTarget = false;
            caption = AbyssTheme.TextAt("Caption", transform, string.Empty, 32, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(1500, 140), TextAlignmentOptions.Center, AbyssTheme.Ivory);
            caption.textWrappingMode = TextWrappingModes.Normal;
            caption.outlineWidth = .14f;                         // reads over the pale streets as over the dark organism
            caption.outlineColor = new Color32(8, 6, 8, 190);
            caption.alpha = 0f;
            title = AbyssTheme.TextAt("Title", transform, string.Empty, 64, true, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(1600, 90), TextAlignmentOptions.Center);
            title.outlineWidth = .12f;
            title.alpha = 0f;
            subtitle = AbyssTheme.TextAt("Subtitle", transform, string.Empty, 28, false, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 56), new Vector2(1400, 50), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            subtitle.alpha = 0f;
            menu = AbyssTheme.Rect("Final menu", transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -150), new Vector2(700, 300));
            revive = AbyssTheme.Button("Revive", menu, "REVIVE LA DECISIÓN", new Vector2(620, 74), () => ReviveRequested?.Invoke());
            revive.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 90);
            var credits = AbyssTheme.Button("Credits", menu, "CRÉDITOS", new Vector2(620, 74), ShowCredits);
            credits.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
            mainMenu = AbyssTheme.Button("Menu", menu, "MENÚ PRINCIPAL", new Vector2(620, 74), () => MenuRequested?.Invoke());
            mainMenu.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -90);
            menu.gameObject.SetActive(false);
            creditsHolder = AbyssTheme.Stretch("Credits holder", transform);
            creditsHolder.gameObject.SetActive(false);
        }

        private ShotGroup BuildShotGroup(string name)
        {
            var g = new ShotGroup { root = AbyssTheme.Stretch(name, transform) };
            g.group = g.root.gameObject.AddComponent<CanvasGroup>();
            g.group.alpha = 0f;
            g.group.blocksRaycasts = false;
            for (int i = 0; i < 3; i++)
            {
                var img = AbyssTheme.Image("Layer " + i, g.root, null, new Vector2(.5f, .5f), Vector2.zero, new Vector2(10, 10), Color.white);
                img.raycastTarget = false;
                img.enabled = false;
                g.images[i] = img;
            }
            return g;
        }

        /// <summary>
        /// A shot of the montage: up to three layers (each with its own scale and pan over <paramref name="seconds"/>: parallax),
        /// cross-faded from the previous shot; optional particles ("embers", "petals", "ash", "spores") and an alarm pulse.
        /// </summary>
        /// <summary>The picture of every shot shown so far (sprite name, or texture name), oldest first.</summary>
        public readonly System.Collections.Generic.List<string> ShotHistory = new System.Collections.Generic.List<string>();

        public void Shot(ShotLayer[] layers, string text, float seconds, string particles = null, bool alarmOn = false, float fade = 1.4f)
        {
            ShotsShown++;
            var first = layers != null && layers.Length > 0 ? layers[0].sprite : null;
            if (first != null) ShotHistory.Add(!string.IsNullOrEmpty(first.name) ? first.name : first.texture != null ? first.texture.name : string.Empty);
            var back = shotFront == shotA ? shotB : shotA;
            back.layers = layers ?? new ShotLayer[0];
            for (int i = 0; i < back.images.Length; i++)
            {
                var img = back.images[i];
                bool on = i < back.layers.Length && back.layers[i].sprite != null;
                img.enabled = on;
                if (!on) continue;
                img.sprite = back.layers[i].sprite;
                img.color = back.layers[i].tint.a <= 0f ? Color.white : back.layers[i].tint;
                img.preserveAspect = back.layers[i].fit > 0f;
            }
            back.root.SetAsLastSibling();
            particleRoot.SetAsLastSibling();
            alarm.transform.SetAsLastSibling();
            captionShade.transform.SetAsLastSibling();
            caption.transform.SetAsLastSibling();
            title.transform.SetAsLastSibling();
            subtitle.transform.SetAsLastSibling();
            menu.SetAsLastSibling();
            creditsHolder.SetAsLastSibling();
            shotFront = back;
            shotT = 0f;
            shotSeconds = Mathf.Max(.5f, seconds);
            shotFade = Mathf.Max(.05f, fade);
            particleKind = particles;
            alarmLevel = alarmOn ? 1f : 0f;
            PlaceShot(shotFront, 0f);
            SetCaption(text);
        }

        private float shotFade = 1.4f;

        // the screen changed size (window, resolution, a capture): the plates are framed again for it, never stretched
        private void OnRectTransformDimensionsChange()
        {
            foreach (var g in new[] { shotA, shotB })
                if (g != null && g.layers.Length > 0) PlaceShot(g, g.u);
        }

        private void PlaceShot(ShotGroup g, float u)
        {
            g.u = u;
            var rect = ((RectTransform)transform).rect;
            float W = Mathf.Max(1f, rect.width), H = Mathf.Max(1f, rect.height);
            float e = u * u * (3f - 2f * u);
            for (int i = 0; i < g.layers.Length && i < g.images.Length; i++)
            {
                var L = g.layers[i];
                if (L.sprite == null) continue;
                var rt = g.images[i].rectTransform;
                float aspect = L.sprite.rect.width / Mathf.Max(1f, L.sprite.rect.height);
                Vector2 size = L.fit > 0f ? new Vector2(L.fit * aspect, L.fit) : (W / H > aspect ? new Vector2(W, W / aspect) : new Vector2(H * aspect, H));
                rt.sizeDelta = size;
                float scale = Mathf.Lerp(L.scale0 <= 0f ? 1f : L.scale0, L.scale1 <= 0f ? 1f : L.scale1, e);
                rt.localScale = Vector3.one * scale;
                if (L.framed)
                {
                    // the focused point to the centre, without ever uncovering the screen
                    Vector2 shown = size * scale, f = Vector2.Lerp(L.focus0, L.focus1, e);
                    Vector2 pan = new Vector2(-(f.x - .5f) * shown.x, -(f.y - .5f) * shown.y);
                    Vector2 room = new Vector2(Mathf.Max(0f, (shown.x - W) * .5f), Mathf.Max(0f, (shown.y - H) * .5f));
                    rt.anchoredPosition = new Vector2(Mathf.Clamp(pan.x, -room.x, room.x), Mathf.Clamp(pan.y, -room.y, room.y));
                }
                else rt.anchoredPosition = Vector2.Lerp(L.pan0, L.pan1, e);
                rt.localRotation = Quaternion.Euler(0f, 0f, L.rot);
            }
        }

        public void ClearShots()
        {
            shotFront = null;
            particleKind = null;
            alarmLevel = 0f;
        }

        private void UpdateShots(float dt)
        {
            foreach (var g in new[] { shotA, shotB })
            {
                if (g == null) continue;
                // a cross-fade never lets the world show through: the shot going out stays whole under the one coming in
                // (drawn on top) until that one is whole; only then it goes. With no shot at all, both fade out.
                bool covering = shotFront != null && g != shotFront && shotFront.group.alpha < .999f;
                float target = g == shotFront ? 1f : covering ? g.group.alpha : 0f;
                g.group.alpha = Mathf.MoveTowards(g.group.alpha, target, dt / shotFade);
            }
            if (shotFront != null)
            {
                shotT += dt;
                PlaceShot(shotFront, Mathf.Clamp01(shotT / shotSeconds));
            }
            // alarm: a red pulse (slow and faint when flashes are reduced)
            bool calm = AccessibilitySettings.ReduceFlashes;
            float pulse = alarmLevel > 0f ? (calm ? .12f + .06f * Mathf.Sin(Time.unscaledTime * 2f) : .22f + .2f * Mathf.Sin(Time.unscaledTime * 7f)) : 0f;
            alarm.color = new Color(.9f, .05f, .08f, Mathf.MoveTowards(alarm.color.a, Mathf.Max(0f, pulse), dt * 2f));
            // particles of the shot
            if (!string.IsNullOrEmpty(particleKind))
            {
                particleTimer -= dt;
                if (particleTimer <= 0f && particles.Count < 70) { particleTimer = .06f; SpawnParticle(); }
            }
            var rect = ((RectTransform)transform).rect;
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.age += dt;
                p.rt.anchoredPosition += p.v * dt;
                p.rt.Rotate(0f, 0f, p.spin * dt);
                float a = Mathf.Clamp01(p.age / .4f) * Mathf.Clamp01((p.life - p.age) / .8f);
                var c = p.img.color; c.a = a * .85f; p.img.color = c;
                if (p.age >= p.life || Mathf.Abs(p.rt.anchoredPosition.y) > rect.height) { Destroy(p.rt.gameObject); particles.RemoveAt(i); }
                else particles[i] = p;
            }
        }

        private void SpawnParticle()
        {
            var rect = ((RectTransform)transform).rect;
            float W = rect.width, H = rect.height;
            Color col; Vector2 pos, v; float size;
            switch (particleKind)
            {
                case "petals": col = new Color(1f, .55f, .62f); pos = new Vector2(UnityEngine.Random.Range(-W * .5f, W * .5f), H * .55f); v = new Vector2(UnityEngine.Random.Range(-40f, 40f), UnityEngine.Random.Range(-90f, -50f)); size = UnityEngine.Random.Range(10f, 18f); break;
                case "ash": col = new Color(.75f, .72f, .74f); pos = new Vector2(UnityEngine.Random.Range(-W * .5f, W * .5f), H * .55f); v = new Vector2(UnityEngine.Random.Range(-30f, 30f), UnityEngine.Random.Range(-60f, -30f)); size = UnityEngine.Random.Range(4f, 9f); break;
                case "spores": col = new Color(.6f, 1f, .5f); pos = new Vector2(UnityEngine.Random.Range(-W * .5f, W * .5f), -H * .55f); v = new Vector2(UnityEngine.Random.Range(-25f, 25f), UnityEngine.Random.Range(40f, 90f)); size = UnityEngine.Random.Range(5f, 11f); break;
                default: col = new Color(1f, .45f, .25f); pos = new Vector2(UnityEngine.Random.Range(-W * .5f, W * .5f), -H * .55f); v = new Vector2(UnityEngine.Random.Range(-30f, 30f), UnityEngine.Random.Range(60f, 120f)); size = UnityEngine.Random.Range(4f, 9f); break;
            }
            var img = AbyssTheme.Image("Particle", particleRoot, "orb_energy", new Vector2(.5f, .5f), pos, new Vector2(size, size * (particleKind == "petals" ? .6f : 1f)), new Color(col.r, col.g, col.b, 0f));
            img.raycastTarget = false;
            particles.Add((img.rectTransform, img, v, UnityEngine.Random.Range(3f, 6f), 0f, particleKind == "petals" ? UnityEngine.Random.Range(-90f, 90f) : 0f));
        }

        public event Action ReviveRequested;
        public event Action MenuRequested;

        private Image Full(string name, Color color)
        {
            var img = AbyssTheme.Image(name, transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, color);
            img.rectTransform.anchorMin = Vector2.zero; img.rectTransform.anchorMax = Vector2.one; img.rectTransform.sizeDelta = Vector2.zero;
            img.raycastTarget = name == "Veil";
            img.preserveAspect = false;
            return img;
        }

        /// <summary>Opens the presentation over the world (nothing visible yet).</summary>
        public void Begin()
        {
            veilTarget = 0f;
            veil.color = new Color(veilColor.r, veilColor.g, veilColor.b, 0f);
            plateTargetA = plateTargetB = captionTarget = titleTarget = 0f;
            caption.text = title.text = subtitle.text = string.Empty;
            menu.gameObject.SetActive(false);
            creditsHolder.gameObject.SetActive(false);
            Open();
        }

        /// <summary>Fades the veil (black, or white for a blow when flashes are allowed) to <paramref name="alpha"/>.</summary>
        public void Veil(float alpha, float seconds, bool white = false)
        {
            veilColor = white && !AccessibilitySettings.ReduceFlashes ? new Color(1f, .97f, .94f) : Color.black;
            veil.color = new Color(veilColor.r, veilColor.g, veilColor.b, veil.color.a);
            veilTarget = Mathf.Clamp01(alpha);
            veilSpeed = seconds <= 0f ? 999f : 1f / seconds;
        }

        /// <summary>Cross-fades to a new plate of the montage with its caption.</summary>
        public void Plate(Sprite sprite, Color tint, string text)
        {
            frontIsA = !frontIsA;
            var front = frontIsA ? plateA : plateB;
            front.sprite = sprite;
            front.color = new Color(tint.r, tint.g, tint.b, 0f);
            if (frontIsA) { plateTargetA = 1f; plateTargetB = 0f; } else { plateTargetB = 1f; plateTargetA = 0f; }
            SetCaption(text);
        }

        public void ClearPlates() { plateTargetA = plateTargetB = 0f; SetCaption(null); ClearShots(); }

        public void SetCaption(string text)
        {
            caption.text = text ?? string.Empty;
            caption.fontSize = 32f * AccessibilitySettings.TextScale;
            caption.alpha = 0f;
            captionTarget = string.IsNullOrEmpty(text) ? 0f : 1f;
        }

        public void Title(string text, string sub)
        {
            title.text = text ?? string.Empty;
            subtitle.text = sub ?? string.Empty;
            title.alpha = subtitle.alpha = 0f;
            titleTarget = string.IsNullOrEmpty(text) ? 0f : 1f;
        }

        public void ShowMenu(bool canRevive)
        {
            menu.gameObject.SetActive(true);
            revive.interactable = canRevive;
            AbyssTheme.Select(canRevive ? revive.gameObject : mainMenu.gameObject);
        }

        public void ShowCredits()
        {
            creditsHolder.gameObject.SetActive(true);
            menu.gameObject.SetActive(false);
            if (creditsHolder.childCount == 0)
            {
                var c = AbyssCredits.Create(creditsHolder, HideCredits);
                if (c != null && c.BackButton != null) AbyssTheme.Select(c.BackButton.gameObject);
            }
        }

        public void HideCredits()
        {
            creditsHolder.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
            AbyssTheme.Select(revive.interactable ? revive.gameObject : mainMenu.gameObject);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var v = veil.color;
            v.a = Mathf.MoveTowards(v.a, veilTarget, veilSpeed * dt);
            veil.color = new Color(veilColor.r, veilColor.g, veilColor.b, v.a);
            Fade(plateA, plateTargetA, dt * .7f);
            Fade(plateB, plateTargetB, dt * .7f);
            caption.alpha = Mathf.MoveTowards(caption.alpha, captionTarget, dt * 1.2f);
            // the shade lies under a caption only: a picture without words keeps its whole frame
            var sc = captionShade.color;
            captionShade.color = new Color(sc.r, sc.g, sc.b, .5f * caption.alpha);
            title.alpha = Mathf.MoveTowards(title.alpha, titleTarget, dt * .5f);
            subtitle.alpha = Mathf.MoveTowards(subtitle.alpha, titleTarget, dt * .4f);
            UpdateShots(dt);
        }

        private static void Fade(Image img, float target, float step)
        {
            var c = img.color;
            c.a = Mathf.MoveTowards(c.a, target, step);
            img.color = c;
        }

        // ------------------------------------------------------------------ plates
        /// <summary>A plate from a texture in Resources (painted interiors of the acts).</summary>
        public static Sprite PlateFrom(string resourcePath)
        {
            var tex = Resources.Load<Texture2D>(resourcePath);
            return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f) : null;
        }

        /// <summary>FC-04: the human world as abstract silhouettes (blocks on a pale sky), never people in close-up.</summary>
        public static Sprite HumanWorldPlate(int seed)
        {
            const int w = 640, h = 360;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Human world (abstract)", wrapMode = TextureWrapMode.Clamp };
            var rng = new System.Random(seed);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h;
                Color sky = Color.Lerp(new Color(.72f, .78f, .8f), new Color(.88f, .9f, .86f), v);
                for (int x = 0; x < w; x++) px[y * w + x] = sky;
            }
            for (int layer = 0; layer < 2; layer++)
            {
                Color block = layer == 0 ? new Color(.52f, .56f, .6f) : new Color(.2f, .23f, .26f);
                int x = 0;
                while (x < w)
                {
                    int bw = 18 + rng.Next(layer == 0 ? 40 : 60);
                    int bh = (layer == 0 ? 80 : 50) + rng.Next(layer == 0 ? 140 : 170);
                    for (int yy = 0; yy < bh && yy < h; yy++)
                        for (int xx = x; xx < x + bw && xx < w; xx++)
                        {
                            bool window = layer == 1 && (xx - x) % 7 > 3 && yy % 9 > 5 && rng.Next(4) == 0;
                            px[yy * w + xx] = window ? new Color(.85f, .82f, .6f) : block;
                        }
                    x += bw + rng.Next(6);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
        }

        /// <summary>FK-05: an abstract human laboratory — monitors with readings, distant silhouettes and a capsule with a new,
        /// faint green sample (another creation, never Cero).</summary>
        public static Sprite LaboratoryPlate()
        {
            const int w = 640, h = 360;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Laboratory (abstract)", wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = Color.Lerp(new Color(.03f, .06f, .07f), new Color(.08f, .13f, .14f), y / (float)h);
            void Rect(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++)
                    for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x1); x++) px[y * w + x] = c;
            }
            // floor and desks
            Rect(0, 0, w, 60, new Color(.05f, .08f, .09f));
            Rect(40, 60, 250, 90, new Color(.12f, .16f, .17f));
            Rect(390, 60, 600, 90, new Color(.12f, .16f, .17f));
            // monitors with readings
            foreach (int mx in new[] { 60, 150, 410, 500 })
            {
                Rect(mx, 100, mx + 80, 160, new Color(.1f, .2f, .22f));
                Rect(mx + 4, 104, mx + 76, 156, new Color(.05f, .12f, .12f));
                for (int x = mx + 6; x < mx + 74; x++)
                {
                    int y = 130 + Mathf.RoundToInt(10f * Mathf.Sin((x + mx) * .35f) * Mathf.Sin(x * .07f));
                    Rect(x, y, x + 1, y + 2, new Color(.45f, 1f, .55f));
                }
            }
            // two distant silhouettes (no faces)
            foreach (int sx in new[] { 270, 350 })
            {
                Rect(sx, 60, sx + 22, 120, new Color(.02f, .03f, .035f));
                for (int y = 0; y < 14; y++)
                    for (int x = 0; x < 14; x++)
                        if ((x - 7) * (x - 7) + (y - 7) * (y - 7) < 49) Rect(sx + 4 + x, 122 + y, sx + 5 + x, 123 + y, new Color(.02f, .03f, .035f));
            }
            // the capsule with a faint new sample
            int cx = w / 2, cy = 210;
            for (int y = 150; y < 300; y++)
                for (int x = cx - 40; x < cx + 40; x++)
                {
                    float dx = (x - cx) / 40f, dy = (y - cy) / 80f;
                    float g = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx * 2.2f + dy * dy * 1.4f));
                    var basec = px[y * w + x];
                    px[y * w + x] = Color.Lerp(Color.Lerp(basec, new Color(.3f, .5f, .52f), .35f), new Color(.55f, 1f, .5f), g * g * .9f);
                }
            Rect(cx - 42, 146, cx + 42, 152, new Color(.3f, .4f, .42f));
            Rect(cx - 42, 298, cx + 42, 304, new Color(.3f, .4f, .42f));
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
        }
    }
}
