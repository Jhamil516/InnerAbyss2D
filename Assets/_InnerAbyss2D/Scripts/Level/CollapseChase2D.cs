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
        public bool IsSolid => solid != null && solid.enabled;

        private const float FragileWarn = .75f, FragileRegrow = 3.2f;

        public static Crumble2D Create(string id, float x0, float x1, float top, string art, float artTop)
        {
            GameObject go;
            if (!string.IsNullOrEmpty(art) && VillagePiece2D.Exists(art))
                go = LevelGeometry2D.ArtPlatform(new GeoPlatform2D { x0 = x0, x1 = x1, top = top, art = art, artTop = artTop, artScale = 1f }, null);
            else
                go = LevelGeometry2D.Platform(x0, x1, top, null, "Crumbling tissue", SurfaceKind2D.Membrane, false);
            go.name = $"Crumble [{id}]";
            var c = go.AddComponent<Crumble2D>();
            c.solid = go.GetComponent<Collider2D>();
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
                    if (fragile && ActiveStandsOn()) Warn(FragileWarn);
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
    /// Acto IV · a chase by organic collapse (guion IV-C05 / IV-K05). The front advances at a legible speed behind the
    /// protagonist; the floor pieces it owns warn before it reaches them. Touching the front costs one point of health and
    /// returns to the last checkpoint inside the chase (an intermediate one exists); the chase restarts from there with
    /// the same lead every time (reproducible, unlimited retries). Passing the finish line saves a post-chase respawn and
    /// the corridor behind stays collapsed: a defeat later never repeats the chase.
    /// </summary>
    public sealed class CollapseChase2D : MonoBehaviour
    {
        public enum Phase { Dormant, Intro, Running, Done }

        private string id;
        private float startX, finishX, finishY, frontStart, speed, floorY, minY, maxY;
        private DialogueLine2D[] lines;
        private Color tone;
        private Transform front;
        private Light2D frontLight;
        private readonly List<GreenFracture2D> edge = new List<GreenFracture2D>();
        private float frontX, grace, rumble, debris;
        private GameplayDirector2D director;
        private GameObject seal;

        public const float Lead = 7f;               // distance behind the restart point
        public const float WarnDistance = 4.6f;     // a piece warns this far ahead of the front (≈1.3 s at the base speed)
        public const float MaxGap = 13f;            // the front never trails further than this (keeps the pressure honest)
        public Phase Current { get; private set; } = Phase.Dormant;
        public float FrontX => frontX;
        public float Speed => speed;
        public string Id => id;
        public int Hits { get; private set; }
        public static CollapseChase2D Find(string chaseId)
        {
            foreach (var c in FindObjectsByType<CollapseChase2D>()) if (c.id == chaseId) return c;
            return null;
        }

        /// <param name="style">"green" (Cero) or "cyan" (Kael): the colour of the collapse.</param>
        public static CollapseChase2D Create(string id, float x0, float x1, float floor, float frontStart, float finishFloor, float speed, string style, DialogueLine2D[] lines)
        {
            var go = new GameObject($"Collapse chase [{id}]");
            go.transform.position = new Vector3(x0 + 1f, floor + 2f, 0f);
            var c = go.AddComponent<CollapseChase2D>();
            c.id = id;
            c.startX = x0; c.finishX = x1; c.floorY = floor; c.frontStart = frontStart; c.finishY = finishFloor;
            c.speed = speed > 0f ? speed : 3.4f;
            c.lines = lines;
            c.tone = style == "cyan" ? new Color(.39f, .87f, .84f) : new Color(.45f, 1f, .4f);
            c.minY = Mathf.Min(floor, finishFloor) - 12f;
            c.maxY = Mathf.Max(floor, finishFloor) + 14f;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2f, 4f);
            return c;
        }

        private void Start()
        {
            director = GameplayDirector2D.Instance;
            if (director != null) director.PlayerRespawned += OnRespawned;
            if (GameSession.HasFlag(id)) Collapsed();
        }

        private void OnDestroy()
        {
            if (director != null) director.PlayerRespawned -= OnRespawned;
            SetLookahead(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Current != Phase.Dormant || director == null || GameSession.HasFlag(id) || !director.IsActiveProtagonist(other) || director.IsLocked) return;
            StartCoroutine(Intro());
        }

        // ------------------------------------------------------------------ intro: the conduit breaks behind
        private IEnumerator Intro()
        {
            Current = Phase.Intro;
            BuildFront();
            frontX = frontStart;
            PlaceFront();
            director.Lock("chase-intro", true);
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam != null) { cam.OverrideSmoothTime = .6f; cam.OverridePosition = new Vector3(frontStart + 4f, floorY + 2.5f, 0f); }
            BossCamera2D.Shake(.22f, 1.1f);
            BossAudio2D.Play(BossCue2D.Roar);
            for (int i = 0; i < 6; i++) SpawnDebris(frontStart + Random.Range(-1f, 2f));
            yield return new WaitForSeconds(1.1f);
            if (cam != null) cam.OverridePosition = null;
            bool done = lines == null || lines.Length == 0;
            if (!done) director.PlayDialogue(lines, () => done = true);
            while (!done) yield return null;
            director.Unlock("chase-intro");
            Restart(false);
        }

        // ------------------------------------------------------------------ running
        private void Update()
        {
            if (Current != Phase.Running || director == null) return;
            var active = director.Active;
            if (active == null) return;
            if (director.IsDeathSequence) return;
            if (director.IsLocked) { PlaceFront(); return; }
            if (grace > 0f) grace -= Time.deltaTime;
            else
            {
                float ax = active.transform.position.x;
                float v = speed * (ax - frontX > MaxGap ? 1.8f : 1f);
                frontX += v * Time.deltaTime;
            }
            PlaceFront();
            foreach (var piece in Crumble2D.OwnedBy(id))
            {
                if (piece.Current != Crumble2D.State.Solid) continue;
                if (frontX >= piece.X0 - WarnDistance) piece.Warn(Mathf.Max(.25f, (piece.X0 - .4f - frontX) / speed));
            }
            rumble -= Time.deltaTime;
            if (rumble <= 0f)
            {
                rumble = 1.3f;
                BossAudio2D.Play(BossCue2D.Growl);
                BossCamera2D.Shake(.05f, .3f);    // moderate: image and controls first
            }
            debris -= Time.deltaTime;
            if (debris <= 0f) { debris = .22f; SpawnDebris(frontX + Random.Range(-.6f, .4f)); }

            Vector2 p = active.transform.position;
            if (p.x >= finishX) { Complete(); return; }
            if (p.x < frontX + .3f || p.y < minY) Hit(active);
        }

        private void Hit(CharacterMotor2D active)
        {
            Hits++;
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

        /// <summary>The last checkpoint inside the chase, or its start.</summary>
        public Vector2 RestartPoint()
        {
            var cp = GameSession.RetryCheckpoint;
            if (cp.valid && cp.position.x >= startX - 6f && cp.position.x < finishX && cp.position.y > minY && cp.position.y < maxY) return cp.position;
            return new Vector2(startX, floorY);
        }

        /// <summary>Same lead every time: the restart point minus <see cref="Lead"/>; the pieces ahead stand again.</summary>
        public void Restart(bool retry)
        {
            Current = Phase.Running;
            BuildFront();
            frontX = retry ? RestartPoint().x - Lead : frontStart;
            foreach (var piece in Crumble2D.OwnedBy(id)) if (piece.X1 > frontX + .5f) piece.Restore();
            grace = retry ? 1.2f : .5f;
            rumble = 0f;
            PlaceFront();
            SetLookahead(true);
        }

        private void Complete()
        {
            Current = Phase.Done;
            GameSession.SetFlag(id);
            var point = new Vector2(finishX + 2.5f, finishY);
            director.SnapshotHealthToSave();
            director.SetRetryCheckpoint(id + ".after", point, false);
            GameSession.SetPersistentRespawn(director.SceneName, id + ".after", point);
            GameSession.Save(id);
            BossCamera2D.Shake(.3f, .9f);
            BossAudio2D.Play(BossCue2D.WallImpact);
            StartCoroutine(CloseBehind());
        }

        private IEnumerator CloseBehind()
        {
            // the front races to the finish line and seals the corridor
            float target = finishX - 2.2f;
            while (frontX < target)
            {
                frontX = Mathf.MoveTowards(frontX, target, 14f * Time.deltaTime);
                PlaceFront();
                foreach (var piece in Crumble2D.OwnedBy(id)) if (piece.Current != Crumble2D.State.Fallen && frontX >= piece.X0) piece.FallNow();
                yield return null;
            }
            Collapsed();
        }

        /// <summary>The finished state (also on load): pieces gone, the corridor sealed by the collapse.</summary>
        private void Collapsed()
        {
            Current = Phase.Done;
            SetLookahead(false);
            foreach (var piece in Crumble2D.OwnedBy(id)) { piece.FallNow(); piece.gameObject.SetActive(false); }
            if (front != null) front.gameObject.SetActive(false);
            if (seal != null) return;
            seal = new GameObject("Collapsed corridor (sealed)");
            seal.layer = LevelGeometry2D.GroundLayer;
            seal.transform.position = new Vector3(finishX - 1.6f, (minY + maxY) * .5f, 0f);
            var box = seal.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.2f, maxY - minY);
            for (float y = finishY; y < finishY + 9f; y += 1.3f)
            {
                var r = NpcArt2D.Part("Village/act4/pod_cluster", seal.transform, new Vector2(.5f, .5f), new Vector2(Random.Range(-.3f, .3f), y - seal.transform.position.y), 100f, 1f, -5);
                if (r != null)
                {
                    r.transform.localScale = Vector3.one * Random.Range(.7f, 1.1f) / Mathf.Max(.1f, r.bounds.size.y);
                    r.color = Color.Lerp(new Color(.55f, .25f, .3f), tone, .25f);
                    r.sortingLayerName = "Environment";
                }
            }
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
            float height = maxY - minY;
            var wall = new GameObject("Wall").AddComponent<SpriteRenderer>();
            wall.transform.SetParent(front, false);
            wall.sprite = WallSprite();
            wall.sharedMaterial = GreenFracture2D.Unlit();
            wall.color = Color.Lerp(new Color(.09f, .03f, .04f, 1f), new Color(tone.r * .45f, tone.g * .45f, tone.b * .45f, 1f), .3f);
            wall.sortingLayerName = OverlayLayer;                     // above the painted backdrops and the play plane:
            wall.sortingOrder = 200;                                  // the collapse swallows everything
            wall.transform.localScale = new Vector3(1.4f, height * .5f, 1f);
            for (int i = 0; i < 6; i++)
            {
                float y = minY + height * (i + .5f) / 6f;
                edge.Add(GreenFracture2D.Create(front, new Vector2(0f, y), 90f + Random.Range(-25f, 25f), height / 6f + .6f, 0f,
                                                new Color(.85f, 1f, .8f, 1f), new Color(tone.r, tone.g, tone.b, .45f), 61, 1.3f));
            }
            foreach (var f in edge) { f.Grow(1f); f.SetSorting(OverlayLayer, 201); }
            frontLight = WorldPickup2D.AddGlow(front.gameObject, tone, 7f, 1.1f);
        }

        private void PlaceFront()
        {
            if (front == null) return;
            front.position = new Vector3(frontX, (minY + maxY) * .5f, 0f);
            // the edge fractures are laid out around the local origin; keep them on the front line
            for (int i = 0; i < edge.Count; i++)
                if (edge[i] != null) edge[i].transform.localPosition = new Vector3(Mathf.Sin(Time.time * 3f + i) * .15f, (i + .5f) * (maxY - minY) / edge.Count - (maxY - minY) * .5f, 0f);
            if (frontLight != null) frontLight.intensity = 1f + .25f * Mathf.Sin(Time.time * 9f);
        }

        private void SpawnDebris(float x)
        {
            var r = NpcArt2D.Part("Village/act4/pad_e", null, new Vector2(.5f, .5f), Vector2.zero, 100f, 1f, 55);
            if (r == null) return;
            r.transform.position = new Vector3(x, maxY - Random.Range(.5f, 3f), 0f);
            r.transform.localScale = Vector3.one * Random.Range(.25f, .55f) / Mathf.Max(.1f, r.sprite.bounds.size.x);
            r.color = Color.Lerp(new Color(.6f, .3f, .32f), tone, .2f);
            r.sortingLayerName = OverlayLayer;
            r.sortingOrder = 190;
            r.gameObject.AddComponent<FallingDebris2D>();
        }

        private void SetLookahead(bool on)
        {
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam != null) cam.Lookahead = on ? new Vector3(2.6f, 0f, 0f) : Vector3.zero;   // see the ground ahead, not the collapse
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
