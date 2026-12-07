using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    public enum DiseasedRootState2D { Dormant, Warn, Erupt, Hold, Retract, Rest, Disabled }

    /// <summary>
    /// EN-A2-04 · Raíz Enferma (guion Acto II §6): an animated environmental hazard, not a chasing enemy. While the active
    /// protagonist is near, it warns (the green bud swells and the floor is marked), erupts in its marked lane, holds,
    /// retracts and rests. A sword cut during the hold makes it retract early; Kael's Corte purificador disables it for
    /// good (persistent flag). Body (2026-12-06): the articulated <see cref="DiseasedRootRig2D"/> from Codex's Act II
    /// package; the earlier «Tentáculo Vivo» (cut from 09_docs/Acto_2/ACTO2_Referencia_Bestiario.png) stays as the fallback.
    /// </summary>
    public sealed class DiseasedRoot2D : MonoBehaviour, ISwordCuttable2D
    {
        public const float WarnSeconds = .9f, RiseSeconds = .14f, HoldSeconds = .7f, RetractSeconds = .35f, RestSeconds = 1.6f;
        public const float Reach = 2.6f, LaneWidth = 1.1f, WakeDistance = 4.2f;

        public string Id { get; private set; }
        public DiseasedRootState2D State { get; private set; } = DiseasedRootState2D.Dormant;
        public bool Disabled => State == DiseasedRootState2D.Disabled;

        private Transform stalk;
        private SpriteRenderer stalkArt, bud, marker;
        private float stateTime, extension;
        private bool hitDone;
        private int facing = 1;
        private DiseasedRootRig2D rig;

        /// <summary>The articulated body, or null when its art is missing (the old tentacle sprite is shown instead).</summary>
        public DiseasedRootRig2D Rig => rig;

        public static DiseasedRoot2D Create(string id, Vector2 floorPoint, int facing)
        {
            var go = new GameObject($"Raíz Enferma [{id}]");
            go.transform.position = floorPoint;
            var root = go.AddComponent<DiseasedRoot2D>();
            root.Id = id;
            root.facing = facing < 0 ? -1 : 1;
            var s = new GameObject("Stalk");
            s.transform.SetParent(go.transform, false);
            root.stalk = s.transform;
            root.stalkArt = s.AddComponent<SpriteRenderer>();
            var tex = Resources.Load<Texture2D>("Enemies/act2/tentacle");
            var normal = Resources.Load<Texture2D>("Enemies/act2/tentacle_n");
            var secondary = normal != null
                ? new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } }
                : System.Array.Empty<SecondarySpriteTexture>();
            root.stalkArt.sprite = tex != null
                ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.45f, .02f), tex.height / Reach, 0, SpriteMeshType.FullRect, Vector4.zero, false, secondary)
                : WorldArt2D.Get("glow_soft");
            root.stalkArt.flipX = root.facing < 0;
            root.stalkArt.sortingOrder = 7;
            root.bud = WorldArt2D.CreateSprite("glow_soft", go.transform, new Vector3(0f, .25f, 0f), .8f, new Color(.62f, 1f, .35f, .7f), 8);
            root.marker = WorldArt2D.CreateSprite("glow_soft", go.transform, new Vector3(0f, .1f, 0f), .45f, new Color(.7f, 1f, .4f, 0f), 6);
            root.marker.transform.localScale = new Vector3(LaneWidth * 2.2f, .5f, 1f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(LaneWidth, Reach);
            col.offset = new Vector2(0f, Reach * .5f);
            root.rig = DiseasedRootRig2D.Create(go.transform, root.facing, Reach, root.stalkArt.sharedMaterial, root.stalkArt.sortingOrder);
            if (root.rig != null) root.stalkArt.enabled = false;
            if (GameSession.HasFlag(id)) root.Disable(false);
            else root.SetExtension(.18f);
            return root;
        }

        private void SetExtension(float e)
        {
            extension = e;
            stalk.localScale = new Vector3(1f, Mathf.Max(.05f, e), 1f);
        }

        private void Enter(DiseasedRootState2D s)
        {
            State = s;
            stateTime = 0f;
            if (s == DiseasedRootState2D.Erupt) hitDone = false;
        }

        public void OnSwordCut(MeleeAttack2D attacker, Vector2 direction)
        {
            if (State != DiseasedRootState2D.Hold && State != DiseasedRootState2D.Erupt) return;
            BossVfx2D.Sparks((Vector2)transform.position + Vector2.up * extension * Reach * .6f, new Color(.8f, 1f, .5f, .9f), 6);
            rig?.Flash();
            Enter(DiseasedRootState2D.Retract);
        }

        /// <summary>Kael's Corte purificador: roots within range wither for good.</summary>
        public static bool PurifyAll(Vector2 origin, float range)
        {
            bool any = false;
            foreach (var r in FindObjectsByType<DiseasedRoot2D>())
            {
                if (r.Disabled) continue;
                Vector2 p = r.transform.position;
                float dx = Mathf.Abs(origin.x - p.x), dy = origin.y - p.y;
                if (dx > range + LaneWidth * .5f || dy < -1f || dy > Reach + 1f) continue;
                r.Disable(true);
                any = true;
            }
            return any;
        }

        private void Disable(bool announce)
        {
            Enter(DiseasedRootState2D.Disabled);
            GameSession.SetFlag(Id);
            SetExtension(.12f);
            stalkArt.color = new Color(.5f, .45f, .5f, .85f);
            bud.color = new Color(.45f, .5f, .45f, .25f);
            marker.color = new Color(0f, 0f, 0f, 0f);
            if (rig != null)
            {
                rig.Wither(extension);
                bud.transform.position = rig.BudPosition;
            }
            if (!announce) return;
            BossVfx2D.Ring((Vector2)transform.position + Vector2.up * .6f, new Color(.55f, 1f, 1f, .9f), 2.4f, .45f, true);
            GameplayDirector2D.Instance?.ShowMessage("El corte purificador seca la raíz enferma.", 2.6f);
        }

        private void Update()
        {
            if (State == DiseasedRootState2D.Disabled) return;
            float dt = Time.deltaTime;
            stateTime += dt;
            var director = GameplayDirector2D.Instance;
            var active = director != null ? director.Active : null;
            bool near = active != null && Vector2.Distance(active.transform.position, transform.position) < WakeDistance;
            float pulse = .5f + .5f * Mathf.Sin(Time.time * 3f + transform.position.x);
            switch (State)
            {
                case DiseasedRootState2D.Dormant:
                    SetExtension(.18f + .03f * pulse);
                    bud.color = new Color(.62f, 1f, .35f, .35f + .2f * pulse);
                    if (near) Enter(DiseasedRootState2D.Warn);
                    break;
                case DiseasedRootState2D.Warn:
                {
                    float u = stateTime / WarnSeconds;
                    SetExtension(.18f + .06f * Mathf.Sin(stateTime * 40f) * u);
                    bud.color = new Color(.7f, 1f, .35f, .5f + .5f * u);
                    bud.transform.localScale = Vector3.one * (.8f + .6f * u) / Mathf.Max(.01f, bud.sprite.bounds.size.y);
                    marker.color = new Color(.7f, 1f, .4f, .75f * Mathf.Clamp01(u * 2f) * (.6f + .4f * Mathf.Sin(stateTime * (12f + 16f * u))));
                    if (stateTime >= WarnSeconds) { Enter(DiseasedRootState2D.Erupt); BossVfx2D.Debris(transform.position, 0, 6); }
                    break;
                }
                case DiseasedRootState2D.Erupt:
                    SetExtension(Mathf.Lerp(.2f, 1f, stateTime / RiseSeconds));
                    TryHurt(active);
                    if (stateTime >= RiseSeconds) Enter(DiseasedRootState2D.Hold);
                    break;
                case DiseasedRootState2D.Hold:
                    SetExtension(1f + .03f * Mathf.Sin(stateTime * 18f));
                    TryHurt(active);
                    if (stateTime >= HoldSeconds) Enter(DiseasedRootState2D.Retract);
                    break;
                case DiseasedRootState2D.Retract:
                    SetExtension(Mathf.Lerp(1f, .18f, stateTime / RetractSeconds));
                    marker.color = new Color(.7f, 1f, .4f, 0f);
                    if (stateTime >= RetractSeconds) Enter(DiseasedRootState2D.Rest);
                    break;
                case DiseasedRootState2D.Rest:
                    bud.color = new Color(.62f, 1f, .35f, .3f);
                    bud.transform.localScale = Vector3.one * .8f / Mathf.Max(.01f, bud.sprite.bounds.size.y);
                    if (stateTime >= RestSeconds) Enter(near ? DiseasedRootState2D.Warn : DiseasedRootState2D.Dormant);
                    break;
            }
            if (rig != null)
            {
                rig.Drive(dt, State, stateTime, extension);
                bud.transform.position = rig.BudPosition;   // the warning glow on the bud itself
                // up there it stays moderate (it was sized to glow at the floor)
                float cap = .9f / Mathf.Max(.01f, bud.sprite.bounds.size.y);
                if (bud.transform.localScale.x > cap) bud.transform.localScale = Vector3.one * cap;
            }
        }

        private void TryHurt(Characters.CharacterMotor2D active)
        {
            if (hitDone || active == null) return;
            Vector2 feet = active.transform.position;
            var body = Rect.MinMaxRect(feet.x - .32f, feet.y, feet.x + .32f, feet.y + 1.75f);
            Vector2 p = transform.position;
            var lane = Rect.MinMaxRect(p.x - LaneWidth * .5f, p.y, p.x + LaneWidth * .5f, p.y + Reach * extension);
            if (!body.Overlaps(lane) || !active.TryGetComponent(out CombatHealth2D h)) return;
            if (h.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(Mathf.Sign(feet.x - p.x + .01f) * 3f, 4f), this)) hitDone = true;
        }
    }
}
