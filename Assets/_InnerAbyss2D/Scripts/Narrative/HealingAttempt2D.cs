using System.Collections;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Acto III, escena 21 (C24 · Enfermería en Crisis): the healing attempt. Mandatory and canon: Cero acts out of
    /// compassion and guilt against the warning of Kael; it is not a player choice. The conversation of the entry is
    /// split into beats by marker lines (speaker "#"): <c>pulse</c> (the energy of Cero: colour, breath and light come
    /// back, a hopeful chord), <c>crack</c> (silence, then a green fracture spreads through the infirmary),
    /// <c>contain</c> (Kael holds the west opening in cyan while the sick are evacuated). The story flag
    /// <see cref="DisasterFlag"/> is set atomically only once the whole scene has played, then the game saves:
    /// quitting half-way replays it intact. The stricken room (blight, fractures, green light) is rebuilt from the
    /// flag on every load; patients and refugees obey it through <see cref="FlagPresence2D"/> in the level data.
    /// </summary>
    public sealed class HealingAttempt2D : MonoBehaviour
    {
        public const string DisasterFlag = "A3_HealingAttemptDisasterComplete";
        private static readonly Color CeroGreen = new Color(.45f, 1f, .5f);
        private static readonly Color Healthy = new Color(1f, .86f, .9f);
        private static readonly Color Sick = new Color(.62f, .95f, .55f);
        private static readonly Color KaelCyan = new Color(.45f, .95f, 1f);

        private float x0, x1, floor;
        private DialogueLine2D[] lines;
        private bool playing;
        private Transform aftermath;
        private Light2D roomLight;
        private List<GreenFracture2D> cracks;

        public bool Playing => playing;
        public bool Stricken => GameSession.HasFlag(DisasterFlag);
        public bool AftermathBuilt => aftermath != null;
        public Vector2 Center => new Vector2((x0 + x1) * .5f, floor);

        public static HealingAttempt2D Create(string id, Vector2 groundPoint, float x0, float x1, DialogueLine2D[] lines)
        {
            var go = new GameObject($"Healing attempt [{id}]");
            go.transform.position = groundPoint;
            var h = go.AddComponent<HealingAttempt2D>();
            h.x0 = Mathf.Min(x0, x1); h.x1 = Mathf.Max(x0, x1); h.floor = groundPoint.y; h.lines = lines;
            if (h.x1 - h.x0 < 1f) { h.x0 = groundPoint.x - 3f; h.x1 = groundPoint.x + 3f; }
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(Mathf.Max(2.4f, (h.x1 - h.x0) * .4f), 4f);
            box.offset = new Vector2(0f, 2f);
            if (h.Stricken) h.BuildAftermath(1f);
            return h;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            var d = GameplayDirector2D.Instance;
            if (playing || Stricken || d == null || d.IsDeathSequence || d.IsLocked || !d.IsActiveProtagonist(other)) return;
            if (d.Cero == null || d.Kael == null) return;
            playing = true;
            StartCoroutine(Play(d));
        }

        // ------------------------------------------------------------------ the scene
        private IEnumerator Play(GameplayDirector2D d)
        {
            var cero = d.Cero; var kael = d.Kael;
            var c = Center;
            d.Lock("healing_attempt", true);
            foreach (var m in new[] { cero, kael }) m.GetComponent<CombatHealth2D>()?.GrantInvulnerability(60f);
            cero.TryWarpTo(new Vector2(c.x - .6f, floor + .1f));
            kael.TryWarpTo(new Vector2(c.x - 2.6f, floor + .1f));
            cero.FaceDirection(1); kael.FaceDirection(1);
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam != null) { cam.OverrideSmoothTime = 1.2f; cam.OverridePosition = new Vector3(c.x - .8f, floor + 2.2f, 0f); }
            BossCamera2D.Frame(6.6f, 1.4f);
            var patients = Patients();
            var ceroAnim = cero.GetComponent<CutoutAnimator2D>();
            var kaelAnim = kael.GetComponent<CutoutAnimator2D>();
            ceroRecoil = ceroAnim;
            kaelAnim?.Hold("wary", .3f);
            yield return new WaitForSeconds(.6f);

            foreach (var beat in Beats())
            {
                if (beat.lines.Count > 0)
                {
                    bool done = false;
                    d.PlayDialogue(beat.lines.ToArray(), () => done = true);
                    while (!done) yield return null;
                }
                switch (beat.marker)
                {
                    case "pulse": yield return Pulse(cero, ceroAnim, patients); break;
                    case "crack": yield return Crack(ceroAnim, patients); break;
                    case "contain": yield return Contain(kaelAnim, patients); break;
                }
            }

            // atomic: the disaster exists only once every beat has played
            GameSession.SetFlag(DisasterFlag);
            BuildAftermath(1f);
            ceroAnim?.Hold("look_hands", .4f);
            yield return new WaitForSeconds(1.2f);
            ceroAnim?.Release(.4f);
            kaelAnim?.Release(.4f);
            if (cam != null) cam.OverridePosition = null;
            BossCamera2D.Release();
            GameSession.Save(DisasterFlag);
            d.Unlock("healing_attempt");
            d.ShowMessage("La Enfermería en Crisis se pierde. Kael abrió paso a los que pudieron huir.", 5f);
            playing = false;
        }

        private sealed class Beat { public readonly List<DialogueLine2D> lines = new List<DialogueLine2D>(); public string marker; }

        private IEnumerable<Beat> Beats()
        {
            var current = new Beat();
            if (lines != null)
                foreach (var l in lines)
                {
                    if (l == null) continue;
                    if (l.speaker == "#") { current.marker = l.text; yield return current; current = new Beat(); }
                    else current.lines.Add(l);
                }
            if (current.lines.Count > 0) yield return current;
        }

        private List<NpcSpeaker2D> Patients()
        {
            var list = new List<NpcSpeaker2D>();
            foreach (var n in FindObjectsByType<NpcSpeaker2D>())
            {
                var p = n.transform.position;
                if (p.x >= x0 && p.x <= x1 && Mathf.Abs(p.y - floor) < 3f) list.Add(n);
            }
            return list;
        }

        private readonly Dictionary<NpcSpeaker2D, Light2D> patientGlow = new Dictionary<NpcSpeaker2D, Light2D>();

        /// <summary>Tints the sick and lights each from within (warm while healing, green once the energy turns).</summary>
        private void Tint(List<NpcSpeaker2D> patients, Color color, float k, float glow)
        {
            foreach (var n in patients)
            {
                if (n == null) continue;
                foreach (var r in n.GetComponentsInChildren<SpriteRenderer>())
                    r.color = Color.Lerp(r.color, new Color(color.r, color.g, color.b, r.color.a), k);
                if (!patientGlow.TryGetValue(n, out var l) || l == null)
                {
                    var anchor = new GameObject("Patient glow");
                    anchor.transform.SetParent(n.transform, false);
                    anchor.transform.localPosition = new Vector3(0f, .6f, 0f);
                    patientGlow[n] = l = WorldPickup2D.AddGlow(anchor, color, 2.2f, 0f);
                }
                l.color = Color.Lerp(l.color, color, k);
                l.intensity = Mathf.MoveTowards(l.intensity, glow, k);
            }
        }

        private IEnumerator Pulse(CharacterMotor2D cero, CutoutAnimator2D anim, List<NpcSpeaker2D> patients)
        {
            anim?.Hold("rupture_charge", .2f);
            BossAudio2D.Play(BossCue2D.Charge);
            yield return new WaitForSeconds(1.1f);
            anim?.Hold("pulse", .1f);
            Vector2 at = (Vector2)cero.transform.position + Vector2.up * 1.1f;
            BossVfx2D.Ring(at, CeroGreen, 7f, 1.1f, false);
            WorldArt2D.Flash("ring_green", at, Color.white, 5f, .7f);
            BossAudio2D.Play(BossCue2D.HopeChord);
            Fx2D.Play("fx_ringspark", at + Vector2.down * .9f, 6f, new Color(CeroGreen.r, CeroGreen.g, CeroGreen.b, .8f), speed: .9f, order: 61);
            var lightGo = new GameObject("Healing light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.position = new Vector3(Center.x, floor + 2.4f, 0f);
            roomLight = WorldPickup2D.AddGlow(lightGo, Healthy, 11f, 0f);
            // the temporary recovery: colour, breath and light come back
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                if (roomLight != null) roomLight.intensity = Mathf.SmoothStep(0f, 1.6f, t / 2.6f);
                Tint(patients, Healthy, Time.deltaTime * 1.4f, 1.3f);
                if (patients.Count > 0 && Random.value < Time.deltaTime * 6f)
                {
                    var p = patients[Random.Range(0, patients.Count)];
                    if (p != null) BossVfx2D.Sparks((Vector2)p.transform.position + Vector2.up * .6f, new Color(1f, .85f, .9f), 4);
                }
                yield return null;
            }
            anim?.Hold("look_around", .4f);
            yield return new WaitForSeconds(1.4f);
        }

        private IEnumerator Crack(CutoutAnimator2D anim, List<NpcSpeaker2D> patients)
        {
            // silence... then one green crack, still small
            yield return new WaitForSeconds(1.4f);
            BossAudio2D.Play(BossCue2D.Hiss);
            BossCamera2D.Shake(.12f, .4f);
            BuildFractureLayer(0f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                foreach (var f in cracks) if (f != null) f.Grow(.3f * t / 1.2f);
                yield return null;
            }
            anim?.Hold("look_hands", .3f);
            yield return new WaitForSeconds(.5f);
        }

        private IEnumerator Contain(CutoutAnimator2D anim, List<NpcSpeaker2D> patients)
        {
            // the green energy runs through the cells and into the walls: the district starts to collapse
            if (cracks == null) BuildFractureLayer(0f);
            BossAudio2D.Play(BossCue2D.WallImpact);
            Sfx2D.Play("collapse", .8f);
            Sfx2D.Play("lab.alarm", 1f);   // the district's systems fail as the infection spreads
            BossCamera2D.Shake(.3f, .6f);
            ceroRecoil?.Hold("recoil", .15f);
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                foreach (var f in cracks) if (f != null) f.Grow(Mathf.Lerp(.3f, .7f, t / 1.6f));
                if (roomLight != null) roomLight.color = Color.Lerp(roomLight.color, CeroGreen, Time.deltaTime * 2.5f);
                Tint(patients, Sick, Time.deltaTime * 1.6f, 1.5f);
                if (Random.value < Time.deltaTime * 8f) BossVfx2D.Sparks(new Vector2(Random.Range(x0, x1), floor + .2f), CeroGreen, 5);
                if (Random.value < Time.deltaTime * 3f) BossAudio2D.Play(BossCue2D.Hiss);
                yield return null;
            }
            anim?.Hold("barrier", .15f);
            BossAudio2D.Play(BossCue2D.GuardRing);
            Vector2 hold = new Vector2(x0 + 1.2f, floor + 1.6f);   // the west opening the sick flee through
            var shield = WorldArt2D.CreateSprite("membrane_gate", transform, Vector3.zero, 3.6f, new Color(KaelCyan.r, KaelCyan.g, KaelCyan.b, 0f), 7);
            shield.sharedMaterial = GreenFracture2D.Unlit();   // the cyan of Kael must read in the dark room
            shield.transform.position = hold;
            WorldPickup2D.AddGlow(shield.gameObject, KaelCyan, 4f, .8f);
            BossVfx2D.Ring(hold, KaelCyan, 4.5f, .8f, true);
            BossCamera2D.Shake(.2f, 2.6f);
            var start = new List<Vector3>();
            foreach (var n in patients) start.Add(n != null ? n.transform.position : Vector3.zero);
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                shield.color = new Color(KaelCyan.r, KaelCyan.g, KaelCyan.b, Mathf.Min(.75f, t) * (.85f + .15f * Mathf.Sin(t * 14f)));
                for (int i = 0; i < patients.Count; i++)
                {
                    var n = patients[i];
                    if (n == null) continue;
                    // the sick are led out west, past the cyan opening, and leave the room
                    float u = Mathf.Clamp01((t - i * .25f) / 2.4f);
                    n.transform.position = new Vector3(Mathf.Lerp(start[i].x, x0 - 1.5f, Mathf.SmoothStep(0f, 1f, u)), start[i].y, start[i].z);
                    foreach (var r in n.GetComponentsInChildren<SpriteRenderer>())
                        r.color = new Color(r.color.r, r.color.g, r.color.b, 1f - Mathf.Clamp01((u - .7f) / .3f));
                }
                foreach (var f in cracks) if (f != null) f.Grow(Mathf.Lerp(.7f, 1f, Settle(t)));
                if (Random.value < Time.deltaTime * 2f) BossAudio2D.Play(BossCue2D.Hiss);
                yield return null;
            }
            BossAudio2D.Play(BossCue2D.Impact);
            foreach (var n in patients) if (n != null) n.gameObject.SetActive(false);
            anim?.Release(.3f);
            for (float t = 0f; t < .6f; t += Time.deltaTime)
            {
                shield.color = new Color(KaelCyan.r, KaelCyan.g, KaelCyan.b, .75f * (1f - t / .6f));
                yield return null;
            }
            Destroy(shield.gameObject);
        }

        // ------------------------------------------------------------------ the stricken infirmary
        private Transform fractureLayer;
        private CutoutAnimator2D ceroRecoil;
        private static float Settle(float t) => Mathf.Clamp01(t / 3f);

        private void BuildFractureLayer(float grown)
        {
            if (fractureLayer != null) return;
            fractureLayer = new GameObject("Green fractures").transform;
            fractureLayer.SetParent(transform, false);
            cracks = SpawnFractures(fractureLayer);
            foreach (var f in cracks) f.Grow(grown);
        }

        private void BuildAftermath(float grown)
        {
            if (aftermath != null) return;
            BuildFractureLayer(grown);
            foreach (var f in cracks) if (f != null) f.Grow(grown);
            aftermath = new GameObject("Aftermath (green blight)").transform;
            aftermath.SetParent(transform, false);
            // two pools of green blight, each a short jump wide, between the entrance and the climb
            foreach (float u in new[] { .22f, .74f })
                AcidPuddle2D.CreateBlight(new Vector2(Mathf.Lerp(x0, x1, u), floor)).transform.SetParent(aftermath, true);
            var lightGo = new GameObject("Stricken light");
            lightGo.transform.SetParent(aftermath, false);
            lightGo.transform.position = new Vector3(Center.x, floor + 2.6f, 0f);
            var l = WorldPickup2D.AddGlow(lightGo, CeroGreen, 11f, .9f);
            lightGo.AddComponent<DecorAnimator2D>().SetupLight(l, .25f);
            if (roomLight != null) Destroy(roomLight.gameObject);
        }

        private List<GreenFracture2D> SpawnFractures(Transform parent)
        {
            var list = new List<GreenFracture2D>();
            var rng = new System.Random(Mathf.RoundToInt(x0 * 13f + floor * 7f));
            float c = Center.x;
            // the first crack opens at the feet of Cero; then veins run out along the floor, up both walls and into the vault
            list.Add(GreenFracture2D.Create(parent, new Vector2(c - .3f, floor + .05f), 18f, 1.6f, 0f));
            list.Add(GreenFracture2D.Create(parent, new Vector2(c - .8f, floor + .05f), 165f, 1.3f, .04f));
            for (int i = 0; i < 9; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float along = (i / 2) / 4.5f + (float)rng.NextDouble() * .12f;   // nearest first: the spread moves outward
                var from = new Vector2(c + side * (.6f + along * (x1 - x0) * .42f), floor + .05f);
                float angle = side > 0 ? 8f + (float)rng.NextDouble() * 70f : 172f - (float)rng.NextDouble() * 70f;
                list.Add(GreenFracture2D.Create(parent, from, angle, 1.6f + (float)rng.NextDouble() * 2.8f, i * .07f));
            }
            for (int i = 0; i < 4; i++)
            {
                float wx = i < 2 ? x0 + .3f : x1 - .3f;
                var from = new Vector2(wx, floor + .4f + i % 2 * 1.4f);
                list.Add(GreenFracture2D.Create(parent, from, i < 2 ? 70f + i * 12f : 110f - (i - 2) * 12f, 2.5f + (float)rng.NextDouble() * 2f, .3f + i * .1f));
            }
            return list;
        }
    }

    /// <summary>
    /// A green fracture of the healing attempt: a jagged glowing crack (an unlit bright core and a soft halo, so it
    /// reads in a dark room) that grows segment by segment from its root along an angle.
    /// </summary>
    public sealed class GreenFracture2D : MonoBehaviour
    {
        private static Sprite bar;
        private static Material unlit;
        private readonly List<Transform> cores = new List<Transform>();
        private readonly List<Transform> halos = new List<Transform>();
        private readonly List<float> lengths = new List<float>();
        private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        private float delay, phase;
        private const float CoreWidth = .09f, HaloWidth = .42f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { bar = null; unlit = null; }

        private static Sprite Bar()
        {
            if (bar != null) return bar;
            const int w = 16, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Fracture bar" };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float across = 1f - Mathf.Abs((x + .5f) / w * 2f - 1f);
                    float along = Mathf.Clamp01(Mathf.Min(y + .5f, h - y - .5f) / 6f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, across) * (.4f + .6f * along)));
                }
            tex.Apply();
            // 64 px per unit, pivot at the bottom: .25 u wide and 1 u long at scale 1 (a segment grows from its start)
            bar = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, 0f), h);
            return bar;
        }

        internal static Material Unlit()
        {
            if (unlit == null) unlit = new Material(Shader.Find("Sprites/Default")) { name = "Fracture (unlit)" };
            return unlit;
        }

        public static GreenFracture2D Create(Transform parent, Vector2 root, float angle, float length, float delay) =>
            Create(parent, root, angle, length, delay, new Color(.8f, 1f, .7f, 1f), new Color(.35f, 1f, .4f, .32f), 6, 1f);

        /// <summary>A fracture of any colour (Acto IV: the magenta cracks of Kael's injection), drawn at <paramref name="order"/>.</summary>
        public static GreenFracture2D Create(Transform parent, Vector2 root, float angle, float length, float delay, Color core, Color halo, int order, float width)
        {
            var go = new GameObject("Green fracture");
            go.transform.SetParent(parent, false);
            go.transform.position = root;
            var f = go.AddComponent<GreenFracture2D>();
            f.delay = delay;
            f.phase = root.x * 1.7f;
            var rng = new System.Random(Mathf.RoundToInt(root.x * 97f + root.y * 31f + angle));
            Vector2 p = root;
            float left = length;
            while (left > .05f)
            {
                float seg = Mathf.Min(left, (.35f + (float)rng.NextDouble() * .4f) * Mathf.Max(.3f, width));
                float a = angle + ((float)rng.NextDouble() * 2f - 1f) * 28f;     // jagged: each segment veers
                var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                f.halos.Add(f.Segment(go.transform, p, a, HaloWidth * width, halo, order));
                f.cores.Add(f.Segment(go.transform, p, a, CoreWidth * width, core, order + 1));
                f.lengths.Add(seg);
                p += dir * seg;
                left -= seg;
            }
            f.Grow(0f);
            return f;
        }

        private Transform Segment(Transform parent, Vector2 from, float angle, float width, Color color, int order)
        {
            var go = new GameObject("Fracture segment");
            go.transform.SetParent(parent, false);
            go.transform.position = from;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);   // the bar grows along its local +y
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Bar();
            r.sharedMaterial = Unlit();
            r.color = color;
            r.sortingOrder = order;
            renderers.Add(r);
            go.transform.localScale = new Vector3(width * 4f, 0f, 1f);   // the bar is .25 u wide at scale 1
            return go.transform;
        }

        /// <summary>Moves every segment to a sorting layer (an overlay that must cover the painted backdrops).</summary>
        public void SetSorting(string layer, int order)
        {
            foreach (var r in renderers)
                if (r != null) { r.sortingLayerName = layer; r.sortingOrder = order + (halos.Contains(r.transform) ? 0 : 1); }
        }

        public void Grow(float k)
        {
            float u = Mathf.Clamp01((k - delay) / Mathf.Max(.05f, 1f - delay));
            float total = 0f;
            foreach (var l in lengths) total += l;
            float shown = total * Mathf.SmoothStep(0f, 1f, u);
            for (int i = 0; i < cores.Count; i++)
            {
                float seg = Mathf.Clamp(shown, 0f, lengths[i]);
                shown -= lengths[i];
                cores[i].localScale = new Vector3(cores[i].localScale.x, seg, 1f);
                halos[i].localScale = new Vector3(halos[i].localScale.x, seg, 1f);
            }
        }

        private void Update()
        {
            // a slow, uneven throb of light through the crack (halos and cores alternate in the list)
            float b = .78f + .22f * Mathf.Sin(Time.time * 2.4f + phase) * Mathf.Sin(Time.time * .9f + phase * .5f);
            for (int i = 0; i < renderers.Count; i++)
            {
                var c = renderers[i].color;
                renderers[i].color = new Color(c.r, c.g, c.b, i % 2 == 0 ? .32f * b : b);
            }
        }
    }
}
