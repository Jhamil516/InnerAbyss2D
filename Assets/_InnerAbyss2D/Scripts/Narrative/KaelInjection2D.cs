using System.Collections;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Acto IV · the experimental containment injection on Kael (guion IV-09/IV-10, §2.4, §10.1). Kael keeps his ivory and
    /// crimson design: the injection is an overlay — an irregular cyan aura of containment and magenta cracks on the torso
    /// and the front arm, riding the rig bones — plus a brief tremor now and then. Irreversible in both routes: it exists
    /// whenever the save has <see cref="Flag"/>. Never a new character nor a new skill tree.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class KaelInjection2D : MonoBehaviour
    {
        public const string Flag = "KaelInjected";
        public const string DiscoveredFlag = "KaelInjectionDiscovered";
        private static readonly Color Cyan = new Color(.39f, .87f, .84f);          // #64DDD7
        private static readonly Color Magenta = new Color(.78f, .30f, .58f);       // #C64C93

        private Light2D aura;
        private readonly List<GreenFracture2D> cracks = new List<GreenFracture2D>();
        private Transform rigRoot;
        private Vector3 rigRootBase;
        private float nextTremor, tremorLeft, grow = 1f;

        private void UpdateSeizure()
        {
            if (swordBone == null)
            {
                var rig = GetComponentInChildren<CutoutRig2D>();
                if (rig != null && rig.IsBuilt)
                {
                    swordBone = rig.Bone("sword");
                    var head = rig.Bone("head");
                    if (head != null)
                    {
                        var eyeGo = new GameObject("Injection eyes");
                        eyeGo.transform.SetParent(head, false);
                        eyeGo.transform.localPosition = new Vector3(.12f, .06f, 0f);
                        eyes = WorldPickup2D.AddGlow(eyeGo, Cyan, .55f, 0f);
                    }
                }
            }
            bool on = seizeLeft > 0f && !calm;
            if (eyes != null) eyes.intensity = Mathf.MoveTowards(eyes.intensity, on ? 1.4f : 0f, Time.deltaTime * 3f);
            if (!on) return;
            seizeLeft -= Time.deltaTime;
            flowTimer -= Time.deltaTime;
            if (flowTimer <= 0f) { flowTimer = .45f; FlowStep(); }
            if (aura != null) aura.intensity = Mathf.Max(aura.intensity, 1.1f + .4f * Mathf.Sin(Time.time * 9f));
            if (seizeLeft <= 0f) Regain();
        }

        private void LateUpdate()
        {
            // after the animator (order 50): the blade trembles in his grip while the mandate holds him
            if (swordBone != null && seizeLeft > 0f && !calm)
                swordBone.localRotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 47f) * 3.5f + Random.Range(-1.5f, 1.5f));
        }

        public static KaelInjection2D Ensure(CharacterMotor2D kael)
        {
            if (kael == null) return null;
            var existing = kael.GetComponent<KaelInjection2D>();
            return existing != null ? existing : kael.gameObject.AddComponent<KaelInjection2D>();
        }

        private void Start()
        {
            var auraGo = new GameObject("Injection aura (containment)");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = new Vector3(0f, .8f, 0f);
            aura = WorldPickup2D.AddGlow(auraGo, Cyan, 2.4f, .55f);
            TryBuildCracks();
            nextTremor = Time.time + Random.Range(2.5f, 5f);
        }

        private bool cracksBuilt;
        public int CrackCount => cracks.Count;
        public bool HasAura => aura != null;

        /// <summary>The rig may be built after this component (a save loaded with the flag already set): retried until it is.</summary>
        private void TryBuildCracks()
        {
            if (cracksBuilt) return;
            var rig = GetComponentInChildren<CutoutRig2D>();
            if (rig == null || !rig.IsBuilt) return;
            cracksBuilt = true;
            rigRoot = rig.RigRoot;
            rigRootBase = rigRoot.localPosition;
            AddCracks(rig, "torso", 32, new[] { (60f, .5f), (115f, .42f), (20f, .34f) });
            AddCracks(rig, "arm_f", 50, new[] { (-80f, .38f) });
            AddCracks(rig, "fore_f", 50, new[] { (-95f, .34f) });
        }

        private void AddCracks(CutoutRig2D rig, string bone, int order, (float angle, float length)[] lines)
        {
            var b = rig.Bone(bone);
            if (b == null) return;
            var holder = new GameObject("Injection cracks");
            holder.transform.SetParent(b, false);
            int i = 0;
            foreach (var (angle, length) in lines)
            {
                var f = GreenFracture2D.Create(holder.transform, (Vector2)b.position + new Vector2(.04f * i, -.05f * i), angle, length, i * .1f,
                                               new Color(1f, .62f, .86f, 1f), new Color(Magenta.r, Magenta.g, Magenta.b, .38f), order + 1, .55f);
                f.Grow(grow);
                cracks.Add(f);
                i++;
            }
        }

        private bool calm;
        private float seizeLeft, flowTimer;
        private Light2D eyes;
        private Transform swordBone;

        /// <summary>True while the mandate holds his body (a seizure is playing).</summary>
        public bool Seized => seizeLeft > 0f;
        public int Seizures { get; private set; }
        public int FlowPulses { get; private set; }

        /// <summary>FK-03: the mandate is interrupted for a few seconds — the aura settles, the tremor stops.</summary>
        public void Calm()
        {
            calm = true;
            seizeLeft = 0f;
            tremorLeft = 0f;
            if (rigRoot != null) rigRoot.localPosition = rigRootBase;
        }

        /// <summary>The mandate returns after a calm.</summary>
        public void Resume() => calm = false;

        /// <summary>
        /// A loss of control (never during free play: scenes call it): cyan energy runs up his body to the sword, the sword
        /// trembles, the eyes turn cyan, the rig holds <paramref name="pose"/> (resist_arm, rigid, clutch_chest...).
        /// </summary>
        public void Seize(float seconds, string pose = "resist_arm")
        {
            calm = false;
            Seizures++;
            seizeLeft = Mathf.Max(seizeLeft, seconds);
            flowTimer = 0f;
            var anim = GetComponent<CutoutAnimator2D>();
            if (anim != null && !string.IsNullOrEmpty(pose)) anim.Hold(pose, .15f);
            BossAudio2D.Play(BossCue2D.GuardRing);
            BossVfx2D.Ring((Vector2)transform.position + Vector2.up * 1.1f, Cyan, 2.4f, .45f, true);
            // the mandate takes him: a brief distortion around the chest, the injection's pulse
            Sfx2D.PlayAt("energy.surge", (Vector2)transform.position + Vector2.up * 1.05f, .8f, .8f);
            Fx2D.Play("fx_glow", (Vector2)transform.position + Vector2.up * 1.05f, 1.2f, Cyan, order: 62, follow: transform, flash: true);
        }

        /// <summary>He takes his body back: the pose releases, the eyes return.</summary>
        public void Regain()
        {
            seizeLeft = 0f;
            var anim = GetComponent<CutoutAnimator2D>();
            if (anim != null && anim.IsHolding) anim.Release(.3f);
        }

        /// <summary>A pulse of the injection from his chest (the core reacts to the instability of the Núcleo).</summary>
        public void ChestPulse()
        {
            Vector2 at = (Vector2)transform.position + new Vector2(0f, 1.05f);
            BossVfx2D.Ring(at, Cyan, 3.6f, .6f, false);
            BossVfx2D.Sparks(at, Cyan, 10);
            if (aura != null) aura.intensity = 1.8f;
            BossAudio2D.Play(BossCue2D.Heartbeat);
            Sfx2D.PlayAt("kael.injection", at, .8f);
            Fx2D.Play("fx_wave", at, 1.8f, new Color(Cyan.r, Cyan.g, Cyan.b, .85f), speed: 1.4f, order: 62, follow: transform);
        }

        private void FlowStep()
        {
            // a spark climbs the chain of bones: hips → torso → front arm → forearm → sword
            var rig = GetComponentInChildren<CutoutRig2D>();
            if (rig == null || !rig.IsBuilt) return;
            FlowPulses++;
            StartCoroutine(FlowRoutine(rig));
        }

        private IEnumerator FlowRoutine(CutoutRig2D rig)
        {
            string[] chain = { "hips", "torso", "arm_f", "fore_f", "hand_f", "sword" };
            for (int i = 0; i < chain.Length; i++)
            {
                var b = rig.Bone(chain[i]);
                if (b != null) BossVfx2D.Sparks(b.position, Color.Lerp(Cyan, Color.white, .3f), 2);
                yield return new WaitForSeconds(.05f);
            }
        }

        /// <summary>IV-10: the moment it is administered — a surge of cyan and magenta, the cracks run open.</summary>
        public void Surge()
        {
            StartCoroutine(SurgeRoutine());
        }

        private IEnumerator SurgeRoutine()
        {
            Vector2 at = (Vector2)transform.position + Vector2.up;
            BossVfx2D.Ring(at, Cyan, 5f, .9f, false);
            BossVfx2D.Ring(at, Magenta, 3.2f, .7f, true);
            BossCamera2D.Shake(.25f, .6f);
            BossAudio2D.Play(BossCue2D.GuardRing);
            Sfx2D.PlayAt("energy.surge", at);
            Fx2D.Play("fx_column", at + Vector2.up * .4f, 3f, new Color(Cyan.r, Cyan.g, Cyan.b, .9f), order: 62);
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                grow = t / 1.4f;
                foreach (var c in cracks) if (c != null) c.Grow(grow);
                if (aura != null) aura.intensity = Mathf.Lerp(1.6f, .55f, grow);
                yield return null;
            }
            grow = 1f;
        }

        private void Update()
        {
            TryBuildCracks();
            UpdateSeizure();
            if (aura != null)
            {
                // irregular containment pulse: two rhythms that do not agree
                float a = Mathf.Sin(Time.time * 2.3f) * .5f + Mathf.Sin(Time.time * 5.7f + 1.3f) * .3f;
                aura.intensity = calm ? Mathf.MoveTowards(aura.intensity, .18f, Time.deltaTime) : Mathf.Max(aura.intensity * .98f, .45f + .15f * a);
                aura.color = Color.Lerp(Cyan, Magenta, Mathf.Clamp01(.15f + .15f * Mathf.Sin(Time.time * 1.1f)));
            }
            if (rigRoot == null || calm) return;
            if (tremorLeft > 0f)
            {
                tremorLeft -= Time.deltaTime;
                rigRoot.localPosition = rigRootBase + new Vector3(Random.Range(-.025f, .025f), Random.Range(-.012f, .012f), 0f);
                if (tremorLeft <= 0f) rigRoot.localPosition = rigRootBase;
            }
            else if (Time.time > nextTremor)
            {
                tremorLeft = .22f;                          // a few frames, never long enough to read as lost input
                nextTremor = Time.time + Random.Range(3f, 6.5f);
            }
        }
    }

    /// <summary>
    /// IV-10 «El pulso impuesto»: in the Atrio de la Inyección, once the record has been read (IV-09), Kael administers the
    /// injection. Lines split by a marker line (speaker "#", text "surge"): the surge happens there. The flag is set at the
    /// surge and the game saves when the scene ends (quitting half-way replays it intact).
    /// </summary>
    public sealed class InjectionScene2D : MonoBehaviour
    {
        private DialogueLine2D[] lines;
        private Vector2 column;
        private bool playing;
        public bool Playing => playing;

        public static InjectionScene2D Create(Rect area, Vector2 column, DialogueLine2D[] lines)
        {
            if (GameSession.HasFlag(KaelInjection2D.Flag)) return null;
            var go = new GameObject("Injection scene (IV-10)");
            go.transform.position = area.center;
            var s = go.AddComponent<InjectionScene2D>();
            s.lines = lines; s.column = column;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = area.size;
            return s;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            var d = GameplayDirector2D.Instance;
            if (playing || d == null || d.IsLocked || d.IsDeathSequence || !d.IsActiveProtagonist(other)) return;
            if (!GameSession.HasFlag(KaelInjection2D.DiscoveredFlag) || GameSession.HasFlag(KaelInjection2D.Flag)) return;
            playing = true;
            StartCoroutine(Play(d));
        }

        private IEnumerator Play(GameplayDirector2D d)
        {
            var kael = d.Kael;
            var cero = d.Cero;
            d.Lock("injection", true);
            kael.TryWarpTo(column + new Vector2(-.6f, .1f));
            cero.TryWarpTo(column + new Vector2(-3.2f, .1f));
            kael.FaceDirection(1);
            cero.FaceDirection(1);
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam != null) { cam.OverrideSmoothTime = 1f; cam.OverridePosition = new Vector3(column.x - 1.5f, column.y + 2f, 0f); }
            BossCamera2D.Frame(6.2f, 1.4f);
            var before = new List<DialogueLine2D>();
            var after = new List<DialogueLine2D>();
            bool past = false;
            foreach (var l in lines)
            {
                if (l == null) continue;
                if (l.speaker == "#") { past = true; continue; }
                (past ? after : before).Add(l);
            }
            bool done = before.Count == 0;
            if (!done) d.PlayDialogue(before.ToArray(), () => done = true);
            while (!done) yield return null;
            // the surge
            GameSession.SetFlag(KaelInjection2D.Flag);
            var overlay = KaelInjection2D.Ensure(kael);
            yield return null;
            overlay.Surge();
            var anim = kael.GetComponent<CutoutAnimator2D>();
            anim?.Hold("stagger", .08f);
            cero.GetComponent<CutoutAnimator2D>()?.Hold("recoil", .15f);
            yield return new WaitForSeconds(1.2f);
            anim?.Hold("kneel", .3f);
            yield return new WaitForSeconds(.6f);
            done = after.Count == 0;
            if (!done) d.PlayDialogue(after.ToArray(), () => done = true);
            while (!done) yield return null;
            anim?.Release(.4f);
            cero.GetComponent<CutoutAnimator2D>()?.Release(.3f);
            if (cam != null) cam.OverridePosition = null;
            BossCamera2D.Release();
            d.SnapshotHealthToSave();
            GameSession.Save(KaelInjection2D.Flag);
            d.Unlock("injection");
            playing = false;
            Destroy(gameObject);
        }
    }
}
