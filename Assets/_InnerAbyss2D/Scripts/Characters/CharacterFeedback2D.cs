using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Sound and effects of a protagonist, driven only by real events (never by a key press):
    /// <list type="bullet">
    /// <item>Movement: steps by distance walked on the ground, by surface (none in the air); jumps, double jump,
    /// Cero's triple jump, dash, landings by fall speed.</item>
    /// <item>Sword: the swing and its slash (the hit sound plays on the victim when the blade connects); hurt, death,
    /// reappearing.</item>
    /// <item>Defence: guard, parry, perfect parry, evade.</item>
    /// <item>Powers: the moments of each one (<see cref="CharacterPower2D.PowerEvent"/>).</item>
    /// </list>
    /// Identity: Cero light and green, Kael firm and crimson with cyan defence and containment. The companion is
    /// quieter than the active character.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterFeedback2D : MonoBehaviour
    {
        public static readonly Color CeroGreen = new Color(.55f, 1f, .5f, 1f);
        public static readonly Color KaelCrimson = new Color(1f, .3f, .4f, 1f);
        public static readonly Color KaelCyan = new Color(.45f, 1f, 1f, 1f);
        private static readonly Color Dust = new Color(.86f, .7f, .74f, .55f);

        public const float StrideLength = 1.15f;

        private CharacterMotor2D motor;
        private MeleeAttack2D melee;
        private CombatHealth2D health;
        private ProtagonistDefense2D defense;
        private CharacterPower2D power;
        private GameplayDirector2D director;
        private bool kael;
        private float stride;

        /// <summary>Steps played (tests: none while airborne).</summary>
        public int Steps { get; private set; }
        /// <summary>Landings reported by the motor and the fall speed of the last one (tests, diagnostics).</summary>
        public int Landings { get; private set; }
        /// <summary>Swings heard (tests, diagnostics).</summary>
        public int Swings { get; private set; }
        public float LastFallSpeed { get; private set; }
        public Color Accent => kael ? KaelCrimson : CeroGreen;
        public Color DefenceColor => kael ? KaelCyan : CeroGreen;

        public static void Attach(GameObject character)
        {
            if (character != null && character.GetComponent<CharacterFeedback2D>() == null) character.AddComponent<CharacterFeedback2D>();
        }

        private void Awake()
        {
            kael = TryGetComponent(out CharacterIdentity2D id) && id.Id == CharacterId.Kael;
        }

        private bool bound;

        /// <summary>Listens to the parts of the character (some are added after this one, e.g. the defence).</summary>
        private void Bind()
        {
            if (motor == null && TryGetComponent(out motor)) { motor.Jumped += OnJumped; motor.Dashed += OnDashed; motor.Landed += OnLanded; }
            if (melee == null && TryGetComponent(out melee)) melee.SwingStarted += OnSwing;
            if (health == null && TryGetComponent(out health)) { health.Damaged += OnDamaged; health.Died += OnDied; health.DamageNegated += OnNegated; }
            if (defense == null && TryGetComponent(out defense)) defense.DefenseEvent += OnDefense;
            if (power == null && TryGetComponent(out power)) power.PowerEvent += OnPower;
            if (director == null && (director = GameplayDirector2D.Instance) != null) director.PlayerRespawned += OnRespawned;
            bound = motor != null && melee != null && health != null && defense != null && power != null && director != null;
        }

        private void OnEnable() => Bind();

        private void OnDisable()
        {
            if (motor != null) { motor.Jumped -= OnJumped; motor.Dashed -= OnDashed; motor.Landed -= OnLanded; }
            if (melee != null) melee.SwingStarted -= OnSwing;
            if (health != null) { health.Damaged -= OnDamaged; health.Died -= OnDied; health.DamageNegated -= OnNegated; }
            if (defense != null) defense.DefenseEvent -= OnDefense;
            if (power != null) power.PowerEvent -= OnPower;
            if (director != null) director.PlayerRespawned -= OnRespawned;
            motor = null; melee = null; health = null; defense = null; power = null; director = null;
            bound = false;
        }

        private bool Active => director == null || director.Active == null || director.Active == motor;
        private float Loud => Active ? 1f : .55f;
        private Vector2 Feet => (Vector2)transform.position + Vector2.up * .05f;
        /// <summary>Sorting just behind the character's own rig (the barrier never covers Kael).</summary>
        private (string layer, int order) Behind
        {
            get
            {
                var rig = GetComponent<CutoutRig2D>();
                return rig != null && rig.Sorting != null ? (SortingLayer.IDToName(rig.Sorting.sortingLayerID), rig.Sorting.sortingOrder - 1) : ("Default", 1);
            }
        }
        private Vector2 Chest => (Vector2)transform.position + Vector2.up * .95f;
        private int Facing => motor != null && motor.FacingDirection < 0 ? -1 : 1;

        private string StepCue()
        {
            var area = director != null && director.Layout != null ? director.Layout.AreaAt(transform.position.x) : null;
            string id = area?.id ?? string.Empty;
            return id.StartsWith("act3") ? "step.firm" : id.StartsWith("act4") ? "step.muffled" : "step.soft";
        }

        private void Update()
        {
            if (!bound) Bind();
            if (motor == null) return;
            // steps by the distance walked on the ground: none in the air, none while dashing, none standing still
            float vx = Mathf.Abs(motor.Velocity.x);
            if (!motor.IsGrounded || motor.IsDashing || vx < 1.1f || motor.IsDowned) { stride = Mathf.Min(stride, StrideLength * .6f); return; }
            stride += vx * Time.deltaTime;
            if (stride < StrideLength) return;
            stride -= StrideLength;
            Steps++;
            Sfx2D.PlayAt(StepCue(), Feet, (kael ? 1.1f : .9f) * Loud, kael ? .92f : 1.05f);
            if (vx > 5.5f && Steps % 2 == 0) Puff(Feet + new Vector2(-Facing * .25f, .05f), .38f, .3f, new Vector2(-Facing * .6f, .15f));
        }

        private void Puff(Vector2 at, float size, float life, Vector2 drift) =>
            Fx2D.Play("fx_puff", at, size, Dust, Random.Range(0f, 360f), life: life, grow: 1.7f, order: 0, drift: drift);

        // ------------------------------------------------------------------ movement
        private void OnJumped(int airJump)
        {
            if (airJump == 0)
            {
                Sfx2D.PlayAt(kael ? "jump.kael" : "jump.cero", Feet, Loud);
                Puff(Feet + new Vector2(-.22f, 0f), .45f, .38f, new Vector2(-.7f, .25f));
                Puff(Feet + new Vector2(.22f, 0f), .45f, .38f, new Vector2(.7f, .25f));
                return;
            }
            if (airJump >= 2 && !kael)
            {
                // Cero's third jump: a burst of viral energy under the feet, unlike the double jump
                Sfx2D.PlayAt("jump.triple", Feet, Loud);
                Fx2D.Play("fx_ringspark", Feet + Vector2.down * .1f, 1.5f, new Color(CeroGreen.r, CeroGreen.g, CeroGreen.b, .9f), speed: 1.6f, order: 0);
                Fx2D.Play("fx_glow", Feet + Vector2.up * .2f, 1.1f, CeroGreen, flash: true);
                return;
            }
            Sfx2D.PlayAt("jump.air", Feet, Loud, kael ? .9f : 1.08f);
            Fx2D.Play("fx_wave", Feet, .9f, new Color(Accent.r, Accent.g, Accent.b, .75f), speed: 1.8f, order: 0);
        }

        private void OnDashed()
        {
            Sfx2D.PlayAt("dash", Chest, Loud, kael ? .9f : 1.06f);
            int f = Facing;
            Fx2D.Play("fx_slash", Chest + new Vector2(-f * .9f, -.15f), .7f, new Color(Accent.r, Accent.g, Accent.b, .55f), flipX: f < 0, speed: 1.4f, order: 0);
            Puff(Feet + new Vector2(-f * .3f, .05f), .5f, .35f, new Vector2(-f * 1.4f, .2f));
        }

        private void OnLanded(float fallSpeed)
        {
            Landings++;
            LastFallSpeed = fallSpeed;
            if (fallSpeed < 4f) return;
            bool heavy = fallSpeed > 14f;
            Sfx2D.PlayAt(heavy ? "land.heavy" : "land", Feet, Mathf.Lerp(.6f, 1f, Mathf.InverseLerp(4f, 16f, fallSpeed)) * Loud);
            float size = Mathf.Lerp(.4f, .75f, Mathf.InverseLerp(4f, 18f, fallSpeed));
            Puff(Feet + new Vector2(-.3f, 0f), size, .42f, new Vector2(-1f, .2f));
            Puff(Feet + new Vector2(.3f, 0f), size, .42f, new Vector2(1f, .2f));
            if (heavy) Fx2D.Play("fx_splash", Feet + Vector2.up * .3f, .9f, Dust, order: 0);
        }

        // ------------------------------------------------------------------ sword and body
        private void OnSwing(MeleeDirection2D direction)
        {
            Swings++;
            Sfx2D.PlayAt("sword.swing", Chest, Loud, kael ? .88f : 1.12f);
            int f = Facing;
            Vector2 at; float rot;
            switch (direction)
            {
                case MeleeDirection2D.Up: at = (Vector2)transform.position + new Vector2(f * .25f, 1.9f); rot = f * 70f; break;
                case MeleeDirection2D.Down: at = (Vector2)transform.position + new Vector2(f * .25f, -.2f); rot = -f * 70f; break;
                default: at = Chest + new Vector2(f * 1.05f, 0f); rot = 0f; break;
            }
            var c = Accent;
            // the crescent of the blade (high-resolution CC0 cuts): Cero quick and light, Kael broader and heavier;
            // a variant lives a fraction of the swing and fades, so the trail never outlasts the movement
            if (Fx2D.Has("fx_cut"))
                Fx2D.Play("fx_cut", at, kael ? .98f : .82f, new Color(c.r, c.g, c.b, kael ? .82f : .74f), rot, f < 0,
                    life: kael ? .2f : .15f, grow: kael ? 1.1f : 1.16f, order: 60);
            else Fx2D.Play("fx_slash", at, kael ? 1.15f : .95f, new Color(c.r, c.g, c.b, .85f), rot, f < 0, speed: kael ? 1.1f : 1.4f, order: 60);
        }

        private void OnDamaged(CombatHealth2D h, int amount, DamageContext2D context)
        {
            Sfx2D.PlayAt(kael ? "hurt.kael" : "hurt.cero", Chest, Loud);
            Fx2D.Play("fx_flash", Chest, .8f, new Color(1f, .35f, .4f, .8f), life: .2f, grow: 1.3f, order: 61, flash: true);
            Fx2D.Play("fx_sparks", Chest, .8f, new Color(1f, .4f, .45f, 1f), order: 61);
        }

        private void OnNegated(CombatHealth2D h, DamageContext2D context)
        {
            // Kael's ward or a guard absorbed the blow
            if (power != null && power.IsWardActive)
            {
                Sfx2D.PlayAt("kael.barrier.hit", Chest, Loud);
                Fx2D.Play("fx_glow", Chest, 1.2f, KaelCyan, order: 61, flash: true);
            }
        }

        private void OnDied(CombatHealth2D h)
        {
            Sfx2D.PlayAt("death.player", Chest, Loud);
            Fx2D.Play("fx_burst", Chest, 2f, new Color(Accent.r, Accent.g, Accent.b, .9f), order: 61);
        }

        private void OnRespawned()
        {
            if (!Active) return;
            Sfx2D.PlayAt("respawn", Chest);
            Fx2D.Play("fx_column", (Vector2)transform.position + Vector2.up * 1.2f, 2.6f, new Color(Accent.r, Accent.g, Accent.b, .9f), order: 61);
        }

        // ------------------------------------------------------------------ defence
        private void OnDefense(string kind, Vector2 at)
        {
            var c = DefenceColor;
            switch (kind)
            {
                case "block":
                    at += new Vector2(Facing * .6f, .7f);
                    Sfx2D.PlayAt("block", at, Loud);
                    Fx2D.Play("fx_glow", at, 1.1f, c, order: 61, flash: true);
                    Fx2D.Play("fx_sparks", at, .8f, c, order: 61);
                    break;
                case "parry":
                    // Kael's parry, struck inside its window (the perfect timing): a bell over the steel, a wide
                    // cyan ring, a brief flash and a moderate shake, unmistakable next to a plain guard
                    at += new Vector2(Facing * .6f, .7f);
                    Sfx2D.PlayAt("parry", at, Loud);
                    Sfx2D.PlayAt("parry.perfect", at, .9f * Loud);
                    Fx2D.Play("fx_wave", at, 2.6f, c, speed: 1.4f, order: 61);
                    Fx2D.Play("fx_flash", at, .7f, new Color(.75f, 1f, 1f, .55f), life: .12f, grow: 1.4f, order: 62, flash: true);   // brief: Kael stays readable
                    Fx2D.Play("fx_sparks", at, 1.1f, c, order: 62);
                    if (Active) BossCamera2D.Shake(.1f, .14f);
                    break;
                case "precise":
                    // Cero's precise evade (the time slows): a green ring of viral energy, an airy rise
                    at += Vector2.up * .7f;
                    Sfx2D.PlayAt("jump.triple", at, .8f * Loud, 1.2f);
                    Fx2D.Play("fx_ringspark", at, 2.2f, new Color(c.r, c.g, c.b, .85f), speed: 1.3f, order: 61);
                    Fx2D.Play("fx_glow", at, 1.4f, c, order: 62, flash: true);
                    break;
                case "evade":
                    Sfx2D.PlayAt("dash", at, .6f * Loud, 1.2f);
                    Puff(Feet, .45f, .3f, new Vector2(-Facing * 1f, .2f));
                    break;
            }
        }

        // ------------------------------------------------------------------ powers
        private void OnPower(string kind, Vector2 at)
        {
            int f = Facing;
            switch (kind)
            {
                case "pulse":
                    Sfx2D.PlayAt("cero.pulse", at);
                    Fx2D.Play("fx_ringspark", Feet, 3.2f, new Color(CeroGreen.r, CeroGreen.g, CeroGreen.b, .85f), speed: 1.3f, order: 0);
                    Fx2D.Play("fx_glow", Chest, 1.8f, CeroGreen, order: 61, flash: true);
                    break;
                case "ward.on":
                {
                    // the barrier rises round him (behind him), then the bubble holds (KaelWardVfx2D)
                    Sfx2D.PlayAt("kael.barrier", at);
                    var (layer, order) = Behind;
                    if (!Fx2D.Play("fx_ward_open", at + Vector2.up * .1f, 4.2f, new Color(KaelCyan.r, KaelCyan.g, KaelCyan.b, .32f), order: order, follow: transform, speed: 1.6f, layer: layer))
                        Fx2D.Play("fx_wave", at, 3f, KaelCyan, speed: 1.2f, order: 61);
                    Fx2D.Play("fx_glow", at, 1.5f, KaelCyan, order: 61, flash: true);
                    break;
                }
                case "ward.off":
                {
                    // the barrier folds into a line and is gone
                    Sfx2D.PlayAt("kael.barrier", at, .5f, .8f);
                    var (layer, order) = Behind;
                    if (!Fx2D.Play("fx_ward_close", at + Vector2.up * .1f, 4.2f, new Color(KaelCyan.r, KaelCyan.g, KaelCyan.b, .3f), order: order, follow: transform, speed: 1.9f, layer: layer))
                        Fx2D.Play("fx_wave", at, 2.2f, new Color(KaelCyan.r, KaelCyan.g, KaelCyan.b, .45f), speed: 1.6f, order: 61);
                    break;
                }
                case "purify":
                    Sfx2D.PlayAt("kael.purify", at);
                    Sfx2D.PlayAt("sword.swing", at, .8f, .85f);
                    if (Fx2D.Has("fx_cut")) Fx2D.Play("fx_cut", at, 1.5f, new Color(KaelCyan.r, KaelCyan.g, KaelCyan.b, .9f), 0f, f < 0, life: .28f, grow: 1.18f, order: 62);
                    else Fx2D.Play("fx_slash", at, 1.9f, KaelCyan, 0f, f < 0, speed: 1.2f, order: 62);
                    Fx2D.Play("fx_sparks", at, 1.2f, KaelCyan, order: 62);
                    break;
                case "rupture.charge":
                    Sfx2D.PlayAt("cero.rupture.charge", at);
                    Fx2D.Play("fx_glow", at, 1.3f, CeroGreen, order: 62, follow: transform, speed: .7f);
                    break;
                case "rupture":
                    Sfx2D.PlayAt("cero.rupture", at);
                    Fx2D.Play("fx_burst", at, 3f, new Color(CeroGreen.r, CeroGreen.g, CeroGreen.b, .6f), order: 59, speed: 1.3f);
                    Fx2D.Play("fx_splash", at + Vector2.down * .3f, 2.2f, new Color(.75f, 1f, .6f, .9f), order: 62);
                    Fx2D.Play("fx_sparks", at, 1.6f, CeroGreen, order: 62);
                    break;
                case "impact.fall":
                    Sfx2D.PlayAt("dash", at, .8f, .7f);
                    break;
                case "impact":
                    Sfx2D.PlayAt("kael.impact", at);
                    Sfx2D.PlayAt("land.heavy", at, .9f, .8f);
                    Fx2D.Play("fx_wave", at + Vector2.up * .3f, 5.2f, KaelCyan, speed: 1.2f, order: 61);
                    Fx2D.Play("fx_blast", at + Vector2.up * .5f, 2.2f, new Color(KaelCyan.r, KaelCyan.g, KaelCyan.b, .7f), life: .45f, grow: 1.6f, order: 61, flash: true);
                    Puff(at + new Vector2(-.8f, 0f), .8f, .5f, new Vector2(-2f, .3f));
                    Puff(at + new Vector2(.8f, 0f), .8f, .5f, new Vector2(2f, .3f));
                    break;
            }
        }
    }
}
