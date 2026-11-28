using System.Collections;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// A platform that gives way (Acto IV). Two uses: a fragile branch that cracks under the active protagonist and grows
    /// back after a few seconds (never a softlock), or a floor piece owned by a <see cref="CollapseChase2D"/> that warns
    /// (shakes, flushes, hisses) before the collapse front swallows it and is restored when the chase restarts.
    /// Owner = the part of the id before '/' (e.g. "act4.chase.green/03"); no '/' = a fragile branch.
    /// </summary>
    public sealed class Crumble2D : MonoBehaviour
    {
        private static readonly Dictionary<string, List<Crumble2D>> owned = new Dictionary<string, List<Crumble2D>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => owned.Clear();

        public enum State { Solid, Warning, Fallen }

        private Collider2D solid;
        private SpriteRenderer[] sprites;
        private OrganicSurface2D surface;
        private Vector3 home;
        private float x0, x1, top, timer;
        private bool fragile;
        public State Current { get; private set; } = State.Solid;
        public float X0 => x0;
        public float X1 => x1;
        public float Top => top;
        public bool IsSolid => solid != null && solid.enabled;

        private const float FragileWarn = .75f, FragileRegrow = 3.2f;

        public static Crumble2D Create(string id, float x0, float x1, float top, string art, float artTop) => Create(id, x0, x1, top, art, artTop, false);

        /// <param name="solid">a slab that blocks from every side (a ceiling that will give way), not a one-way platform</param>
        public static Crumble2D Create(string id, float x0, float x1, float top, string art, float artTop, bool solid)
        {
            GameObject go;
            if (!string.IsNullOrEmpty(art) && VillagePiece2D.Exists(art))
                go = LevelGeometry2D.ArtPlatform(new GeoPlatform2D { x0 = x0, x1 = x1, top = top, art = art, artTop = artTop, artScale = 1f }, null);
            else
                go = LevelGeometry2D.Platform(x0, x1, top, null, "Crumbling tissue", SurfaceKind2D.Membrane, false);
            go.name = $"Crumble [{id}]";
            var c = go.AddComponent<Crumble2D>();
            c.solid = go.GetComponent<Collider2D>();
            if (solid)
            {
                if (go.TryGetComponent(out PlatformEffector2D eff)) Destroy(eff);
                if (c.solid != null) c.solid.usedByEffector = false;
            }
            c.sprites = go.GetComponentsInChildren<SpriteRenderer>();
            c.surface = go.GetComponentInChildren<OrganicSurface2D>();
            c.home = go.transform.position;
            c.x0 = Mathf.Min(x0, x1); c.x1 = Mathf.Max(x0, x1); c.top = top;
            int slash = string.IsNullOrEmpty(id) ? -1 : id.IndexOf('/');
            c.fragile = slash < 0;
            if (!c.fragile)
            {
                string owner = id.Substring(0, slash);
                if (!owned.TryGetValue(owner, out var list)) owned[owner] = list = new List<Crumble2D>();
                list.Add(c);
            }
            else c.Tint(new Color(.86f, 1f, .78f, 1f));   // a fragile branch reads paler, greener
            return c;
        }

        public static List<Crumble2D> OwnedBy(string owner)
        {
            if (!owned.TryGetValue(owner, out var list)) return new List<Crumble2D>();
            list.RemoveAll(c => c == null);
            return list;
        }

        private void Tint(Color c)
        {
            if (sprites != null) foreach (var r in sprites) if (r != null) r.color = c;
            if (surface != null) surface.SetTint(c);
        }

        /// <summary>Starts the warning; it falls after <paramref name="seconds"/>.</summary>
        public void Warn(float seconds)
        {
            if (Current != State.Solid) return;
            Current = State.Warning;
            timer = seconds;
            BossAudio2D.Play(BossCue2D.Hiss);
        }

        public void FallNow()
        {
            if (Current == State.Fallen) return;
            Current = State.Fallen;
            timer = fragile ? FragileRegrow : 0f;
            if (solid != null) solid.enabled = false;
            BossAudio2D.Play(BossCue2D.WallImpact);
            WorldArt2D.Flash("ring_green", new Vector3((x0 + x1) * .5f, top, 0f), new Color(.7f, 1f, .6f, .8f), 1.8f, .35f);
            // the tissue gives way: dust and a spray of fragments where it broke (skipped off screen)
            Vector2 mid = new Vector2((x0 + x1) * .5f, top);
            Fx2D.Play("fx_puff", mid + Vector2.left * .5f, .8f, new Color(.86f, .7f, .74f, .5f), life: .6f, grow: 1.8f, order: 0, drift: new Vector2(-.6f, -.4f));
            Fx2D.Play("fx_puff", mid + Vector2.right * .5f, .8f, new Color(.86f, .7f, .74f, .5f), life: .6f, grow: 1.8f, order: 0, drift: new Vector2(.6f, -.4f));
            Fx2D.Play("fx_splash", mid, 1.2f, new Color(1f, .7f, .76f, .7f), rotation: 180f, order: 0);
        }

        public void Restore()
        {
            Current = State.Solid;
            timer = 0f;
            transform.position = home;
            transform.rotation = Quaternion.identity;
            if (solid != null) solid.enabled = true;
            Tint(fragile ? new Color(.86f, 1f, .78f, 1f) : Color.white);
        }

        private void Update()
        {
            switch (Current)
            {
                case State.Solid:
                    if (fragile && ViewCull2D.InView(transform.position, 4f) && ActiveStandsOn()) Warn(FragileWarn);
                    break;
                case State.Warning:
                    timer -= Time.deltaTime;
                    // shake and flush: readable before it gives way
                    float k = Mathf.Abs(Mathf.Sin(Time.time * 22f));
                    transform.position = home + new Vector3(Random.Range(-.04f, .04f), Random.Range(-.03f, .02f), 0f);
                    Tint(Color.Lerp(Color.white, new Color(.75f, 1f, .45f, 1f), .4f + .6f * k));
                    if (timer <= 0f) FallNow();
                    break;
                case State.Fallen:
                    // sinks and fades; a fragile branch grows back
                    transform.position = Vector3.MoveTowards(transform.position, home + Vector3.down * 3f, 6f * Time.deltaTime);
                    transform.rotation = Quaternion.Euler(0f, 0f, Mathf.MoveTowards(transform.eulerAngles.z > 180f ? transform.eulerAngles.z - 360f : transform.eulerAngles.z, (home.x % 2f > 1f ? 1f : -1f) * 14f, 40f * Time.deltaTime));
                    Tint(new Color(1f, .8f, .8f, Mathf.MoveTowards(sprites != null && sprites.Length > 0 && sprites[0] != null ? sprites[0].color.a : 0f, 0f, 2f * Time.deltaTime)));
                    if (fragile)
                    {
                        timer -= Time.deltaTime;
                        if (timer <= 0f && !ActiveInside()) Restore();
                    }
                    break;
            }
        }

        private bool ActiveStandsOn()
        {
            var d = GameplayDirector2D.Instance;
            var a = d != null ? d.Active : null;
            if (a == null || !a.IsGrounded) return false;
            Vector2 p = a.transform.position;
            return p.x > x0 - .3f && p.x < x1 + .3f && Mathf.Abs(p.y - top) < .35f;
        }

        private bool ActiveInside()
        {
            var a = GameplayDirector2D.Instance != null ? GameplayDirector2D.Instance.Active : null;
            if (a == null) return false;
            Vector2 p = a.transform.position;
            return p.x > x0 - .5f && p.x < x1 + .5f && p.y > top - 2.2f && p.y < top + .3f;
        }
    }

    /// <summary>
    /// Acto IV · a chase by organic collapse (guion IV-C05 / IV-K05). The front advances behind the protagonist along an axis
    /// (right, left, up or down) at a legible speed; the floor pieces it owns warn before it reaches them. Touching the front
    /// (or falling below the section) costs one point of health and returns to the last checkpoint inside the section; the
    /// section restarts from there with the same lead every time, the pieces ahead stand again and the energy is restored
    /// (no mandatory power can be lacking). A long escape is a chain of sections sharing a <c>group</c>: each one starts
    /// when its trigger is reached (the camera first shows the next way out), only the last one saves the post-chase respawn
    /// and seals the way behind. Nothing advances while the game is paused or a scene holds the controls.
    /// </summary>
    public sealed class CollapseChase2D : MonoBehaviour
    {
        public enum Phase { Dormant, Intro, Running, Done }

        private string id, group;
        private Vector2 dir = Vector2.right;              // the way the escape runs (axis-aligned)
        private float spanMin, spanMax;                   // world extent across the axis (y for horizontal, x for vertical)
        private float startProgress, finishProgress, frontStart, speed, killY;
        private Vector2 triggerPoint, finishPoint;
        private float zoom, lead = 7f;
        private bool final = true, chained;
        private DialogueLine2D[] lines;
        private Color tone;
        private Transform front;
        private Light2D frontLight;
        private readonly List<GreenFracture2D> edge = new List<GreenFracture2D>();
        private float frontP, grace, rumble, debris;
        private GameplayDirector2D director;
        private GameObject seal;

        public const float Lead = 7f;               // the default distance behind the restart point
        public const float WarnDistance = 4.6f;     // a piece warns this far ahead of the front
        public const float MaxGap = 13f;            // the front never trails further than this (keeps the pressure honest)
        public Phase Current { get; private set; } = Phase.Dormant;
        /// <summary>The front's position along the axis (for a chase to the right: its x).</summary>
        public float FrontX => frontP;
        public float Front => frontP;
        public float Speed => speed;
        public float LeadDistance => lead;
        public string Id => id;
        public string Group => group;
        public Vector2 Direction => dir;
        public bool IsFinal => final;
        public Vector2 FinishPoint => finishPoint;
        public int Hits { get; private set; }

        // Active sections, registered on enable: hazards ask every frame whether their section runs, and a scene-wide
        // FindObjectsByType per hazard per frame (dozens of hazards) slowed every frame of the whole game.
        private static readonly List<CollapseChase2D> active = new List<CollapseChase2D>();

        private void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        private void OnDisable() => active.Remove(this);

        public static CollapseChase2D Find(string chaseId)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var c = active[i];
                if (c == null) { active.RemoveAt(i); continue; }
                if (c.id == chaseId) return c;
            }
            return null;
        }

        public static List<CollapseChase2D> InGroup(string groupId)
        {
            var list = new List<CollapseChase2D>();
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var c = active[i];
                if (c == null) { active.RemoveAt(i); continue; }
                if (c.group == groupId) list.Add(c);
            }
            list.Reverse();   // creation order, as the scene search returned it
            return list;
        }

        /// <summary>Whether a section of the group is being revealed or run (the music of the escape follows it).</summary>
        public static bool AnyRunning(string groupId)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var c = active[i];
                if (c == null) { active.RemoveAt(i); continue; }
                if (c.group == groupId && (c.Current == Phase.Running || c.Current == Phase.Intro)) return true;
            }
            return false;
        }

        public float ProgressOf(Vector2 p) => Vector2.Dot(p, dir);

        /// <param name="style">"green" (Cero) or "cyan" (Kael): the colour of the collapse.</param>
        public static CollapseChase2D Create(string id, float x0, float x1, float floor, float frontStart, float finishFloor, float speed, string style, DialogueLine2D[] lines)
        {
            // the single horizontal chase (route of Kael): a group of one section
            var c = CreateSection(id, id, new Vector2(x0 + 1f, floor + 2f), new Vector2(2f, 4f), Vector2.right,
                Mathf.Min(floor, finishFloor) - 12f, Mathf.Max(floor, finishFloor) + 14f, new Vector2(frontStart, floor), new Vector2(x1, finishFloor),
                speed > 0f ? speed : 3.4f, style, lines, true, false, Mathf.Min(floor, finishFloor) - 12f, 0f, Lead);
            c.startProgress = x0;
            return c;
        }

        /// <summary>One section of an escape (see the class summary). <paramref name="killBelow"/>: a fall below it is a hit.</summary>
        public static CollapseChase2D CreateSection(string id, string group, Vector2 trigger, Vector2 triggerSize, Vector2 direction,
            float spanMin, float spanMax, Vector2 frontStartPoint, Vector2 finish, float speed, string style, DialogueLine2D[] lines,
            bool final, bool chained, float killBelow, float zoom, float lead)
        {
            var go = new GameObject($"Collapse chase [{id}]");
            go.transform.position = trigger;
            var c = go.AddComponent<CollapseChase2D>();
            c.id = id;
            c.group = string.IsNullOrEmpty(group) ? id : group;
            c.dir = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y) ? new Vector2(Mathf.Sign(direction.x == 0f ? 1f : direction.x), 0f)
                                                                     : new Vector2(0f, Mathf.Sign(direction.y));
            c.spanMin = Mathf.Min(spanMin, spanMax); c.spanMax = Mathf.Max(spanMin, spanMax);
            c.triggerPoint = trigger;
            c.frontStart = c.ProgressOf(frontStartPoint);
            c.startProgress = c.ProgressOf(trigger);
            c.finishPoint = finish;
            c.finishProgress = c.ProgressOf(finish);
            c.speed = speed > 0f ? speed : 3.4f;
            c.lines = lines;
            c.final = final;
            c.chained = chained;
            c.killY = killBelow;
            c.zoom = zoom;
            c.lead = lead > 0f ? lead : Lead;
            c.tone = style == "cyan" ? new Color(.39f, .87f, .84f) : new Color(.45f, 1f, .4f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = triggerSize.x > 0f && triggerSize.y > 0f ? triggerSize : new Vector2(2f, 4f);
            return c;
        }

        private void Start()
        {
            director = GameplayDirector2D.Instance;
            if (director != null) director.PlayerRespawned += OnRespawned;
            if (GameSession.HasFlag(group)) Collapsed();
        }

        private void OnDestroy()
        {
            if (director != null) director.PlayerRespawned -= OnRespawned;
            if (Current == Phase.Running) SetLookahead(false);
        }

        private void OnTriggerEnter2D(Collider2D other) => TryBegin(other);
        private void OnTriggerStay2D(Collider2D other) => TryBegin(other);

        private void TryBegin(Collider2D other)
        {
            if (Current != Phase.Dormant || director == null || GameSession.HasFlag(group) || !director.IsActiveProtagonist(other) || director.IsLocked) return;
            // a section behind the player (already crossed) never wakes again
            if (director.Active != null && ProgressOf(director.Active.transform.position) >= finishProgress) return;
            // the section before still running: it hands over (one front at a time)
            foreach (var other2 in InGroup(group)) if (other2 != this && other2.Current == Phase.Running) other2.HandOver();
            StartCoroutine(chained ? Peek() : Intro());
        }

        // ------------------------------------------------------------------ intro: the conduit breaks behind
        private IEnumerator Intro()
        {
            Current = Phase.Intro;
            BuildFront();
            frontP = frontStart;
            PlaceFront();
            director.Lock("chase-intro", true);
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            // a chamber that seemed stable: one heartbeat, then one too many
            if (front != null) front.gameObject.SetActive(false);
            Vector2 here = director.Active != null ? (Vector2)director.Active.transform.position : triggerPoint;
            // lines with directions are a scene (CinematicScript2D); a "#reveal" line splits it: before the collapse shows, after
            DialogueLine2D[] before = null, after = lines;
            bool scripted = false;
            if (lines != null)
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i] != null && !string.IsNullOrEmpty(lines[i].speaker) && lines[i].speaker.StartsWith("#")) scripted = true;
                    if (lines[i] != null && lines[i].speaker == "#reveal")
                    {
                        before = new DialogueLine2D[i];
                        System.Array.Copy(lines, before, i);
                        after = new DialogueLine2D[lines.Length - i - 1];
                        System.Array.Copy(lines, i + 1, after, 0, after.Length);
                    }
                }
            if (scripted) CinematicScript2D.ResetSkip();
            if (before != null && before.Length > 0) yield return CinematicScript2D.Run(before);
            BossAudio2D.Play(BossCue2D.Heartbeat);
            BossCamera2D.Shake(.06f, .4f);
            yield return new WaitForSeconds(.9f);
            BossAudio2D.Play(BossCue2D.Heartbeat);
            BossCamera2D.Shake(.14f, .6f);
            for (int i = 0; i < 7; i++)
            {
                var crack = GreenFracture2D.Create(transform, here + new Vector2(Random.Range(-7f, 5f), Random.Range(0f, 8f)), Random.Range(0f, 360f),
                                                   Random.Range(1.4f, 3.2f), Random.Range(0f, .5f), new Color(.85f, 1f, .75f, 1f), new Color(tone.r, tone.g, tone.b, .4f), 4, .8f);
                StartCoroutine(GrowCrack(crack));
            }
            yield return new WaitForSeconds(.8f);
            Vector2 look = PointAt(frontStart + 4f);
            if (cam != null) { cam.OverrideSmoothTime = .6f; cam.OverridePosition = new Vector3(look.x, look.y + 2.5f, 0f); }
            if (zoom > 0f) BossCamera2D.Frame(zoom + 2.4f, 2.6f);   // the magnitude of the disaster
            if (front != null) front.gameObject.SetActive(true);
            BossCamera2D.Shake(.24f, 1.3f);
            BossAudio2D.Play(BossCue2D.Roar);
            for (int i = 0; i < 16; i++) SpawnDebris();
            yield return new WaitForSeconds(1.5f);
            if (cam != null) cam.OverridePosition = null;
            if (scripted) { if (after != null && after.Length > 0) yield return CinematicScript2D.Run(after); }
            else
            {
                bool done = lines == null || lines.Length == 0;
                if (!done) director.PlayDialogue(lines, () => done = true);
                while (!done) yield return null;
            }
            director.Unlock("chase-intro");
            Restart(false);
        }

        private static IEnumerator GrowCrack(GreenFracture2D crack)
        {
            for (float t = 0f; t < 1f && crack != null; t += Time.deltaTime * 1.6f) { crack.Grow(t); yield return null; }
            if (crack != null) crack.Grow(1f);
        }

        /// <summary>A chained section: the camera glances at the next way out, then the front comes.</summary>
        private IEnumerator Peek()
        {
            Current = Phase.Intro;
            BuildFront();
            frontP = frontStart;
            PlaceFront();
            Restart(false);
            grace = 1.6f;
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam != null && director.Active != null)
            {
                Vector2 a = director.Active.transform.position;
                Vector2 ahead = a + dir * 5.5f + Vector2.up * 1.2f;
                cam.OverrideSmoothTime = .35f;
                cam.OverridePosition = new Vector3(ahead.x, ahead.y, 0f);
                BossCamera2D.Shake(.12f, .5f);
                BossAudio2D.Play(BossCue2D.Growl);
                yield return new WaitForSeconds(.9f);
                if (cam.OverridePosition.HasValue) cam.OverridePosition = null;
            }
        }

        /// <summary>The next section took over: this front stops where it is and the way behind collapses.</summary>
        public void HandOver()
        {
            if (Current != Phase.Running) return;
            Current = Phase.Done;
            StartCoroutine(CloseBehind(false));
        }

        // ------------------------------------------------------------------ running
        private void Update()
        {
            if (Current != Phase.Running || director == null) return;
            var active = director.Active;
            if (active == null) return;
            if (director.IsDeathSequence) return;
            if (director.IsLocked) { PlaceFront(); return; }
            float ap = ProgressOf(active.transform.position);
            if (grace > 0f) grace -= Time.deltaTime;
            else
            {
                float v = speed * (ap - frontP > MaxGap ? 1.8f : 1f);
                frontP += v * Time.deltaTime;
            }
            PlaceFront();
            foreach (var piece in Crumble2D.OwnedBy(id))
            {
                if (piece.Current != Crumble2D.State.Solid) continue;
                float pp = PieceProgress(piece);
                if (frontP >= pp - WarnDistance) piece.Warn(Mathf.Max(.25f, (pp - .4f - frontP) / speed));
            }
            rumble -= Time.deltaTime;
            if (rumble <= 0f)
            {
                rumble = 1.2f;
                BossAudio2D.Play(BossCue2D.Growl);
                BossCamera2D.Shake(.05f, .3f);    // moderate: image and controls first
            }
            debris -= Time.deltaTime;
            if (debris <= 0f) { debris = .2f; SpawnDebris(); }

            if (ap >= finishProgress) { Complete(); return; }
            if (ap < frontP + .3f || (killY != 0f && active.transform.position.y < killY)) Hit(active);
        }

        private float PieceProgress(Crumble2D piece)
        {
            float a = ProgressOf(new Vector2(piece.X0, piece.Top)), b = ProgressOf(new Vector2(piece.X1, piece.Top));
            return Mathf.Min(a, b);
        }

        private void Hit(CharacterMotor2D active)
        {
            Hits++;
            Debug.Log($"[Collapse] {id}: hit at {active.transform.position} (progress {ProgressOf(active.transform.position):0.0}, front {frontP:0.0}, kill {killY:0.0})");
            var health = director.HealthOf(active);
            BossAudio2D.Play(BossCue2D.Impact);
            if (health != null)
            {
                health.ApplyDamage(1, CombatTeam2D.Hostile, Vector2.zero, this);
                if (health.IsDead) { Current = Phase.Running; grace = 99f; return; }   // the death flow respawns; OnRespawned restarts
            }
            active.TryWarpTo(RestartPoint() + Vector2.up * .1f);
            director.ShowMessage("El derrumbe te alcanza. Vuelves al último pulso firme.", 2.4f);
            Restart(true);
        }

        private void OnRespawned()
        {
            if (Current == Phase.Running || Current == Phase.Intro) Restart(true);
        }

        /// <summary>The last checkpoint inside this section, or its trigger.</summary>
        public Vector2 RestartPoint()
        {
            var cp = GameSession.RetryCheckpoint;
            if (cp.valid && InSection(cp.position)) return cp.position;
            return triggerPoint;
        }

        private bool InSection(Vector2 p)
        {
            float pr = ProgressOf(p);
            float across = dir.x != 0f ? p.y : p.x;
            return pr >= Mathf.Min(startProgress, frontStart + lead) - 6f && pr < finishProgress && across > spanMin - 2f && across < spanMax + 2f;
        }

        /// <summary>Same lead every time: the restart point minus the lead; the pieces ahead stand again; energy restored.</summary>
        public void Restart(bool retry)
        {
            Current = Phase.Running;
            BuildFront();
            frontP = retry ? ProgressOf(RestartPoint()) - lead : frontStart;
            foreach (var piece in Crumble2D.OwnedBy(id)) if (PieceProgress(piece) > frontP + .5f) piece.Restore();
            grace = retry ? 1.2f : .5f;
            rumble = 0f;
            if (retry && GameSession.HasSession) GameSession.RestoreEnergyFull();
            if (zoom > 0f) BossCamera2D.Frame(zoom, 1.8f);
            PlaceFront();
            SetLookahead(true);
        }

        private void Complete()
        {
            Current = Phase.Done;
            if (!final)
            {
                // a section of a longer escape: a breath, then the next one (its own trigger) takes over
                director.SetRetryCheckpoint(id + ".after", finishPoint, false);
                StartCoroutine(CloseBehind(false));
                return;
            }
            GameSession.SetFlag(group);
            director.SnapshotHealthToSave();
            director.SetRetryCheckpoint(group + ".after", finishPoint, false);
            GameSession.SetPersistentRespawn(director.SceneName, group + ".after", finishPoint);
            GameSession.Save(group);
            BossCamera2D.Shake(.3f, .9f);
            BossAudio2D.Play(BossCue2D.WallImpact);
            SetLookahead(false);
            if (zoom > 0f) BossCamera2D.Release();
            foreach (var other in InGroup(group)) if (other != this) other.Collapsed();
            StartCoroutine(CloseBehind(true));
            StartCoroutine(PullBack());
        }

        /// <summary>The last safe point: the camera pulls away and shows the conduit collapsing; the noise dies down.</summary>
        private IEnumerator PullBack()
        {
            BossCamera2D.Frame(11.5f, 3.2f);
            for (int i = 0; i < 4; i++)
            {
                BossCamera2D.Shake(.18f - i * .04f, .5f);
                BossAudio2D.Play(i < 2 ? BossCue2D.WallImpact : BossCue2D.Growl);
                yield return new WaitForSeconds(.7f);
            }
            BossAudio2D.SetCombatMusic(0);
            yield return new WaitForSeconds(.8f);
            BossCamera2D.Release();
        }

        private IEnumerator CloseBehind(bool sealAfter)
        {
            // the front races to the finish line and the way behind falls
            float target = finishProgress - 2.2f;
            while (frontP < target)
            {
                frontP = Mathf.MoveTowards(frontP, target, 16f * Time.deltaTime);
                PlaceFront();
                foreach (var piece in Crumble2D.OwnedBy(id)) if (piece.Current != Crumble2D.State.Fallen && frontP >= PieceProgress(piece)) piece.FallNow();
                yield return null;
            }
            if (sealAfter) Collapsed();
            else
            {
                foreach (var piece in Crumble2D.OwnedBy(id)) piece.FallNow();
                if (front != null) front.gameObject.SetActive(false);
            }
        }

        /// <summary>The finished state (also on load): pieces gone, the last section sealed by the collapse.</summary>
        public void Collapsed()
        {
            Current = Phase.Done;
            foreach (var piece in Crumble2D.OwnedBy(id)) { piece.FallNow(); piece.gameObject.SetActive(false); }
            if (front != null) front.gameObject.SetActive(false);
            if (!final || seal != null) return;
            SetLookahead(false);
            seal = new GameObject("Collapsed corridor (sealed)");
            seal.layer = LevelGeometry2D.GroundLayer;
            Vector2 c = PointAt(finishProgress - 1.6f);
            seal.transform.position = c;
            var box = seal.AddComponent<BoxCollider2D>();
            float span = spanMax - spanMin;
            box.size = dir.x != 0f ? new Vector2(1.2f, span) : new Vector2(span, 1.2f);
            int count = Mathf.Max(3, Mathf.RoundToInt(Mathf.Min(span, 9f) / 1.3f));
            for (int i = 0; i < count; i++)
            {
                float t = (i + .5f) / count;
                Vector2 off = dir.x != 0f ? new Vector2(Random.Range(-.3f, .3f), (t - .5f) * Mathf.Min(span, 9f))
                                          : new Vector2((t - .5f) * Mathf.Min(span, 9f), Random.Range(-.3f, .3f));
                var r = NpcArt2D.Part("Village/act4/pod_cluster", seal.transform, new Vector2(.5f, .5f), off, 100f, 1f, -5);
                if (r != null)
                {
                    r.transform.localScale = Vector3.one * Random.Range(.7f, 1.1f) / Mathf.Max(.1f, r.bounds.size.y);
                    r.color = Color.Lerp(new Color(.55f, .25f, .3f), tone, .25f);
                    r.sortingLayerName = "Environment";
                }
            }
        }

        /// <summary>The world point of the front line at progress <paramref name="p"/>, centred on the span.</summary>
        private Vector2 PointAt(float p)
        {
            float mid = (spanMin + spanMax) * .5f;
            return dir.x != 0f ? new Vector2(p * dir.x, mid) : new Vector2(mid, p * dir.y);
        }

        // ------------------------------------------------------------------ the front (visual)
        private static Sprite wallSprite;
        private const string OverlayLayer = "Characters";

        private static Sprite WallSprite()
        {
            if (wallSprite != null) return wallSprite;
            const int w = 64, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Collapse front" };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + .5f) / w;      // 0 = deep inside the collapse, 1 = the edge
                    float k = Mathf.Clamp01((u - .82f) / .18f);          // opaque body, a short soft edge (the last 1.5 u)
                    k = k * k * (3f - 2f * k);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, .97f * (1f - k)));
                }
            tex.Apply();
            // 8 u wide, 2 u tall, pivot at the edge; a full quad (a tight mesh from a thin gradient can come out empty)
            wallSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(1f, .5f), 8f, 0, SpriteMeshType.FullRect);
            return wallSprite;
        }

        private void BuildFront()
        {
            if (front != null) { front.gameObject.SetActive(true); return; }
            front = new GameObject("Collapse front").transform;
            front.SetParent(transform, false);
            // the front's local +x points along the escape: the collapse body lies behind (local -x)
            front.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            float height = spanMax - spanMin + 4f;
            var wall = new GameObject("Wall").AddComponent<SpriteRenderer>();
            wall.transform.SetParent(front, false);
            wall.sprite = WallSprite();
            wall.sharedMaterial = GreenFracture2D.Unlit();
            wall.color = Color.Lerp(new Color(.09f, .03f, .04f, 1f), new Color(tone.r * .45f, tone.g * .45f, tone.b * .45f, 1f), .3f);
            wall.sortingLayerName = OverlayLayer;                     // above the painted backdrops and the play plane:
            wall.sortingOrder = 200;                                  // the collapse swallows everything
            wall.transform.localScale = new Vector3(1.6f, height * .5f, 1f);
            int n = Mathf.Clamp(Mathf.RoundToInt(height / 4f), 4, 10);
            float rot = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                edge.Add(GreenFracture2D.Create(front, (Vector2)front.position, 90f + rot + Random.Range(-25f, 25f), height / n + .6f, 0f,
                                                new Color(.85f, 1f, .8f, 1f), new Color(tone.r, tone.g, tone.b, .45f), 61, 1.3f));
            }
            foreach (var f in edge) { f.Grow(1f); f.SetSorting(OverlayLayer, 201); }
            var lightGo = new GameObject("Front light");
            lightGo.transform.SetParent(front, false);
            frontLight = WorldPickup2D.AddGlow(lightGo, tone, 7f, 1.1f);
        }

        private void PlaceFront()
        {
            if (front == null) return;
            Vector2 p = PointAt(frontP);
            front.position = new Vector3(p.x, p.y, 0f);
            float height = spanMax - spanMin + 4f;
            // the edge fractures are laid out along the front line (local y), around its centre
            for (int i = 0; i < edge.Count; i++)
                if (edge[i] != null)
                {
                    edge[i].transform.localPosition = new Vector3(Mathf.Sin(Time.time * 3f + i) * .15f, (i + .5f) * height / edge.Count - height * .5f, 0f);
                    edge[i].transform.localRotation = Quaternion.identity;
                }
            if (frontLight != null) frontLight.intensity = 1f + .25f * Mathf.Sin(Time.time * 9f);
        }

        private void SpawnDebris()
        {
            var r = NpcArt2D.Part("Village/act4/pad_e", null, new Vector2(.5f, .5f), Vector2.zero, 100f, 1f, 55);
            if (r == null) return;
            float across = Random.Range(spanMin, spanMax);
            Vector2 at = dir.x != 0f ? new Vector2(frontP * dir.x + Random.Range(-.6f, .4f) * dir.x, Mathf.Min(spanMax, across + 3f))
                                     : new Vector2(across, frontP * dir.y + Random.Range(-.4f, .6f) * dir.y);
            r.transform.position = new Vector3(at.x, at.y, 0f);
            r.transform.localScale = Vector3.one * Random.Range(.25f, .55f) / Mathf.Max(.1f, r.sprite.bounds.size.x);
            r.color = Color.Lerp(new Color(.6f, .3f, .32f), tone, .2f);
            r.sortingLayerName = OverlayLayer;
            r.sortingOrder = 190;
            r.gameObject.AddComponent<FallingDebris2D>();
        }

        private void SetLookahead(bool on)
        {
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam == null) return;
            // see the ground ahead, not the collapse: along the escape (a little less vertically)
            cam.Lookahead = on ? new Vector3(dir.x * 2.6f, dir.y * 1.8f, 0f) : Vector3.zero;
        }
    }

    /// <summary>
    /// A falling obstacle of an escape (section C, the membrane descent): its landing is marked on the surface below for a
    /// readable moment, then a chunk of tissue drops straight down; it hurts once if it meets the player, never homes in.
    /// It only falls while its section runs.
    /// </summary>
    public sealed class FallingHazard2D : MonoBehaviour
    {
        private string section;
        private float period, timer, groundY;
        private Transform chunk;
        private float chunkVy;
        private bool falling, hit;
        private const float Tell = .9f;

        public int Drops { get; private set; }

        public static FallingHazard2D Create(string section, Vector2 top, float period)
        {
            var go = new GameObject($"Falling hazard [{section}]");
            go.transform.position = top;
            var h = go.AddComponent<FallingHazard2D>();
            h.section = section;
            h.period = period > .5f ? period : 2.6f;
            h.timer = h.period * Random.Range(.3f, 1f);
            var hitDown = Physics2D.Raycast(top + Vector2.down * .2f, Vector2.down, 40f, 1 << LevelGeometry2D.GroundLayer);
            h.groundY = hitDown.collider != null ? hitDown.point.y : top.y - 12f;
            return h;
        }

        private void Update()
        {
            var chase = CollapseChase2D.Find(section);
            bool live = chase != null && chase.Current == CollapseChase2D.Phase.Running;
            var d = GameplayDirector2D.Instance;
            if (falling)
            {
                chunkVy -= 30f * Time.deltaTime;
                chunk.position += new Vector3(0f, chunkVy * Time.deltaTime, 0f);
                chunk.Rotate(0f, 0f, 160f * Time.deltaTime);
                var a = d != null ? d.Active : null;
                if (!hit && a != null && Mathf.Abs(a.transform.position.x - chunk.position.x) < .8f
                    && chunk.position.y > a.transform.position.y && chunk.position.y < a.transform.position.y + 1.9f)
                {
                    hit = true;
                    a.GetComponent<CombatHealth2D>()?.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(0f, -2f), this);
                }
                if (chunk.position.y <= groundY)
                {
                    BossVfx2D.Dust(new Vector2(chunk.position.x, groundY), 6, .8f);
                    BossAudio2D.Play(BossCue2D.WallImpact);
                    Destroy(chunk.gameObject);
                    falling = false;
                }
                return;
            }
            if (!live || d == null || d.IsLocked) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = period;
            StartCoroutine(Drop());
        }

        private IEnumerator Drop()
        {
            Drops++;
            TelegraphMarker2D.Zone(new Vector2(transform.position.x, groundY), 1.6f, Tell, new Color(1f, .55f, .45f));
            BossAudio2D.Play(BossCue2D.Hiss);
            yield return new WaitForSeconds(Tell);
            var r = NpcArt2D.Part("Village/act4/pod_cluster", null, new Vector2(.5f, .5f), Vector2.zero, 100f, 1f, 60);
            if (r == null) yield break;
            r.transform.position = transform.position;
            r.transform.localScale = Vector3.one * 1.3f / Mathf.Max(.1f, r.sprite.bounds.size.x);
            r.color = new Color(.75f, .35f, .4f);
            r.sortingLayerName = "Characters";
            chunk = r.transform;
            chunkVy = -2f;
            hit = false;
            falling = true;
        }
    }

    /// <summary>A short-lived falling chunk of tissue (visual only, no collider).</summary>
    public sealed class FallingDebris2D : MonoBehaviour
    {
        private float vy, spin, life = 2.2f;

        private void Start()
        {
            vy = Random.Range(-1f, 0f);
            spin = Random.Range(-220f, 220f);
        }

        private void Update()
        {
            vy -= 22f * Time.deltaTime;
            transform.position += new Vector3(0f, vy * Time.deltaTime, 0f);
            transform.Rotate(0f, 0f, spin * Time.deltaTime);
            life -= Time.deltaTime;
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
