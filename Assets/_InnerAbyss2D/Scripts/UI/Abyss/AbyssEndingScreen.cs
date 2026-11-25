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
            var shade = AbyssTheme.Image("Caption shade", transform, null, new Vector2(.5f, 0f), new Vector2(0, 110), new Vector2(1920, 220), new Color(0f, 0f, 0f, .45f));
            shade.raycastTarget = false;
            caption = AbyssTheme.TextAt("Caption", transform, string.Empty, 32, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(1500, 140), TextAlignmentOptions.Center, AbyssTheme.Ivory);
            caption.textWrappingMode = TextWrappingModes.Normal;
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

        public void ClearPlates() { plateTargetA = plateTargetB = 0f; SetCaption(null); }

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
            title.alpha = Mathf.MoveTowards(title.alpha, titleTarget, dt * .5f);
            subtitle.alpha = Mathf.MoveTowards(subtitle.alpha, titleTarget, dt * .4f);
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
