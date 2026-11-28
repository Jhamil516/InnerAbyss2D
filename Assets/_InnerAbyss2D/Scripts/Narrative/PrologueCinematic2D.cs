using System.Collections;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// «El latido» and «El despertar», in engine: darkness and a heartbeat, a slow camera journey
    /// through the organism, a push-in onto the hidden capsule that pulses with the heart, the
    /// capsule opening, and Cero waking — struggling up, stumbling, looking at his hands and
    /// around — before the player gets control and Cero's first thoughts play. Runs once per save
    /// (flag = the dialogue id); later loads only show the opened capsule. Hold Jump to skip.
    /// </summary>
    public sealed class PrologueCinematic2D : MonoBehaviour
    {
        public static PrologueCinematic2D Current { get; private set; }
        public static bool IsRunning => Current != null && Current.running;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private GameplayDirector2D director;
        private DialogueLine2D[] lines;
        private string flag;
        private Transform podRoot, petalLeft, petalRight;
        private SpriteRenderer podGlow;
        private UnityEngine.Rendering.Universal.Light2D podLight;
        private CanvasGroup veil;
        private bool running, skipRequested;
        private float skipHeld;
        private InputAction jumpAction;
        private Coroutine heartbeat;
        private readonly System.Collections.Generic.Dictionary<Renderer, bool> hiddenCeroRenderers =
            new System.Collections.Generic.Dictionary<Renderer, bool>();

        public static PrologueCinematic2D Create(GameplayDirector2D director, Vector2 capsuleFeet, DialogueLine2D[] lines, string flag)
        {
            var go = new GameObject("Prologue — El latido / El despertar");
            go.transform.position = capsuleFeet;
            var p = go.AddComponent<PrologueCinematic2D>();
            p.director = director;
            p.lines = lines;
            p.flag = flag;
            p.BuildCapsule(capsuleFeet);
            if (GameSession.HasFlag(flag))
            {
                p.SetOpen(1f);
                return p;
            }
            Current = p;
            p.StartCoroutine(p.Run());
            return p;
        }

        /// <summary>Test hook / accessibility: jump straight to the end state.</summary>
        public static void Skip()
        {
            if (Current != null && Current.running) Current.skipRequested = true;
        }

        // ------------------------------------------------------------------ capsule
        private void BuildCapsule(Vector2 feet)
        {
            podRoot = new GameObject("Capsule").transform;
            podRoot.SetParent(transform, false);
            podRoot.position = feet + Vector2.down * .1f;
            var back = Part("Capsule shell", "pod_back", new Vector2(.5f, .07f), 4);
            back.transform.SetParent(podRoot, false);
            petalLeft = Part("Capsule petal L", "pod_left", new Vector2(.5f, .07f), 30).transform;
            petalRight = Part("Capsule petal R", "pod_right", new Vector2(.5f, .07f), 30).transform;
            petalLeft.SetParent(podRoot, false);
            petalRight.SetParent(podRoot, false);
            podLight = WorldPickup2D.AddGlow(back.gameObject, new Color(.45f, 1f, .78f), 3.2f, .8f);
            podGlow = back;
        }

        private SpriteRenderer Part(string name, string sprite, Vector2 pivot, int order)
        {
            var go = new GameObject(name);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = AmbientLife2D.LayerSprite(sprite, pivot);
            r.sortingOrder = order;
            if (r.sprite != null) go.transform.localScale = Vector3.one * (2.5f / r.sprite.bounds.size.y);
            return r;
        }

        private void SetOpen(float u)
        {
            float a = Mathf.SmoothStep(0f, 1f, u);
            if (petalLeft != null) petalLeft.localRotation = Quaternion.Euler(0f, 0f, 38f * a);
            if (petalRight != null) petalRight.localRotation = Quaternion.Euler(0f, 0f, -38f * a);
            if (petalLeft != null) petalLeft.localPosition = new Vector3(-.35f * a, -.05f * a, 0f);
            if (petalRight != null) petalRight.localPosition = new Vector3(.35f * a, -.05f * a, 0f);
            if (podLight != null) podLight.intensity = Mathf.Lerp(.8f, .45f, a);
        }

        // ------------------------------------------------------------------ sequence
        private IEnumerator Run()
        {
            running = true;
            BuildVeil();
            yield return null;   // let the director finish Start (camera, UI)
            var cero = director.Cero;
            var anim = cero != null ? cero.GetComponent<CutoutAnimator2D>() : null;
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            jumpAction = cero != null && cero.GameplayActions != null ? cero.GameplayActions.FindAction("Gameplay/Jump", false) : null;
            director.Lock("prologue", true);
            HideCeroUntilOpening(cero);
            anim?.Hold("capsule_sleep", 0f);
            if (cero != null) { cero.TryWarpTo((Vector2)transform.position + new Vector2(.1f, .05f)); cero.FaceDirection(1); }
            Vector2 pod = transform.position;
            heartbeat = StartCoroutine(Heartbeat());

            // 1. darkness, the heartbeat — then the organism appears far above the capsule
            // open on the organism itself (the distant heart and its vessels), not on the level layout
            SetClutterVisible(false);
            cam?.SnapTo(new Vector2(-38f, 18.2f));
            if (cam != null) cam.OverridePosition = new Vector2(-38f, 18.2f);
            BossCamera2D.SetZoomInstant(4.6f);
            yield return WaitOrSkip(2.2f);
            StartCoroutine(Fade(1f, 0f, 3.5f));
            BossAudio2D.Play(BossCue2D.Swell);
            yield return WaitOrSkip(1.5f);
            // 2. slow journey through the cavities, losing height
            if (cam != null) { cam.OverrideSmoothTime = 3.2f; cam.OverridePosition = pod + new Vector2(5f, 4.5f); }
            BossCamera2D.Frame(4.4f, .25f);
            yield return WaitOrSkip(4.5f);
            // 3. push in: the hidden capsule, pulsing with the heart
            if (cam != null) { cam.OverrideSmoothTime = 2.2f; cam.OverridePosition = pod + new Vector2(0f, .9f); }
            BossCamera2D.Frame(3.2f, .9f);
            yield return WaitOrSkip(4.8f);
            // 4. the capsule opens: the seal hisses open, fluid spills from the pod
            BossAudio2D.Play(BossCue2D.Chime);
            Sfx2D.Play("door.open", .9f, .85f);
            Fx2D.Play("fx_splash", pod + Vector2.up * .6f, 2.2f, new Color(1f, .7f, .78f, .85f), order: 62);
            Fx2D.Play("fx_bubbles", pod + Vector2.up * 1.4f, 1.6f, new Color(1f, .85f, .9f, .6f), life: 1.6f, grow: 1.4f, order: 62, drift: new Vector2(0f, .5f));
            WorldArt2D.Flash("ring_green", pod + Vector2.up * 1.1f, new Color(.6f, 1f, .8f, .9f), 3.4f, .8f);
            BossVfx2D.Sparks(pod + Vector2.up * 1.2f, new Color(.6f, 1f, .85f, .9f), 18);
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                SetOpen(t / 1.4f);
                if (t >= .7f) RestoreCeroRenderers();
                yield return null;
            }
            RestoreCeroRenderers();
            SetOpen(1f);
            if (podRoot != null) podRoot.localScale = Vector3.one;
            yield return WaitOrSkip(.8f);
            // 5. Cero wakes: struggles up, stumbles, looks at his hands, looks around
            if (heartbeat != null) { StopCoroutine(heartbeat); heartbeat = null; }
            anim?.Hold("wake_struggle", .3f);
            yield return WaitOrSkip(2.1f);
            anim?.Hold("stumble", .1f);
            yield return WaitOrSkip(1.5f);
            if (cam != null) { cam.OverrideSmoothTime = 1.4f; cam.OverridePosition = pod + new Vector2(.6f, 1.1f); }
            BossCamera2D.Frame(2.8f, .5f);
            anim?.Hold("look_hands", .15f);
            yield return WaitOrSkip(2.3f);
            anim?.Hold("look_around", .2f);
            yield return WaitOrSkip(1.2f);
            cero?.FaceDirection(-1);
            yield return WaitOrSkip(1.2f);
            cero?.FaceDirection(1);
            Finish();
        }

        private void Finish()
        {
            if (!running) return;
            running = false;
            if (heartbeat != null) { StopCoroutine(heartbeat); heartbeat = null; }
            RestoreCeroRenderers();
            SetOpen(1f);
            if (podRoot != null) podRoot.localScale = Vector3.one;
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam != null) cam.OverridePosition = null;
            BossCamera2D.Release();
            BossCamera2D.ZoomSpeed = 1.2f;
            director.Cero?.GetComponent<CutoutAnimator2D>()?.Release(.3f);
            if (veil != null) Destroy(veil.gameObject);
            SetClutterVisible(true);
            GameSession.SetFlag(flag);
            director.Unlock("prologue");
            if (Current == this) Current = null;
            // Cero's first thoughts, now in control (original lines)
            if (lines != null && lines.Length > 0)
                director.PlayDialogue(lines, () => director.ShowMessage("A / D: caminar · Espacio: saltar · Shift: impulso", 5f));
        }

        private void HideCeroUntilOpening(CharacterMotor2D cero)
        {
            if (cero == null) return;
            foreach (var renderer in cero.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || hiddenCeroRenderers.ContainsKey(renderer)) continue;
                hiddenCeroRenderers.Add(renderer, renderer.forceRenderingOff);
                renderer.forceRenderingOff = true;
            }
        }

        private void RestoreCeroRenderers()
        {
            foreach (var entry in hiddenCeroRenderers)
                if (entry.Key != null) entry.Key.forceRenderingOff = entry.Value;
            hiddenCeroRenderers.Clear();
        }

        private void OnDestroy() => RestoreCeroRenderers();

        private static readonly System.Collections.Generic.List<Renderer> hiddenClutter = new System.Collections.Generic.List<Renderer>();

        /// <summary>
        /// Hides gameplay markers (enemy health bars, active-character marker) during the cinematic
        /// and restores exactly the renderers it hid (legacy sprites stay hidden).
        /// </summary>
        private static void SetClutterVisible(bool visible)
        {
            if (visible)
            {
                foreach (var r in hiddenClutter) if (r != null) r.enabled = true;
                hiddenClutter.Clear();
                return;
            }
            void Hide(Renderer r) { if (r != null && r.enabled) { r.enabled = false; hiddenClutter.Add(r); } }
            foreach (var bar in FindObjectsByType<WorldHealthBar2D>())
                foreach (var r in bar.GetComponentsInChildren<Renderer>()) Hide(r);
            foreach (var ind in FindObjectsByType<CharacterActiveIndicator>())
            {
                var marker = ind.transform.Find(Characters.CharacterActiveIndicator.MarkerName);
                if (marker != null) Hide(marker.GetComponentInChildren<Renderer>());
            }
        }

        private IEnumerator Heartbeat()
        {
            while (true)
            {
                BossAudio2D.Play(BossCue2D.Heartbeat);
                if (podRoot != null) StartCoroutine(Throb());
                yield return new WaitForSeconds(1.15f);
            }
        }

        private IEnumerator Throb()
        {
            for (float t = 0f; t < .35f; t += Time.deltaTime)
            {
                float k = 1f + .035f * Mathf.Sin(t / .35f * Mathf.PI);
                if (podRoot != null) podRoot.localScale = Vector3.one * k;
                if (podLight != null && running) podLight.intensity = .8f + .6f * Mathf.Sin(t / .35f * Mathf.PI);
                yield return null;
            }
            if (podRoot != null) podRoot.localScale = Vector3.one;
        }

        private IEnumerator WaitOrSkip(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (jumpAction != null && jumpAction.IsPressed()) skipHeld += Time.deltaTime; else skipHeld = 0f;
                if (skipHeld > 1f) skipRequested = true;
                while (skipRequested) yield return null;   // Update stops the sequence and finishes it
                yield return null;
            }
        }

        private void Update()
        {
            if (running && skipRequested) { StopAllCoroutines(); Finish(); }
        }

        private void BuildVeil()
        {
            var canvas = new GameObject("Prologue veil").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            veil = canvas.gameObject.AddComponent<CanvasGroup>();
            var img = new GameObject("Black").AddComponent<Image>();
            img.transform.SetParent(canvas.transform, false);
            img.color = Color.black;
            var rt = img.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var hint = new GameObject("Skip hint").AddComponent<Text>();
            hint.transform.SetParent(canvas.transform, false);
            hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hint.text = "Mantén Saltar para omitir";
            hint.alignment = TextAnchor.LowerRight;
            hint.color = new Color(1f, .9f, .9f, .35f);
            hint.fontSize = 18;
            var hr = hint.rectTransform; hr.anchorMin = new Vector2(1f, 0f); hr.anchorMax = new Vector2(1f, 0f); hr.pivot = new Vector2(1f, 0f); hr.anchoredPosition = new Vector2(-24f, 18f); hr.sizeDelta = new Vector2(420f, 40f);
            veil.alpha = 1f;
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds && veil != null; t += Time.deltaTime)
            {
                // the skip hint stays readable while the image fades
                veil.transform.GetChild(0).GetComponent<Image>().color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            if (veil != null) veil.transform.GetChild(0).GetComponent<Image>().color = new Color(0f, 0f, 0f, to);
        }
    }

    /// <summary>
    /// «El mundo desconocido»: the first time the protagonist reaches a vantage point, the camera
    /// pulls back toward a colossal structure of the organism; Cero stops and looks. Once per save.
    /// </summary>
    public sealed class RevealMoment2D : MonoBehaviour
    {
        private string flag;
        private Vector2 focus;
        private float zoom;
        private bool playing;
        private DialogueLine2D[] lines;
        /// <summary>Plays only once this flag exists (the closing of an act after its last conversation).</summary>
        public string RequiresFlag { get; set; }
        public string CompleteMessage { get; set; }
        public bool Autosave { get; set; }
        /// <summary>The sound of the moment (default: the swell of the organism).</summary>
        public BossCue2D Cue { get; set; } = BossCue2D.Swell;

        public static RevealMoment2D Create(Rect area, string flag, Vector2 focus, float zoom, DialogueLine2D[] lines = null)
        {
            var go = new GameObject($"Reveal [{flag}]");
            go.transform.position = area.center;
            var r = go.AddComponent<RevealMoment2D>();
            r.flag = flag; r.focus = focus; r.zoom = zoom <= 0f ? 7.5f : zoom; r.lines = lines;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = area.size;
            return r;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryPlay(other);

        private void OnTriggerStay2D(Collider2D other) { if (!string.IsNullOrEmpty(RequiresFlag)) TryPlay(other); }

        private void TryPlay(Collider2D other)
        {
            var d = GameplayDirector2D.Instance;
            if (playing || d == null || !d.IsActiveProtagonist(other) || GameSession.HasFlag(flag) || d.IsLocked || d.IsDeathSequence) return;
            if (!string.IsNullOrEmpty(RequiresFlag) && !GameSession.HasFlag(RequiresFlag)) return;
            playing = true;
            StartCoroutine(Play(d));
        }

        private IEnumerator Play(GameplayDirector2D d)
        {
            GameSession.SetFlag(flag);
            var active = d.Active;
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            d.Lock("reveal");
            active.SetAutomatedInput(0f);
            active.FaceDirection(focus.x >= active.transform.position.x ? 1 : -1);
            active.GetComponent<CutoutAnimator2D>()?.Hold("look_around", .25f);
            BossAudio2D.Play(Cue);
            if (cam != null) { cam.OverrideSmoothTime = 1.8f; cam.OverridePosition = Vector3.Lerp(active.transform.position, focus, .6f); }
            BossCamera2D.Frame(zoom, 1.4f);
            yield return new WaitForSeconds(3.6f);
            if (cam != null) cam.OverridePosition = null;
            BossCamera2D.Release();
            active.GetComponent<CutoutAnimator2D>()?.Release(.3f);
            yield return new WaitForSeconds(.4f);
            d.Unlock("reveal");
            string message = CompleteMessage; bool save = Autosave; string id = flag;
            void Done()
            {
                if (!string.IsNullOrEmpty(message)) GameplayDirector2D.Instance?.ShowMessage(message, 6f);
                if (save) GameSession.Save(id);
            }
            if (lines != null && lines.Length > 0) d.PlayDialogue(lines, Done);   // GDD P2: Cero's wonder at the panorama
            else Done();
            Destroy(gameObject);
        }
    }
}
