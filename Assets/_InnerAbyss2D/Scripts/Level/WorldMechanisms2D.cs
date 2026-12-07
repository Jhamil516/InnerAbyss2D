using System;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [Serializable]
    public sealed class GeoMover2D
    {
        public string id;
        public float x0, y0, x1, y1;   // top-left of the walkable surface at both ends
        public float w = 2f;
        public float speed = 2.4f;
        public float pause = 1f;
        public string requiresFlag;    // lift sleeps at (x0,y0) until this flag exists
        public float leverX, leverY;
        public string label;
        /// <summary>No valve: the flag is set by something else (Acto IV: Kael's Impacto wakes the column of K04).</summary>
        public bool noLever;
        /// <summary>A lift that waits at its start for a rider, carries him to the end and comes back when nobody is on it.</summary>
        public bool ride;
    }

    [Serializable]
    public sealed class GeoGate2D
    {
        public string id;
        public string kind = "veil";   // veil (sword) | dense (Cero: Infiltración) | cyst (Kael: Corte purificador) | sync (Sincronía F)
        public float x, y, h = 4f, w = .8f;
        public string requires;        // "flag:<id>" or "power:<id>" (dense/cyst)
        public string hint;
    }

    [Serializable] public sealed class GeoPulse2D { public float x0, x1, top, on = 2.6f, off = 1.3f, phase; }
    [Serializable] public sealed class GeoKill2D { public float x0, x1, y; }

    /// <summary>
    /// Moving membrane platform carried by a living bladder. "loop" movers ping-pong between two
    /// points; lifts with <see cref="GeoMover2D.requiresFlag"/> sleep at the start until a valve
    /// (E) wakes them, and the awakening is persistent. Kinematic: characters standing on it are
    /// carried through <see cref="IMovingGround2D"/>.
    /// </summary>
    public sealed class MovingPlatform2D : MonoBehaviour, IMovingGround2D
    {
        private Rigidbody2D body;
        private Vector2 a, b;
        private float speed, pause, pauseRemaining;
        private bool towardsB = true, ride;
        private string requiresFlag;
        private SpriteRenderer bladder;
        public Vector2 Velocity { get; private set; }
        public bool IsAwake => string.IsNullOrEmpty(requiresFlag) || GameSession.HasFlag(requiresFlag);
        public string Id { get; private set; }
        public Vector2 PointA => a;
        public Vector2 PointB => b;
        public float Width { get; private set; }

        public static MovingPlatform2D Create(GeoMover2D def, Transform root)
        {
            var go = LevelGeometry2D.Platform(def.x0, def.x0 + def.w, def.y0, root, $"Moving membrane [{def.id}]", SurfaceKind2D.Nodule, false);
            var mover = go.AddComponent<MovingPlatform2D>();
            mover.Id = def.id;
            mover.Width = def.w;
            mover.a = go.transform.position;
            mover.b = mover.a + new Vector2(def.x1 - def.x0, def.y1 - def.y0);
            mover.speed = Mathf.Max(.3f, def.speed);
            mover.pause = Mathf.Max(0f, def.pause);
            mover.requiresFlag = def.requiresFlag;
            mover.ride = def.ride;
            mover.body = go.AddComponent<Rigidbody2D>();
            mover.body.bodyType = RigidbodyType2D.Kinematic;
            mover.body.interpolation = RigidbodyInterpolation2D.Interpolate;
            mover.body.useFullKinematicContacts = true;
            mover.bladder = WorldArt2D.CreateSprite("mover_bladder", go.transform, new Vector3(0f, -.42f, 0f), .9f, Color.white, -5);
            mover.bladder.transform.localScale = new Vector3(mover.bladder.transform.localScale.x * Mathf.Max(.6f, def.w / 2.2f), mover.bladder.transform.localScale.y, 1f);
            mover.bladder.enabled = false;   // the cell nodule built by Platform() is the visible body now
            WorldPickup2D.AddGlow(go, new Color(1f, .55f, .62f), 1.6f, .45f);
            if (!string.IsNullOrEmpty(def.requiresFlag) && !def.noLever)
                MoverValve2D.Create(mover, new Vector2(def.leverX, def.leverY), def.label, def.requiresFlag, root);
            return mover;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 p = body.position;
            if (!IsAwake)
            {
                Velocity = Vector2.zero;
                if (bladder != null) bladder.color = new Color(.55f, .45f, .5f, 1f);
                return;
            }
            if (bladder != null) bladder.color = Color.Lerp(Color.white, new Color(1f, .8f, .85f), .5f + .5f * Mathf.Sin(Time.time * 3f));
            if (pauseRemaining > 0f)
            {
                pauseRemaining -= dt;
                Velocity = Vector2.zero;
                return;
            }
            if (ride)
            {
                // waits at its start (or its end) for someone to step on; leaves the end empty only to come back for him
                bool rider = HasRider();
                bool atA = (p - a).sqrMagnitude < .0004f, atB = (p - b).sqrMagnitude < .0004f;
                if (atA && !rider) { Velocity = Vector2.zero; towardsB = true; return; }
                if (atB && rider) { Velocity = Vector2.zero; return; }
                towardsB = rider;
            }
            Vector2 target = towardsB ? b : a;
            Vector2 next = Vector2.MoveTowards(p, target, speed * dt);
            Velocity = (next - p) / dt;
            body.MovePosition(next);
            if ((next - target).sqrMagnitude < .0001f)
            {
                towardsB = !towardsB;
                pauseRemaining = pause;
            }
        }

        private bool HasRider()
        {
            var d = GameplayDirector2D.Instance;
            var m = d != null ? d.Active : null;
            if (m == null) return false;
            Vector2 mp = m.transform.position;
            return ContainsX(mp.x, -.2f) && mp.y >= SurfaceY - .5f && mp.y <= SurfaceY + .6f;
        }

        /// <summary>Normalized progress 0 (A) .. 1 (B), used by the companion to time boarding.</summary>
        public float Progress => (b - a).sqrMagnitude < .001f ? 0f : Vector2.Dot((Vector2)transform.position - a, b - a) / (b - a).sqrMagnitude;
        public float SurfaceY => transform.position.y + .15f;
        public bool ContainsX(float x, float margin = 0f) => Mathf.Abs(x - transform.position.x) <= Width * .5f - margin;
    }

    /// <summary>Valve that wakes a sleeping lift (persistent shortcut).</summary>
    public sealed class MoverValve2D : MonoBehaviour, IInteractable2D
    {
        private string flag, label;
        private SpriteRenderer visual;
        public bool CanInteract => !GameSession.HasFlag(flag);
        public string Prompt => string.IsNullOrEmpty(label) ? "Despertar la vejiga elevadora" : label;

        public static MoverValve2D Create(MovingPlatform2D mover, Vector2 position, string label, string flag, Transform root)
        {
            var go = new GameObject($"Lift valve [{flag}]");
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var valve = go.AddComponent<MoverValve2D>();
            valve.flag = flag;
            valve.label = label;
            valve.visual = WorldArt2D.CreateSprite("valve", go.transform, new Vector3(0f, .55f, .1f), 1.1f, Color.white, 3);
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.4f, 1.8f);
            trigger.offset = new Vector2(0f, .7f);
            valve.Refresh();
            return valve;
        }

        private void Refresh()
        {
            if (visual != null) visual.color = CanInteract ? Color.white : new Color(.6f, 1f, .7f);
        }

        public void Interact(CharacterMotor2D actor)
        {
            if (!CanInteract) return;
            GameSession.SetFlag(flag);
            Refresh();
            WorldArt2D.Flash("ring_green", transform.position + Vector3.up * .6f, Color.white, 3f, .5f);
            GameplayDirector2D.Instance?.ShowMessage("La vejiga se llena de fluido y empieza a subir: atajo abierto.", 3f);
        }
    }

    /// <summary>
    /// Ability barrier. «veil»: a curtain of tendrils that any sword cut opens for good (Cero after
    /// the hand-off, or Kael). «dense» (Infiltración) and «cyst» (Corte purificador) open only when
    /// the required power/flag exists — visible but unreachable secrets in Act I. Opening is
    /// persistent (flag = id). «sync»: a twin sphincter that only opens to a Sincronía (F) of both
    /// protagonists next to it. Touching a closed gate explains what it needs.
    /// </summary>
    public sealed class AbilityGate2D : MonoBehaviour, ISwordCuttable2D, ISyncTarget2D
    {
        public string Id { get; private set; }
        public string Kind { get; private set; }
        private string requires, hint;
        private BoxCollider2D wall;
        private SpriteRenderer visual;
        private float hintCooldown;
        private float dissolve = -1f;
        private SpriteRenderer upperSeal;
        public bool IsOpen => GameSession.HasFlag(Id);

        private void Start()
        {
            // sealed up to the ceiling: a gate must be opened (cut, purified, infiltrated, synchronised), never jumped.
            // Floor plates and anchors are not passages through a wall: nothing to seal above them.
            if (wall != null && wall.enabled && Kind != "fracture" && Kind != "anchor")
            {
                var tint = Kind == "dense" ? new Color(.8f, .6f, 1f, .8f) : Kind == "cyst" ? new Color(1f, .9f, .78f, .8f)
                    : Kind == "sync" ? new Color(1f, .8f, .72f, .8f) : new Color(.6f, 1f, .72f, .8f);
                upperSeal = PassageSeal2D.Seal(wall, tint);
            }
        }

        public static AbilityGate2D Create(GeoGate2D def, Transform root)
        {
            var go = new GameObject($"Gate ({def.kind}) [{def.id}]");
            go.layer = LevelGeometry2D.GroundLayer;
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(def.x, def.y + def.h * .5f, 0f);
            var gate = go.AddComponent<AbilityGate2D>();
            gate.Id = def.id;
            gate.Kind = string.IsNullOrEmpty(def.kind) ? "veil" : def.kind;
            gate.requires = def.requires;
            gate.hint = def.hint;
            gate.wall = go.AddComponent<BoxCollider2D>();
            gate.wall.size = new Vector2(def.w, def.h);
            string sprite = gate.Kind == "dense" || gate.Kind == "sync" ? "gate_dense" : gate.Kind == "cyst" || gate.Kind == "fragile" ? "gate_cyst"
                : gate.Kind == "fracture" ? "tile_crust" : gate.Kind == "anchor" ? "node_energy" : "gate_veil";
            gate.visual = WorldArt2D.CreateSprite(sprite, go.transform, Vector3.zero, def.h + .2f, Color.white, 2);
            float widthScale = (def.w + (gate.Kind == "veil" ? .5f : .3f)) / Mathf.Max(.01f, gate.visual.sprite.bounds.size.x * gate.visual.transform.localScale.x);
            var s = gate.visual.transform.localScale;
            gate.visual.transform.localScale = new Vector3(s.x * widthScale, s.y, 1f);
            if (gate.Kind == "sync") gate.visual.color = new Color(1f, .78f, .7f);   // warm twin pulse, not the violet of Infiltración
            if (gate.Kind == "fragile") gate.visual.color = new Color(1f, .7f, .82f);  // brittle pink tissue (Ruptura)
            if (gate.Kind == "fracture") gate.visual.color = new Color(.85f, .95f, 1f); // cracked floor plate (Impacto)
            if (gate.Kind == "anchor") gate.visual.color = new Color(.55f, 1f, 1f);     // dormant containment anchor (Impacto)
            var glowColor = gate.Kind == "dense" ? new Color(.7f, .45f, 1f) : gate.Kind == "cyst" ? new Color(1f, .85f, .7f)
                : gate.Kind == "sync" || gate.Kind == "fracture" || gate.Kind == "anchor" ? new Color(.7f, 1f, 1f)
                : gate.Kind == "fragile" ? new Color(.65f, 1f, .5f) : new Color(.45f, 1f, .65f);
            WorldPickup2D.AddGlow(go, glowColor, Mathf.Max(2f, def.h * .7f), .45f);
            if (gate.IsOpen || (!gate.OpensByAction && gate.RequirementMet())) gate.Open(false);
            GameSession.ProgressChanged += gate.OnProgress;
            return gate;
        }

        private void OnDestroy() => GameSession.ProgressChanged -= OnProgress;

        private void OnProgress()
        {
            // velos densos, quistes y esfínteres gemelos se abren por una acción en el sitio, no solos
            if (wall != null && wall.enabled && !OpensByAction && RequirementMet()) Open(true);
        }

        /// <summary>Dense veils (Infiltración), crusts (Corte purificador) and twin sphincters (Sincronía) need an action on the spot.</summary>
        private bool OpensByAction => Kind == "veil" || Kind == "dense" || Kind == "cyst" || Kind == "sync"
                                      || Kind == "fragile" || Kind == "fracture" || Kind == "anchor";

        /// <summary>Ruptura orgánica (Cero): fragile tissue within range bursts open for good.</summary>
        public bool TryRupture(Vector2 origin, float range)
        {
            if (Kind != "fragile" || wall == null || !wall.enabled) return false;
            if (Vector2.Distance(wall.bounds.ClosestPoint(origin), origin) > range) return false;
            Open(true);
            GameplayDirector2D.Instance?.ShowMessage("La Ruptura revienta el tejido frágil. El paso queda abierto... y el tejido, herido.", 3f);
            return true;
        }

        /// <summary>Impacto de contención (Kael): fracturable floors give way; containment anchors wake.</summary>
        public bool TryImpact(Vector2 origin, float range)
        {
            if ((Kind != "fracture" && Kind != "anchor") || wall == null || !wall.enabled) return false;
            if (Vector2.Distance(wall.bounds.ClosestPoint(origin), origin) > range) return false;
            Open(true);
            GameplayDirector2D.Instance?.ShowMessage(Kind == "fracture" ? "El Impacto quiebra la placa: el suelo cede." : "El anclaje de contención despierta.", 2.6f);
            return true;
        }

        /// <summary>All "&amp;"-separated flags/powers in <c>requires</c> exist (twin sphincters wait for both tasks).</summary>
        private bool AllRequirementsMet()
        {
            if (string.IsNullOrEmpty(requires)) return true;
            foreach (var part in requires.Split('&'))
            {
                string r = part.Trim();
                if (r.Length == 0) continue;
                bool ok = r.StartsWith("power:") ? GameSession.IsPowerUnlocked(r.Substring(6))
                        : r.StartsWith("flag:") ? GameSession.HasFlag(r.Substring(5)) : GameSession.HasFlag(r);
                if (!ok) return false;
            }
            return true;
        }

        /// <summary>
        /// What a twin sphincter still waits for: only the tasks not done yet (its level hint when the requirement is
        /// not one of the known gates). Once both are done the gate says so (2026-12-07: it kept repeating the full
        /// hint after both tasks, and the player believed the way was broken).
        /// </summary>
        private string MissingRequirementsText()
        {
            var missing = new List<string>();
            bool unknown = false;
            if (!string.IsNullOrEmpty(requires))
                foreach (var part in requires.Split('&'))
                {
                    string r = part.Trim();
                    if (r.Length == 0) continue;
                    bool ok = r.StartsWith("power:") ? GameSession.IsPowerUnlocked(r.Substring(6))
                            : r.StartsWith("flag:") ? GameSession.HasFlag(r.Substring(5)) : GameSession.HasFlag(r);
                    if (ok) continue;
                    string what = RequirementLabel(r);
                    if (what == null) unknown = true; else missing.Add(what);
                }
            if (unknown || missing.Count == 0) return !string.IsNullOrEmpty(hint) ? hint : "El esfínter gemelo aún late débil.";
            return "El esfínter gemelo aún late débil. Falta: " + string.Join(" y ", missing) + ".";
        }

        /// <summary>A readable task for a requirement that is another gate of the level («dense» = Cero's infiltration, «cyst» = Kael's cut).</summary>
        private static string RequirementLabel(string flag)
        {
            foreach (var g in FindObjectsByType<AbilityGate2D>())
            {
                if (g.Id != flag) continue;
                if (g.Kind == "dense") return "que Cero se infiltre por el velo del conducto alto";
                if (g.Kind == "cyst") return "que Kael purifique la costra con el Corte purificador";
                if (g.Kind == "veil") return "cortar el velo de zarcillos";
                return null;
            }
            return null;
        }

        /// <summary>Corte purificador: a crust (kind «cyst») within range of the slash dissolves for good.</summary>
        public bool TryPurify(Vector2 origin, float range)
        {
            if (Kind != "cyst" || wall == null || !wall.enabled) return false;
            if (Vector2.Distance(wall.bounds.ClosestPoint(origin), origin) > range) return false;
            Open(true);
            GameplayDirector2D.Instance?.ShowMessage("El corte purificador disuelve la costra infectada.", 2.6f);
            return true;
        }

        private bool RequirementMet()
        {
            if (Kind == "veil" || Kind == "sync" || string.IsNullOrEmpty(requires)) return false;
            if (requires.StartsWith("power:")) return GameSession.IsPowerUnlocked(requires.Substring(6));
            if (requires.StartsWith("flag:")) return GameSession.HasFlag(requires.Substring(5));
            return GameSession.HasFlag(requires);
        }

        public void OnSwordCut(MeleeAttack2D attacker, Vector2 direction)
        {
            if (Kind != "veil" || wall == null || !wall.enabled) return;
            Open(true);
            GameplayDirector2D.Instance?.ShowMessage("El velo de zarcillos se abre. El paso quedará libre.", 2.5f);
        }

        public bool TrySynchronize(Vector2 origin)
        {
            if (Kind != "sync" || wall == null || !wall.enabled) return false;
            if (!AllRequirementsMet())
            {
                GameplayDirector2D.Instance?.ShowMessage(MissingRequirementsText(), 3.5f);
                return false;
            }
            Open(true);
            GameplayDirector2D.Instance?.ShowMessage("El esfínter gemelo responde a los dos pulsos y se abre.", 3f);
            return true;
        }

        /// <summary>Opens the gate (tests and powers). Persistent.</summary>
        public void Open(bool animate)
        {
            GameSession.SetFlag(Id);
            if (wall != null) wall.enabled = false;
            if (upperSeal != null) upperSeal.enabled = false;
            if (!animate)
            {
                if (visual != null) visual.enabled = false;
                return;
            }
            WorldArt2D.Flash(Kind == "veil" ? "ring_green" : "ring_cyan", transform.position, Color.white, 3.5f, .45f);
            GateFeedback();
            dissolve = 0f;
        }

        // what each opening sounds and looks like: the infiltration column, a membrane torn by the Rupture, a plate
        // broken by the Containment Impact, a purified crust, an anchor waking, a veil cut by the sword
        private void GateFeedback()
        {
            Vector2 at = transform.position;
            switch (Kind)
            {
                case "dense":
                    Sfx2D.PlayAt("cero.infiltrate", at);
                    Fx2D.Play("fx_column", at + Vector2.up * .4f, 2.8f, new Color(.55f, 1f, .5f, .95f), order: 62);
                    break;
                case "fragile":
                    Sfx2D.PlayAt("membrane", at, 1f, .8f);
                    Fx2D.Play("fx_splash", at, 2.4f, new Color(1f, .62f, .7f, .95f), order: 62);
                    Fx2D.Play("fx_burst", at, 2.6f, new Color(.6f, 1f, .5f, .8f), order: 62);
                    break;
                case "fracture":
                    Sfx2D.PlayAt("collapse", at, .8f);
                    Fx2D.Play("fx_blast", at, 2.2f, new Color(.9f, .78f, .8f, .8f), life: .55f, grow: 1.5f, order: 62);
                    BossVfx2D.Debris(at, 0, 10);
                    break;
                case "cyst":
                    Sfx2D.PlayAt("membrane", at, .9f, 1.2f);
                    Fx2D.Play("fx_splash", at, 1.8f, new Color(.55f, 1f, 1f, .9f), order: 62);
                    break;
                case "anchor":
                    Sfx2D.PlayAt("energy.surge", at);
                    Fx2D.Play("fx_wave", at, 3.4f, new Color(.45f, 1f, 1f, .9f), speed: 1.1f, order: 62);
                    break;
                case "veil":
                    Sfx2D.PlayAt("membrane", at);
                    Fx2D.Play("fx_splash", at, 1.6f, new Color(.6f, 1f, .55f, .85f), order: 62);
                    break;
            }
        }

        private void Update()
        {
            hintCooldown -= Time.deltaTime;
            if (dissolve < 0f || visual == null) return;
            dissolve += Time.deltaTime / .6f;
            var c = visual.color;
            c.a = 1f - dissolve;
            visual.color = c;
            visual.transform.localScale = new Vector3(visual.transform.localScale.x * (1f - Time.deltaTime * .8f), visual.transform.localScale.y, 1f);
            if (dissolve >= 1f) { visual.enabled = false; dissolve = -1f; }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (wall == null || !wall.enabled) return;
            var director = GameplayDirector2D.Instance;
            if (director == null || !director.IsActiveProtagonist(collision.collider)) return;
            // Infiltración: only Cero, and only once awake, dissolves into green filaments and passes the veil
            if (Kind == "dense" && director.Active == director.Cero && GameSession.IsPowerUnlocked(PowerIds.CeroInfiltration))
            {
                WorldArt2D.Flash("ring_green", director.Cero.transform.position + Vector3.up * .8f, new Color(.6f, 1f, .7f, .95f), 2.4f, .4f);
                Open(true);
                director.ShowMessage("Cero se disuelve en filamentos verdes y atraviesa el velo.", 2.6f);
                return;
            }
            if (hintCooldown > 0f) return;
            hintCooldown = 6f;
            // a twin sphincter tells what is still missing, or — once both tasks are done — that it only waits for the pair
            string text = Kind == "sync" ? SyncTouchText()
                : !string.IsNullOrEmpty(hint) ? hint
                : Kind == "veil" ? (director.Active == director.Cero && !director.CeroArmed
                    ? "Un velo de zarcillos firmes. Una hoja podría cortarlo."
                    : "Un velo de zarcillos: córtalo con la espada.")
                : Kind == "dense" ? (GameSession.IsPowerUnlocked(PowerIds.CeroInfiltration)
                    ? "Un velo infectado: solo Cero puede infiltrarse en él."
                    : "Una membrana densa y porosa. Todavía no puedes atravesarla.")
                : Kind == "cyst" && GameSession.IsPowerUnlocked(PowerIds.KaelPurifyingCut)
                    ? "Costra infectada: Kael puede limpiarla con el Corte purificador (2 · Q)."
                : Kind == "fragile" ? (GameSession.IsPowerUnlocked(PowerIds.CeroRupture)
                    ? "Tejido frágil y tenso: la Ruptura orgánica de Cero lo abriría (3)."
                    : "Un tejido frágil, tenso como una ampolla. Algo dentro de Cero responde a él.")
                : Kind == "fracture" ? (GameSession.IsPowerUnlocked(PowerIds.KaelContainmentImpact)
                    ? "Una placa agrietada: el Impacto de contención de Kael la quebraría (3)."
                    : "Una placa del suelo agrietada. Haría falta un golpe muy firme desde arriba.")
                : Kind == "anchor" ? (GameSession.IsPowerUnlocked(PowerIds.KaelContainmentImpact)
                    ? "Un anclaje de contención dormido: despiértalo con el Impacto de Kael (3)."
                    : "Un anclaje antiguo de contención. No responde a la espada.")
                : Kind == "sync" ? (GameSession.HasFlag(Synchrony2D.UnlockFlag)
                    ? "Un esfínter que late a dos ritmos: sincronizaos a su lado (F / LB)."
                    : "Un esfínter que late a dos ritmos, como si esperara a dos.")
                : "Un quiste calcificado. Hace falta un corte más profundo.";
            director.ShowMessage(text, 3f);
        }

        private string SyncTouchText()
        {
            if (!GameSession.HasFlag(Synchrony2D.UnlockFlag)) return "Un esfínter que late a dos ritmos, como si esperara a dos.";
            if (!AllRequirementsMet()) return MissingRequirementsText();
            return "El esfínter gemelo late con fuerza: juntos a su lado, sincronizaos (F / LB) para abrirlo.";
        }
    }

    /// <summary>Membrane platform that contracts and relaxes: solid, warning flicker, retracted.</summary>
    public sealed class PulseMembrane2D : MonoBehaviour
    {
        private Collider2D solid;
        private SpriteRenderer[] renderers;
        private OrganicSurface2D surface;
        private float on, off, phase;
        public bool IsSolid => solid != null && solid.enabled;

        public static PulseMembrane2D Create(GeoPulse2D def, Transform root)
        {
            var go = LevelGeometry2D.Platform(def.x0, def.x1, def.top, root, "Pulsing membrane", SurfaceKind2D.Membrane, true);
            var pulse = go.AddComponent<PulseMembrane2D>();
            pulse.solid = go.GetComponent<Collider2D>();
            pulse.renderers = go.GetComponentsInChildren<SpriteRenderer>();
            pulse.surface = go.GetComponentInChildren<OrganicSurface2D>();
            pulse.on = Mathf.Max(.5f, def.on);
            pulse.off = Mathf.Max(.3f, def.off);
            pulse.phase = def.phase;
            return pulse;
        }

        private void Update()
        {
            float cycle = on + off;
            float t = Mathf.Repeat(Time.time + phase, cycle);
            bool solidNow = t < on;
            bool warning = solidNow && t > on - .7f;
            if (solid.enabled != solidNow) solid.enabled = solidNow;
            float alpha = solidNow ? (warning ? .55f + .45f * Mathf.Abs(Mathf.Sin(Time.time * 18f)) : 1f) : .14f;
            Color tint = solidNow ? (warning ? new Color(1f, .7f, .75f, alpha) : new Color(1f, 1f, 1f, alpha)) : new Color(1f, .6f, .7f, alpha);
            foreach (var r in renderers) if (r != null) r.color = tint;
            if (surface != null) surface.SetTint(tint);
            transform.localScale = new Vector3(1f, solidNow ? 1f : .6f, 1f);
        }
    }
}
