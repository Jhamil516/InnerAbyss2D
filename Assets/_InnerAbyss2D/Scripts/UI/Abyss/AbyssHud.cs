using System.Collections.Generic;
using DG.Tweening;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Themed gameplay HUD (layout from the HUD reference sheet):
    /// top-left active portrait + health/energy orbs; top-right companion + Tab state;
    /// bottom-left equipped power (Q) and 1–3 selector; bottom-center boss bar (only in boss fights);
    /// bottom-right Mutagen (temporary on change). Fades during calm exploration. No minimap.
    /// </summary>
    public sealed class AbyssHud : MonoBehaviour
    {
        private GameplayDirector2D director;
        private CanvasGroup cinematicGroup, statusGroup, bossGroup, mutagenGroup, toastGroup, promptGroup, bannerGroup;

        // active
        private Image activePortrait, activeFrame;
        private TextMeshProUGUI activeName;
        private RectTransform healthRow, energyRow;
        private readonly List<Image> healthOrbs = new List<Image>();
        private readonly List<Image> energyOrbs = new List<Image>();
        private Image energyChargeOrb;
        // companion
        private Image companionPortrait, companionFrame, tabBadge;
        private TextMeshProUGUI companionName, companionState;
        private RectTransform companionPips;
        private readonly List<Image> companionOrbs = new List<Image>();
        // powers
        private Image powerFrame, powerIcon, powerCooldown;
        private TextMeshProUGUI powerName;
        private readonly Image[] slotIcons = new Image[3];
        private readonly Image[] slotFrames = new Image[3];
        private readonly Image[] slotLocks = new Image[3];
        // Sincronía (F): shown only once awakened
        private CanvasGroup syncGroup;
        private Image syncIcon, syncCooldown;
        // boss
        private Image bossFill;
        private TextMeshProUGUI bossName;
        // misc
        private TextMeshProUGUI mutagenCount, toastText, promptText, bannerText, objectiveText, markText;
        private Image linkRing;
        private float mutagenVisibleUntil, toastUntil, activityUntil;
        private int lastHealth = -1, lastEnergy = -1;
        private string lastArea;
        private CharacterMotor2D lastActive;

        public static AbyssHud Create(GameplayDirector2D director, Transform canvas)
        {
            var root = AbyssTheme.Stretch("HUD", canvas);
            var hud = root.gameObject.AddComponent<AbyssHud>();
            hud.director = director;
            hud.cinematicGroup = root.gameObject.AddComponent<CanvasGroup>();
            hud.cinematicGroup.alpha = PrologueCinematic2D.IsRunning ? 0f : 1f;
            hud.Build(root);
            hud.Bind();
            return hud;
        }

        private static CanvasGroup Group(string name, Transform parent)
        {
            var rt = AbyssTheme.Stretch(name, parent);
            return rt.gameObject.AddComponent<CanvasGroup>();
        }

        private void Build(Transform root)
        {
            var vignette = AbyssTheme.Image("Vignette", root, "vignette", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(1, 1, 1, .55f));
            vignette.rectTransform.anchorMin = Vector2.zero; vignette.rectTransform.anchorMax = Vector2.one; vignette.rectTransform.sizeDelta = Vector2.zero;
            vignette.preserveAspect = false;

            statusGroup = Group("Status", root);
            var s = statusGroup.transform;
            // ---- active (top-left)
            var tl = new Vector2(0f, 1f);
            activePortrait = AbyssTheme.Image("Active portrait", s, "portrait_cero", tl, new Vector2(100, -100), new Vector2(150, 150));
            activeFrame = AbyssTheme.Image("Active frame", s, "frame_portrait_cero", tl, new Vector2(100, -100), new Vector2(184, 184));
            activeName = AbyssTheme.TextAt("Active name", s, "CERO", 30, true, tl, new Vector2(0f, .5f), new Vector2(194, -40), new Vector2(300, 40));
            AbyssTheme.Image("Name vine", s, "divider", tl, new Vector2(370, -60), new Vector2(350, 22), new Color(1, 1, 1, .85f));
            healthRow = AbyssTheme.Rect("Health orbs", s, tl, new Vector2(0f, .5f), new Vector2(190, -86), new Vector2(660, 44));
            energyRow = AbyssTheme.Rect("Energy orbs", s, tl, new Vector2(0f, .5f), new Vector2(198, -124), new Vector2(560, 36));
            objectiveText = AbyssTheme.TextAt("Objective", s, string.Empty, 19, false, tl, new Vector2(0f, .5f), new Vector2(202, -158), new Vector2(560, 26), TextAlignmentOptions.Left, AbyssTheme.IvoryDim);
            // the map mark the guide follows (its cyan arrow), under the story objective
            markText = AbyssTheme.TextAt("Followed mark", s, string.Empty, 17, false, tl, new Vector2(0f, .5f), new Vector2(202, -182), new Vector2(560, 24), TextAlignmentOptions.Left, new Color(.6f, 1f, .94f, .95f));

            // ---- companion (top-right)
            var tr = new Vector2(1f, 1f);
            companionPortrait = AbyssTheme.Image("Companion portrait", s, "portrait_kael", tr, new Vector2(-86, -80), new Vector2(112, 112));
            companionFrame = AbyssTheme.Image("Companion frame", s, "frame_portrait_kael", tr, new Vector2(-86, -80), new Vector2(138, 138));
            companionName = AbyssTheme.TextAt("Companion name", s, "KAEL", 24, true, tr, new Vector2(1f, .5f), new Vector2(-162, -60), new Vector2(220, 32), TextAlignmentOptions.Right);
            companionState = AbyssTheme.TextAt("Companion state", s, "<i>INACTIVO</i>", 15, true, tr, new Vector2(1f, .5f), new Vector2(-162, -84), new Vector2(220, 22), TextAlignmentOptions.Right, AbyssTheme.IvoryDim);
            tabBadge = AbyssTheme.Image("Tab badge", s, "key_badge", tr, new Vector2(-306, -72), new Vector2(74, 42));
            AbyssTheme.TextAt("Tab label", tabBadge.transform, "Tab ↔", 19, false, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(84, 40), TextAlignmentOptions.Center);
            companionPips = AbyssTheme.Rect("Companion pips", s, tr, new Vector2(1f, .5f), new Vector2(-162, -104), new Vector2(260, 18));

            // ---- powers (bottom-left)
            var bl = new Vector2(0f, 0f);
            powerIcon = AbyssTheme.Image("Power icon", s, "icon_pulse", bl, new Vector2(100, 112), new Vector2(88, 88));
            powerCooldown = AbyssTheme.Image("Power cooldown", s, "orb_empty", bl, new Vector2(100, 112), new Vector2(142, 142), new Color(0, 0, 0, .62f));
            powerCooldown.type = Image.Type.Filled; powerCooldown.fillMethod = Image.FillMethod.Radial360; powerCooldown.fillOrigin = 2; powerCooldown.fillClockwise = false;
            powerFrame = AbyssTheme.Image("Power frame", s, "frame_power_cero", bl, new Vector2(100, 112), new Vector2(172, 172));
            var q = AbyssTheme.Image("Q badge", s, "key_badge", bl, new Vector2(100, 26), new Vector2(44, 40));
            AbyssTheme.TextAt("Q", q.transform, "Q", 21, true, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(44, 36), TextAlignmentOptions.Center);
            powerName = AbyssTheme.TextAt("Power name", s, "Pulso infeccioso", 18, true, bl, new Vector2(0f, .5f), new Vector2(196, 172), new Vector2(380, 26));
            for (int i = 0; i < 3; i++)
            {
                var pos = new Vector2(226 + i * 80, 104);
                slotFrames[i] = AbyssTheme.Image($"Slot {i + 1} frame", s, "orb_empty", bl, pos, new Vector2(70, 70));
                slotIcons[i] = AbyssTheme.Image($"Slot {i + 1} icon", s, "icon_pulse", bl, pos, new Vector2(48, 48));
                slotLocks[i] = AbyssTheme.Image($"Slot {i + 1} lock", s, "icon_locked", bl, pos, new Vector2(52, 52), new Color(1, 1, 1, .7f));
                var badge = AbyssTheme.Image($"Slot {i + 1} key", s, "key_badge", bl, pos + new Vector2(0, -48), new Vector2(32, 30));
                AbyssTheme.TextAt("Key", badge.transform, (i + 1).ToString(), 17, true, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(32, 26), TextAlignmentOptions.Center);
            }

            // ---- Sincronía (F), after the power slots
            syncGroup = Group("Synchrony", s);
            var syncPos = new Vector2(486, 104);
            AbyssTheme.Image("Synchrony frame", syncGroup.transform, "orb_empty", bl, syncPos, new Vector2(74, 74));
            syncIcon = AbyssTheme.Image("Synchrony icon", syncGroup.transform, "ring_power_fill", bl, syncPos, new Vector2(52, 52), AbyssTheme.Energy);
            syncCooldown = AbyssTheme.Image("Synchrony cooldown", syncGroup.transform, "orb_empty", bl, syncPos, new Vector2(70, 70), new Color(0, 0, 0, .62f));
            syncCooldown.type = Image.Type.Filled; syncCooldown.fillMethod = Image.FillMethod.Radial360; syncCooldown.fillOrigin = 2; syncCooldown.fillClockwise = false;
            var f = AbyssTheme.Image("F badge", syncGroup.transform, "key_badge", bl, syncPos + new Vector2(0, -48), new Vector2(32, 30));
            AbyssTheme.TextAt("F", f.transform, "F", 17, true, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(32, 26), TextAlignmentOptions.Center);
            syncGroup.alpha = 0f;

            // ---- boss (bottom-center)
            bossGroup = Group("Boss", root);
            var bc = new Vector2(.5f, 0f);
            bossName = AbyssTheme.TextAt("Boss name", bossGroup.transform, "CENTINELA CARMESÍ", 34, true, bc, new Vector2(.5f, .5f), new Vector2(0, 140), new Vector2(1200, 50), TextAlignmentOptions.Center);
            // one line, shrinking if needed: "CENTINELA CARMESÍ · GUARDIÁN DE LA BARRERA" wrapped onto the bar
            bossName.textWrappingMode = TextWrappingModes.NoWrap;
            bossName.enableAutoSizing = true;
            bossName.fontSizeMin = 20f;
            bossName.fontSizeMax = 34f;
            AbyssTheme.Image("Boss frame", bossGroup.transform, "boss_frame", bc, new Vector2(0, 95), new Vector2(800, 94));
            bossFill = AbyssTheme.Image("Boss fill", bossGroup.transform, "bar_boss_fill", bc, new Vector2(0, 95), new Vector2(630, 22));
            bossFill.preserveAspect = false; bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal;
            bossGroup.alpha = 0f;

            // ---- mutagen (bottom-right)
            mutagenGroup = Group("Mutagen", root);
            var br = new Vector2(1f, 0f);
            AbyssTheme.Image("Mutagen crystal", mutagenGroup.transform, "mutagen_crystal", br, new Vector2(-250, 76), new Vector2(84, 84));
            AbyssTheme.TextAt("Mutagen title", mutagenGroup.transform, "MUTÁGENO", 18, true, br, new Vector2(0f, .5f), new Vector2(-200, 96), new Vector2(200, 26));
            mutagenCount = AbyssTheme.TextAt("Mutagen count", mutagenGroup.transform, "0", 32, true, br, new Vector2(0f, .5f), new Vector2(-192, 62), new Vector2(180, 40), TextAlignmentOptions.Left, AbyssTheme.Mutagen);
            AbyssTheme.Image("Mutagen vine", mutagenGroup.transform, "divider", br, new Vector2(-124, 42), new Vector2(200, 14), new Color(1, 1, 1, .7f));
            mutagenGroup.alpha = 0f;

            // ---- toast, prompt, banner
            toastGroup = Group("Toast", root);
            var toastBg = AbyssTheme.Image("Toast bg", toastGroup.transform, "panel_soft", new Vector2(.5f, 0f), new Vector2(0, 250), new Vector2(980, 84));
            toastText = AbyssTheme.TextAt("Toast text", toastBg.transform, string.Empty, 26, false, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(920, 72), TextAlignmentOptions.Center);
            toastGroup.alpha = 0f;

            promptGroup = Group("Prompt", root);
            var e = AbyssTheme.Image("E badge", promptGroup.transform, "key_badge", new Vector2(.5f, 0f), new Vector2(-160, 330), new Vector2(54, 50));
            AbyssTheme.TextAt("E", e.transform, "E", 26, true, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(54, 44), TextAlignmentOptions.Center);
            promptText = AbyssTheme.TextAt("Prompt text", promptGroup.transform, string.Empty, 26, true, new Vector2(.5f, 0f), new Vector2(0f, .5f), new Vector2(-122, 330), new Vector2(600, 40));
            promptGroup.alpha = 0f;

            bannerGroup = Group("Area banner", root);
            AbyssTheme.Image("Banner vine", bannerGroup.transform, "divider", new Vector2(.5f, 1f), new Vector2(0, -150), new Vector2(620, 30));
            bannerText = AbyssTheme.TextAt("Banner text", bannerGroup.transform, string.Empty, 44, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -110), new Vector2(1100, 60), TextAlignmentOptions.Center);
            bannerGroup.alpha = 0f;

            linkRing = AbyssTheme.Image("Link channel", root, "ring_power_fill", new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(90, 90), AbyssTheme.CeroAccent);
            linkRing.type = Image.Type.Filled; linkRing.fillMethod = Image.FillMethod.Radial360; linkRing.gameObject.SetActive(false);
        }

        private void Bind()
        {
            director.MessageRequested += ShowToast;
            director.InteractionPromptChanged += OnPrompt;
            director.LinkChannelProgress += OnLinkChannel;
            director.PlayerRespawned += Ping;
            if (director.Switcher != null)
            {
                director.Switcher.SwitchRefused += OnSwitchRefused;
                director.Switcher.SwitchedByPlayer += OnSwitched;
            }
            if (Synchrony2D.Instance != null) Synchrony2D.Instance.Rejected += OnSyncRejected;
            GameSession.MutagenChanged += OnMutagenChanged;
            GameSession.ResourcesChanged += Ping;
            foreach (var motor in new[] { director.Cero, director.Kael })
            {
                if (motor == null) continue;
                if (motor.TryGetComponent(out CharacterPower2D power)) power.ActivationRejected += text => ShowToast(text, 1.8f);
                if (motor.TryGetComponent(out PowerLoadout2D loadout)) loadout.SelectionRejected += text => ShowToast(text, 2.2f);
                if (motor.TryGetComponent(out CombatHealth2D health)) health.Damaged += (_, _, _) => Ping();
            }
        }

        private void OnDestroy()
        {
            if (director != null)
            {
                director.MessageRequested -= ShowToast;
                director.InteractionPromptChanged -= OnPrompt;
                director.LinkChannelProgress -= OnLinkChannel;
                director.PlayerRespawned -= Ping;
                if (director.Switcher != null)
                {
                    director.Switcher.SwitchRefused -= OnSwitchRefused;
                    director.Switcher.SwitchedByPlayer -= OnSwitched;
                }
            }
            if (Synchrony2D.Instance != null) Synchrony2D.Instance.Rejected -= OnSyncRejected;
            GameSession.MutagenChanged -= OnMutagenChanged;
            GameSession.ResourcesChanged -= Ping;
        }

        private void Ping() => activityUntil = Time.unscaledTime + 6f;

        private void OnSyncRejected(string text) => ShowToast(text, 2f);

        /// <summary>The last explanation shown for a refused Tab (tests and diagnostics).</summary>
        public string LastSwitchRefusal { get; private set; }

        /// <summary>Tab / RB refused: say why, and shake the Tab badge, so the key never looks dead (QA 2026-12-09).</summary>
        private void OnSwitchRefused(CharacterSwitcher2D.Refusal reason)
        {
            var companion = director.Companion;
            string name = companion == director.Kael ? "Kael" : "Cero";
            string text = null;
            switch (reason)
            {
                case CharacterSwitcher2D.Refusal.CompanionDowned:
                    text = director.ActiveBoss != null
                        ? $"{name} está incapacitado: se levantará cuando termine el combate contra el jefe."
                        : $"{name} está incapacitado: se levantará cuando pase el peligro.";
                    break;
                case CharacterSwitcher2D.Refusal.Disabled:
                    if (director.IsDeathSequence) break;
                    if (director.CompanionAbsent) text = "Tras la decisión, cada uno sigue su propio camino: ya no se cambia de personaje.";
                    else if (director.IsLocked) text = null;   // a cutscene or a dialogue: the key is quiet on purpose
                    else text = "Ahora no se puede cambiar de personaje.";
                    break;
            }
            if (string.IsNullOrEmpty(text)) return;
            LastSwitchRefusal = text;
            ShowToast(text, 2.6f);
            if (tabBadge != null && tabBadge.gameObject.activeInHierarchy)
            {
                tabBadge.transform.DOKill(true);
                tabBadge.transform.DOShakePosition(.35f, new Vector3(9f, 0f, 0f), 18, 0f).SetUpdate(true).SetLink(gameObject);
            }
            Ping();
        }

        private void OnSwitched(CharacterMotor2D now)
        {
            bool kael = now == director.Kael;
            ShowToast(kael ? "Controlas a KAEL · Cero te sigue y lucha a tu lado." : "Controlas a CERO · Kael te sigue y lucha a tu lado.", 1.8f);
            Ping();
        }

        private void RefreshSynchrony()
        {
            var sync = Synchrony2D.Instance;
            bool shown = sync != null && sync.IsUnlocked;
            syncGroup.alpha = Mathf.MoveTowards(syncGroup.alpha, shown ? 1f : 0f, Time.unscaledDeltaTime * 2f);
            if (!shown) return;
            bool ready = sync.CooldownNormalized <= 0f && sync.PartnersInRange && !sync.IsPerforming;
            syncCooldown.fillAmount = sync.CooldownNormalized;
            // breathes softly when both are together and it is ready
            float glow = ready ? .8f + .2f * Mathf.Sin(Time.unscaledTime * 4f) : .35f;
            var c = AbyssTheme.Energy; c.a = glow;
            syncIcon.color = c;
        }

        // ------------------------------------------------------------------ update
        private void Update()
        {
            if (director == null) return;
            cinematicGroup.alpha = PrologueCinematic2D.IsRunning
                ? 0f
                : Mathf.MoveTowards(cinematicGroup.alpha, 1f, Time.unscaledDeltaTime);
            var active = director.Active;
            if (active != lastActive)
            {
                lastActive = active;
                RefreshIdentity();
                Ping();
            }
            RefreshOrbs();
            RefreshCompanion();
            RefreshPowers();
            RefreshSynchrony();
            RefreshBoss();
            RefreshArea();
            RefreshObjective();

            bool calm = Time.unscaledTime > activityUntil && director.ActiveBoss == null;
            statusGroup.alpha = Mathf.MoveTowards(statusGroup.alpha, calm ? AccessibilitySettings.HudOpacity : 1f, Time.unscaledDeltaTime * 1.5f);
            mutagenGroup.alpha = Mathf.MoveTowards(mutagenGroup.alpha, Time.unscaledTime < mutagenVisibleUntil ? 1f : 0f, Time.unscaledDeltaTime * 2f);
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, Time.unscaledTime < toastUntil ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (bannerGroup.alpha > 0f && Time.unscaledTime > bannerUntil)
                bannerGroup.alpha = Mathf.MoveTowards(bannerGroup.alpha, 0f, Time.unscaledDeltaTime * 1.2f);
        }

        private string shownObjective, pendingObjectiveToast;
        private float objectiveHighlightUntil;

        /// <summary>
        /// The objective line under the portrait; when the story moves on, the new step is announced ("NUEVO OBJETIVO")
        /// and the line glows gold for a while (the report: in a new zone the player did not know what to do).
        /// </summary>
        private void RefreshObjective()
        {
            if (objectiveText == null) return;
            string current = director.CurrentObjective ?? string.Empty;
            if (current != shownObjective)
            {
                bool first = shownObjective == null;
                shownObjective = current;
                objectiveText.text = current;
                if (!first && current.Length > 0)
                {
                    pendingObjectiveToast = "NUEVO OBJETIVO  ·  " + current;
                    objectiveHighlightUntil = Time.unscaledTime + 8f;
                    Ping();
                }
            }
            // announced once the scene and any other message are over (an unlocked ability's message comes first)
            if (pendingObjectiveToast != null && !director.IsLocked && Time.unscaledTime > toastUntil + .3f)
            {
                ShowToast(pendingObjectiveToast, 5f);
                objectiveHighlightUntil = Mathf.Max(objectiveHighlightUntil, Time.unscaledTime + 6f);
                pendingObjectiveToast = null;
            }
            if (markText != null)
            {
                var mark = director.Map != null ? director.Map.FollowedMarker : null;
                var at = director.Active != null ? (Vector2)director.Active.transform.position : Vector2.zero;
                markText.text = mark == null ? string.Empty : "Sigues tu marca del mapa (flecha cian)  ·  " + Heading(new Vector2(mark.x, mark.y) - at);
            }
            objectiveText.color = Time.unscaledTime < objectiveHighlightUntil
                ? Color.Lerp(AbyssTheme.IvoryDim, new Color(1f, .86f, .55f, 1f), .5f + .5f * Mathf.Sin(Time.unscaledTime * 3f))
                : AbyssTheme.IvoryDim;
        }

        /// <summary>Where a destination lies, in words: «al este», «arriba, al oeste»…</summary>
        public static string Heading(Vector2 d)
        {
            if (d.magnitude < 4f) return "aquí cerca";
            string h = d.x > 0f ? "al este" : "al oeste", v = d.y > 0f ? "arriba" : "abajo";
            if (Mathf.Abs(d.y) < 3f || Mathf.Abs(d.y) < Mathf.Abs(d.x) * .35f) return h;
            if (Mathf.Abs(d.x) < 3f || Mathf.Abs(d.x) < Mathf.Abs(d.y) * .35f) return v;
            return v + ", " + h;
        }

        /// <summary>A message is on screen now (tips wait for it to end).</summary>
        public bool ToastVisible => Time.unscaledTime < toastUntil;

        private bool ActiveIsKael => director.Active != null && director.Active == director.Kael;

        private void RefreshIdentity()
        {
            bool kael = ActiveIsKael;
            activePortrait.sprite = AbyssTheme.Sprite(kael ? "portrait_kael" : "portrait_cero");
            activeFrame.sprite = AbyssTheme.Sprite(kael ? "frame_portrait_kael" : "frame_portrait_cero");
            activeName.text = kael ? "KAEL" : "CERO";
            activeName.color = AbyssTheme.Ivory;
            companionPortrait.sprite = AbyssTheme.Sprite(kael ? "portrait_cero" : "portrait_kael");
            companionFrame.sprite = AbyssTheme.Sprite(kael ? "frame_portrait_cero" : "frame_portrait_kael");
            companionName.text = kael ? "CERO" : "KAEL";
            powerFrame.sprite = AbyssTheme.Sprite(kael ? "frame_power_kael" : "frame_power_cero");
            activePortrait.transform.DOKill();
            activePortrait.transform.localScale = Vector3.one * .85f;
            activePortrait.transform.DOScale(1f, .25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        private static void EnsureOrbs(List<Image> list, RectTransform row, int count, float size, float spacing, string sprite)
        {
            while (list.Count < count)
            {
                int i = list.Count;
                var img = AbyssTheme.Image($"Orb {i + 1}", row, sprite, new Vector2(0f, .5f), new Vector2(size / 2f + i * spacing, 0f), new Vector2(size, size));
                list.Add(img);
            }
            for (int i = 0; i < list.Count; i++) list[i].gameObject.SetActive(i < count);
        }

        private void RefreshOrbs()
        {
            var health = director.HealthOf(director.Active);
            int max = GameSession.MaxHealth;
            EnsureOrbs(healthOrbs, healthRow, max, 40f, 41f, "orb_empty");
            int current = health != null ? health.CurrentHealth : 0;
            for (int i = 0; i < max; i++)
            {
                var sprite = AbyssTheme.Sprite(i < current ? "orb_health" : "orb_empty");
                if (healthOrbs[i].sprite != sprite) healthOrbs[i].sprite = sprite;
            }
            if (current != lastHealth)
            {
                if (lastHealth >= 0 && current < lastHealth && current < healthOrbs.Count)
                    healthOrbs[Mathf.Clamp(current, 0, healthOrbs.Count - 1)].transform.DOPunchScale(Vector3.one * .35f, .3f).SetUpdate(true).SetLink(gameObject);
                lastHealth = current;
            }

            int maxEnergy = GameSession.MaxEnergy;
            int energy = GameSession.Energy;
            EnsureOrbs(energyOrbs, energyRow, maxEnergy, 32f, 35f, "orb_empty");
            for (int i = 0; i < maxEnergy; i++)
            {
                bool full = i < energy;
                var sprite = AbyssTheme.Sprite(full ? "orb_energy" : "orb_empty");
                if (energyOrbs[i].sprite != sprite) energyOrbs[i].sprite = sprite;
                energyOrbs[i].color = Color.white;
            }
            if (energy < maxEnergy && GameSession.EnergyCharge > 0f && energy < energyOrbs.Count)
            {
                // partial charge: tint the next empty socket
                energyOrbs[energy].sprite = AbyssTheme.Sprite("orb_energy");
                energyOrbs[energy].color = new Color(1f, 1f, 1f, .2f + .6f * GameSession.EnergyCharge);
            }
            if (energy != lastEnergy)
            {
                if (lastEnergy >= 0 && energy > lastEnergy && energy - 1 < energyOrbs.Count)
                    energyOrbs[energy - 1].transform.DOPunchScale(Vector3.one * .3f, .3f).SetUpdate(true).SetLink(gameObject);
                lastEnergy = energy;
            }
        }

        /// <summary>Whether the companion's portrait (and the Tab badge) is on screen (hidden after the decision D2).</summary>
        public bool CompanionShown => companionPortrait != null && companionPortrait.gameObject.activeSelf;

        private void RefreshCompanion()
        {
            // Acto IV, after the decision: only the chosen protagonist — no companion portrait, no Tab
            bool absent = director.CompanionAbsent;
            foreach (var part in new Component[] { companionPortrait, companionFrame, companionName, companionState, companionPips, tabBadge })
                if (part != null && part.gameObject.activeSelf == absent) part.gameObject.SetActive(!absent);
            if (absent) return;
            var companion = director.Companion;
            var health = director.HealthOf(companion);
            bool downed = health != null && health.IsDead;
            bool canSwitch = director.Switcher != null && director.Switcher.SwitchingAllowed && !downed;
            companionState.text = downed ? "<i>INCAPACITADO</i>" : "<i>COMPAÑERO</i>";
            companionState.color = downed ? AbyssTheme.Health : AbyssTheme.IvoryDim;
            var tint = downed ? new Color(.45f, .4f, .4f, 1f) : Color.white;
            companionPortrait.color = tint;
            tabBadge.color = canSwitch ? Color.white : new Color(1, 1, 1, .3f);
            int max = health != null ? health.MaximumHealth : 0;
            EnsureOrbs(companionOrbs, companionPips, max, 17f, 17f, "orb_empty");
            int current = health != null ? health.CurrentHealth : 0;
            for (int i = 0; i < companionOrbs.Count; i++)
            {
                // right-aligned pips
                var rt = companionOrbs[i].rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, .5f);
                rt.anchoredPosition = new Vector2(-9f - (max - 1 - i) * 17f, 0f);
                var sprite = AbyssTheme.Sprite(i < current ? "orb_health" : "orb_empty");
                if (companionOrbs[i].sprite != sprite) companionOrbs[i].sprite = sprite;
            }
        }

        private void RefreshPowers()
        {
            var active = director.Active;
            if (active == null) return;
            bool kael = ActiveIsKael;
            var ids = kael ? PowerIds.Kael : PowerIds.Cero;
            int selected = active.TryGetComponent(out PowerLoadout2D loadout) ? loadout.SelectedIndex : 0;
            for (int i = 0; i < 3; i++)
            {
                bool unlocked = GameSession.IsPowerUnlocked(ids[i]);
                slotIcons[i].sprite = AbyssTheme.Sprite(IconFor(ids[i]));
                slotIcons[i].color = unlocked ? Color.white : new Color(1, 1, 1, .22f);
                slotLocks[i].gameObject.SetActive(!unlocked);
                bool isSelected = i == selected;
                slotFrames[i].sprite = AbyssTheme.Sprite(isSelected ? (kael ? "orb_health" : "orb_energy") : "orb_empty");
                slotFrames[i].color = isSelected ? new Color(1, 1, 1, .55f) : Color.white;
                slotFrames[i].transform.localScale = Vector3.one * (isSelected ? 1.08f : 1f);
            }
            string selectedId = ids[Mathf.Clamp(selected, 0, 2)];
            powerIcon.sprite = AbyssTheme.Sprite(IconFor(selectedId));
            powerName.text = PowerIds.DisplayName(selectedId).ToUpperInvariant();
            bool affordable = GameSession.Energy >= BalanceConfig.PowerEnergyCost;
            powerIcon.color = GameSession.IsPowerUnlocked(selectedId) && affordable ? Color.white : new Color(1, 1, 1, .35f);
            float cooldown = active.TryGetComponent(out CharacterPower2D power) ? power.CooldownNormalized : 0f;
            powerCooldown.fillAmount = cooldown;
        }

        public static string IconFor(string powerId) => powerId switch
        {
            PowerIds.CeroPulse => "icon_pulse",
            PowerIds.CeroInfiltration => "icon_infiltration",
            PowerIds.CeroRupture => "icon_rupture",
            PowerIds.KaelBarrier => "icon_barrier",
            PowerIds.KaelPurifyingCut => "icon_cut",
            PowerIds.KaelContainmentImpact => "icon_impact",
            _ => "icon_locked"
        };

        private void RefreshBoss()
        {
            var boss = director.ActiveBoss;
            bool show = boss != null && boss.Health != null && !boss.Health.IsDead;
            bossGroup.alpha = Mathf.MoveTowards(bossGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            if (!show) return;
            bossName.text = boss.DisplayName.ToUpperInvariant() + "  ·  " + (boss.PhaseTwo ? boss.PhaseTwoSubtitle : boss.Subtitle);
            float target = (float)boss.Health.CurrentHealth / Mathf.Max(1, boss.Health.MaximumHealth);
            bossFill.fillAmount = Mathf.MoveTowards(bossFill.fillAmount, target, Time.unscaledDeltaTime * 1.5f);
        }

        private float bannerUntil;

        private void RefreshArea()
        {
            if (director.Layout == null || director.Active == null) return;
            string area = director.Layout.AreaNameAt(director.Active.transform.position.x);
            if (area == lastArea) return;
            lastArea = area;
            if (string.IsNullOrEmpty(area)) return;
            bannerText.text = area.ToUpperInvariant();
            bannerGroup.DOKill();
            bannerGroup.alpha = 0f;
            bannerGroup.DOFade(1f, .6f).SetUpdate(true).SetLink(gameObject);
            bannerUntil = Time.unscaledTime + 3.2f;
        }

        private void OnMutagenChanged(int delta)
        {
            mutagenCount.text = GameSession.Mutagen.ToString();
            mutagenVisibleUntil = Time.unscaledTime + 3.5f;
            mutagenCount.transform.DOKill();
            mutagenCount.transform.localScale = Vector3.one;
            mutagenCount.transform.DOPunchScale(Vector3.one * .25f, .35f).SetUpdate(true).SetLink(gameObject);
        }

        public void ShowMutagenBriefly()
        {
            mutagenCount.text = GameSession.Mutagen.ToString();
            mutagenVisibleUntil = Time.unscaledTime + 3.5f;
        }

        private void ShowToast(string text, float seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            toastText.text = text;
            toastUntil = Time.unscaledTime + Mathf.Max(1f, seconds);
        }

        private void OnPrompt(string prompt)
        {
            promptGroup.DOKill();
            if (string.IsNullOrEmpty(prompt))
            {
                promptGroup.DOFade(0f, .15f).SetUpdate(true).SetLink(gameObject);
                return;
            }
            promptText.text = prompt;
            promptGroup.DOFade(1f, .15f).SetUpdate(true).SetLink(gameObject);
        }

        private void OnLinkChannel(float progress)
        {
            bool show = progress >= 0f;
            linkRing.gameObject.SetActive(show);
            if (show) linkRing.fillAmount = progress;
        }
    }
}
