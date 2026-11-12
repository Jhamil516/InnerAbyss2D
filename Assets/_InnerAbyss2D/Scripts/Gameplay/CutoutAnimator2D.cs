using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Drives a <see cref="CutoutRig2D"/> from gameplay state with data-driven clips
    /// (Resources/Characters/abyss_clips.json). Locomotion: idle, run (phase advances with distance
    /// travelled to avoid foot sliding), jump, fall, land, dash, air flip. One-shots triggered by
    /// gameplay events: attack fwd/up/down (timed to MeleeAttack2D's wind-up/active window), hurt,
    /// death (held while downed), interact, evade (Cero), block/parry (Kael), power poses.
    /// Secondary motion on cape/tails/skirt reacts to velocity. Variant hooks (act-based
    /// instability) prepare Cero's infection and Kael's loss of control on the same rig.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    public sealed class CutoutAnimator2D : MonoBehaviour
    {
        private CutoutRig2D rig;
        private CharacterMotor2D motor;
        private CombatHealth2D health;
        private ProtagonistDefense2D defense;
        private bool isKael;

        private CutoutClip2D current;
        private float time;
        private float runPhase;
        private CutoutClip2D oneShot;
        private float oneShotTime;
        private readonly Dictionary<string, float> sampled = new Dictionary<string, float>();
        private readonly Dictionary<string, float> output = new Dictionary<string, float>();
        private readonly Dictionary<string, float> blendFrom = new Dictionary<string, float>();
        private float blendRemaining, blendDuration;
        private bool wasGrounded = true;
        private float lastVy;
        private float landLock;
        private float hurtLock;
        private float sway;
        private float afterimageTimer;

        /// <summary>0 = stable. Raises tremor and alters tint (Cero infection / Kael loss of control).</summary>
        public float Instability { get; set; }
        public string CurrentClipName => oneShot != null ? oneShot.Name : current?.Name;
        public float StrideLength { get; set; } = 2.3f;
        /// <summary>Diagnostics (tests / debugging).</summary>
        public int UpdateCount { get; private set; }
        public Vector2 LastVelocity { get; private set; }
        public string DebugState => $"clip={CurrentClipName} updates={UpdateCount} v={LastVelocity} grounded={(motor != null && motor.IsGrounded)} dt={Time.deltaTime:0.000} ts={Time.timeScale} rig={(rig != null && rig.IsBuilt)}";

        public static CutoutAnimator2D Attach(CharacterMotor2D motor, string kind)
        {
            var rig = UnityObjectExtensions2D.GetOrAdd<CutoutRig2D>(motor.gameObject);
            if (!rig.Build(kind)) return null;
            var animator = UnityObjectExtensions2D.GetOrAdd<CutoutAnimator2D>(motor.gameObject);
            animator.Initialize(rig, motor, kind == "Kael");
            return animator;
        }

        private void Initialize(CutoutRig2D cutout, CharacterMotor2D characterMotor, bool kael)
        {
            rig = cutout;
            motor = characterMotor;
            isKael = kael;
            StrideLength = kael ? 2.5f : 2.3f;
            health = GetComponent<CombatHealth2D>();
            defense = GetComponent<ProtagonistDefense2D>();
            if (health != null)
            {
                health.RefreshRenderers();
                health.Damaged += (_, _, _) => { if (!health.IsDead) { Play("hurt", .05f); hurtLock = .25f; } };
            }
            if (TryGetComponent(out MeleeAttack2D melee))
                melee.SwingStarted += direction => Play(direction == MeleeDirection2D.Up ? "attack_up" : direction == MeleeDirection2D.Down ? "attack_down" : "attack_fwd", .04f);
            if (TryGetComponent(out CharacterPower2D power)) power.Activated += () => Play(isKael ? "barrier" : "pulse", .05f);
            if (defense != null)
                defense.DefenseEvent += (kind, _) =>
                {
                    if (kind == "evade" || kind == "precise") Play("evade", .04f);
                    else if (kind == "parry") Play("parry", .03f);
                };
            if (TryGetComponent(out CharacterInteraction2D interaction)) interaction.Interacted += () => Play("interact", .08f);
            current = CutoutClipLibrary2D.Get("idle");
        }

        /// <summary>Plays a one-shot clip (falls back silently if the clip does not exist).</summary>
        public void Play(string clipName, float blend = .08f)
        {
            var clip = CutoutClipLibrary2D.Get(clipName);
            if (clip == null) return;
            BeginBlend(blend);
            oneShot = clip;
            oneShotTime = 0f;
            held = false;
        }

        /// <summary>
        /// Holds a clip (looping or not, the last pose is kept) until <see cref="Release"/>: used by
        /// scripted scenes such as the sister-sword hand-off.
        /// </summary>
        public void Hold(string clipName, float blend = .2f)
        {
            Play(clipName, blend);
            if (oneShot != null) held = true;
        }

        /// <summary>Ends a held or playing one-shot and blends back to locomotion.</summary>
        public void Release(float blend = .25f)
        {
            held = false;
            if (oneShot == null || oneShot.Name == "death") return;
            oneShot = null;
            BeginBlend(blend);
        }

        public bool IsHolding => held && oneShot != null;
        private bool held;

        private void BeginBlend(float seconds)
        {
            blendFrom.Clear();
            foreach (var kv in output) blendFrom[kv.Key] = kv.Value;
            blendDuration = blendRemaining = Mathf.Max(.0001f, seconds);
        }

        private void SetLoop(string clipName, float blend)
        {
            if (current != null && current.Name == clipName) return;
            var clip = CutoutClipLibrary2D.Get(clipName);
            if (clip == null) return;
            BeginBlend(blend);
            current = clip;
            time = 0f;
        }

        private void LateUpdate()
        {
            if (rig == null || !rig.IsBuilt || motor == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused
            Vector2 v = motor.Velocity;
            UpdateCount++;
            LastVelocity = v;
            bool grounded = motor.IsGrounded;
            rig.SetFacing(motor.FacingDirection);

            bool dead = health != null && health.IsDead;
            if (dead)
            {
                if (oneShot == null || oneShot.Name != "death") Play("death", .08f);
            }
            else if (oneShot != null && oneShot.Name == "death")
            {
                oneShot = null; // revived
                BeginBlend(.2f);
            }

            // air flip for double / triple jumps (Act II/III); detected as an upward impulse in the air
            if (!dead && !grounded && wasGrounded == false && v.y > 4f && lastVy < 1.5f && !motor.IsDashing && motor.ExtraAirJumps > 0)
                Play("flip", .03f);
            // landing
            if (!dead && grounded && !wasGrounded && lastVy < -3f)
            {
                if (oneShot == null || oneShot.Name == "flip") Play("land", .03f);
                landLock = .12f;
            }
            wasGrounded = grounded;
            lastVy = v.y;
            landLock -= dt;
            hurtLock -= dt;

            // locomotion layer
            if (motor.IsDashing) SetLoop("dash", .04f);
            else if (!grounded) SetLoop(v.y > .05f ? "jump" : "fall", .1f);
            else if (defense != null && defense.IsGuarding) SetLoop("block", .06f);
            else if (Mathf.Abs(v.x) > .15f) SetLoop("run", .1f);
            else SetLoop("idle", .15f);

            if (current != null)
            {
                if (current.PhaseDriven)
                {
                    runPhase += Mathf.Abs(v.x) * dt / Mathf.Max(.2f, StrideLength);
                    current.Sample(runPhase, sampled);
                }
                else
                {
                    time += dt;
                    current.Sample(time, sampled);
                }
            }
            CopyInto(sampled, output);

            // one-shot layer overrides the channels it animates
            if (oneShot != null)
            {
                oneShotTime += dt;
                oneShot.Sample(oneShotTime, sampled);
                foreach (var kv in sampled) output[kv.Key] = kv.Value;
                if (!held && !oneShot.Loop && oneShotTime >= oneShot.Length && oneShot.Name != "death")
                {
                    oneShot = null;
                    BeginBlend(.1f);
                }
            }

            // secondary motion: cloth trails opposite to horizontal speed, lifts when falling
            float targetSway = Mathf.Clamp(Mathf.Abs(v.x) * 2.2f - Mathf.Min(0f, v.y) * 2.5f, 0f, 30f);
            sway = Mathf.Lerp(sway, targetSway, 1f - Mathf.Exp(-dt * 6f));
            float flutter = Mathf.Sin(Time.time * 9f) * Mathf.Clamp01(Mathf.Abs(v.x) / 6f) * 3f;
            Add("cape", sway * .6f + flutter);
            Add("tail_a", sway + flutter * 1.3f);
            Add("tail_b", sway * .9f - flutter);
            Add("skirt_b", sway * .25f);

            if (Instability > 0f)
            {
                float n = Time.time * 13f;
                Add("head", (Mathf.PerlinNoise(n, 1f) - .5f) * 8f * Instability);
                Add("arm_f", (Mathf.PerlinNoise(n, 7f) - .5f) * 10f * Instability);
                Add("torso", (Mathf.PerlinNoise(n, 3f) - .5f) * 4f * Instability);
            }

            if (blendRemaining > 0f)
            {
                blendRemaining -= dt;
                float w = 1f - Mathf.Clamp01(blendRemaining / blendDuration);
                w = w * w * (3f - 2f * w);
                foreach (var kv in blendFrom)
                {
                    output.TryGetValue(kv.Key, out float to);
                    output[kv.Key] = Mathf.LerpAngle(kv.Value, to, w);
                }
            }
            rig.ApplyPose(output);

            if (motor.IsDashing)
            {
                afterimageTimer -= dt;
                if (afterimageTimer <= 0f)
                {
                    afterimageTimer = .045f;
                    rig.SpawnAfterimage(isKael ? new Color(1f, .55f, .6f, .38f) : new Color(.45f, 1f, .65f, .38f), .22f);
                }
            }
        }

        private void Add(string channel, float value)
        {
            output.TryGetValue(channel, out float v);
            output[channel] = v + value;
        }

        private static void CopyInto(Dictionary<string, float> from, Dictionary<string, float> to)
        {
            // keep keys from previous frames at 0 so blends never jump
            var keys = new List<string>(to.Keys);
            foreach (var k in keys) to[k] = 0f;
            foreach (var kv in from) to[kv.Key] = kv.Value;
        }
    }
}
