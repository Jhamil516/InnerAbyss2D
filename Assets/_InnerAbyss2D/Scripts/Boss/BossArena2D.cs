using System.Collections;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Presentation and rules around the Crimson Sentinel fight:
    /// entry membrane that seals behind the protagonists (and gives the charge a wall), camera
    /// framing and shake, the awakening roar (full the first time, short on retries), combat music,
    /// the phase-II announcement, and the ending: dying animation, barrier opening, Cero and Kael's
    /// reaction, the green anomaly and an autosave so the victory is never lost.
    /// </summary>
    public sealed class BossArena2D : MonoBehaviour
    {
        public const string IntroSeenFlag = "act1.boss.crimson_sentinel.intro_seen";

        private CrimsonSentinelBoss2D boss;
        private BossEncounter2D encounter;
        private GameplayDirector2D director;
        private BoxCollider2D entryWall;
        private SpriteRenderer entryVisual, apertureVisual;
        private float entryAlpha;
        private bool sealedIn;
        private bool finished;
        private float minX, maxX;
        private Vector2 checkpoint;

        public bool Sealed => sealedIn;
        public bool Finished => finished;

        public static BossArena2D Create(BossEncounter2D encounter, CrimsonSentinelBoss2D boss, float arenaMinX, float arenaMaxX)
        {
            var go = new GameObject("[INNER ABYSS] Boss arena — Barrera Carmesí");
            var arena = go.AddComponent<BossArena2D>();
            arena.encounter = encounter;
            arena.boss = boss;
            arena.director = GameplayDirector2D.Instance;
            arena.minX = arenaMinX;
            arena.maxX = arenaMaxX;
            boss.ArenaMinX = arenaMinX;
            boss.ArenaMaxX = arenaMaxX;
            arena.Build();
            boss.StateEntered += arena.OnBossState;
            boss.PhaseTwoRevealed += arena.OnPhaseTwo;
            boss.DeathFinished += arena.OnBossDefeated;
            if (arena.director != null) arena.director.PlayerRespawned += arena.OnRespawn;
            return arena;
        }

        private void OnDestroy()
        {
            if (boss != null)
            {
                boss.StateEntered -= OnBossState;
                boss.PhaseTwoRevealed -= OnPhaseTwo;
                boss.DeathFinished -= OnBossDefeated;
            }
            if (director != null) director.PlayerRespawned -= OnRespawn;
            BossCamera2D.Release();
        }

        private void Build()
        {
            float floorY = boss.transform.position.y;
            checkpoint = new Vector2(minX - 1.8f, floorY);
            // entry membrane (open until the fight starts)
            var gate = new GameObject("Arena entry membrane");
            gate.layer = LevelGeometry2D.GroundLayer;
            gate.transform.SetParent(transform, false);
            gate.transform.position = new Vector3(minX - .35f, floorY + 3.4f, 0f);
            entryWall = gate.AddComponent<BoxCollider2D>();
            entryWall.size = new Vector2(.6f, 6.8f);
            entryWall.enabled = false;
            entryVisual = WorldArt2D.CreateSprite("membrane_gate", gate.transform, Vector3.zero, 7f, new Color(1f, .5f, .55f, 0f), 2);
            WorldPickup2D.AddGlow(gate, new Color(1f, .3f, .35f), 3f, .5f);
            // the vital barrier the Sentinel protects (sealed aperture of the Act I exit)
            var aperture = new GameObject("Vital barrier (sealed aperture)");
            aperture.transform.SetParent(transform, false);
            aperture.transform.position = new Vector3(Mathf.Lerp(minX, maxX, .42f), floorY + 2.2f, 0f);
            apertureVisual = WorldArt2D.CreateSprite("membrane_gate", aperture.transform, Vector3.zero, 4.6f, new Color(.95f, .55f, .62f, .38f), -12);
            aperture.AddComponent<DecorAnimator2D>().Setup(DecorAnimator2D.Mode.Breathe, .8f, apertureVisual);   // keeps its translucency
            if (GameSession.HasFlag(encounter.BossId)) apertureVisual.enabled = false;
            // the scene's flat placeholder for the sealed aperture is replaced by the living barrier
            var placeholder = GameObject.Find("Aperture");
            if (placeholder != null && placeholder.TryGetComponent(out SpriteRenderer flat)) flat.enabled = false;
        }

        private SpriteRenderer upperSeal;
        /// <summary>Protagonists put back inside the sealed arena (tests).</summary>
        public int ReturnedInside { get; private set; }
        private bool upperSealBuilt;

        private void Update()
        {
            if (upperSeal != null) upperSeal.enabled = entryWall != null && entryWall.enabled;
            float target = sealedIn ? .9f : 0f;
            entryAlpha = Mathf.MoveTowards(entryAlpha, target, Time.deltaTime * 2.5f);
            if (entryVisual != null) entryVisual.color = new Color(1f, .5f, .55f, entryAlpha);
            // sealed in, the protagonists stay in: a blow, a charge or a squeeze past the membrane that leaves one outside
            // would lock the player out of a fight that is still on (the report: thrown out, no way back in)
            if (sealedIn && boss != null && director != null && !director.IsDeathSequence)
                foreach (var motor in new[] { director.Active, director.Companion })
                {
                    if (motor == null || motor.transform.position.x > minX - .6f) continue;
                    if (motor.transform.position.y < boss.transform.position.y - 3f || motor.transform.position.y > boss.transform.position.y + 9f) continue;
                    motor.TryWarpTo(new Vector2(minX + .9f, boss.transform.position.y + .1f));
                    ReturnedInside++;
                }
            if (boss != null && encounter != null && encounter.Engaged && director?.Active != null)
            {
                var camTarget = FindAnyObjectByType<CharacterCameraTarget2D>();
                if (camTarget != null) camTarget.FocusPoint = boss.transform.position + Vector3.up * 1.2f;
            }
        }

        private void OnBossState(BossState2D state)
        {
            if (state != BossState2D.Intro) return;
            Seal();
            BossCamera2D.Frame(6.2f);   // the arena doubled (68–85.5): a little more room in frame
            bool full = !GameSession.HasFlag(IntroSeenFlag);
            GameSession.SetFlag(IntroSeenFlag);
            StartCoroutine(IntroSequence(full));
        }

        private void Seal()
        {
            if (sealedIn) return;
            sealedIn = true;
            entryWall.enabled = true;
            // the sealed arena cannot be left over the membrane either: it reaches the ceiling
            if (!upperSealBuilt) { upperSealBuilt = true; upperSeal = PassageSeal2D.Seal(entryWall, new Color(1f, .55f, .6f, .8f)); }
            // the companion must never be locked out: discreet regroup inside the arena if needed
            var companion = director != null ? director.Companion : null;
            if (companion != null && companion.transform.position.x < minX + .4f && companion.TryGetComponent(out CompanionFollower2D follower) && follower.enabled)
                follower.ForceSafeRejoin();
            BossAudio2D.Play(BossCue2D.Hiss);
        }

        private IEnumerator IntroSequence(bool full)
        {
            if (director == null) yield break;
            if (full)
            {
                // brief in-engine presentation: the Sentinel wakes, turns, roars; the player watches
                director.Lock("boss_intro");
                director.ShowMessage("CENTINELA CARMESÍ — Guardián de la Barrera", 2.6f);
                yield return new WaitForSeconds(2.2f);
                director.Unlock("boss_intro");
            }
            BossAudio2D.SetCombatMusic(boss != null && boss.IsPhaseTwo ? 2 : 1);
        }

        private void OnPhaseTwo()
        {
            director?.ShowMessage("NÚCLEO DESESTABILIZADO — su núcleo late expuesto.", 2.6f);
        }

        private void OnBossDefeated()
        {
            if (finished) return;
            finished = true;
            StartCoroutine(VictorySequence());
        }

        private IEnumerator VictorySequence()
        {
            sealedIn = false;
            entryWall.enabled = false;
            BossCamera2D.Release();
            var camTarget = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (camTarget != null) camTarget.FocusPoint = null;
            if (apertureVisual != null) StartCoroutine(DissolveAperture());
            // the victory is recorded at once (flag set by the encounter) and written to the slot
            if (director != null)
            {
                director.SnapshotHealthToSave();
                GameSession.SetPersistentRespawn(director.SceneName, "act1.cp.preboss", checkpoint);
                GameSession.Save("Centinela Carmesí");
            }
            yield return new WaitForSeconds(1.2f);
            if (director == null) yield break;
            director.PlayDialogue(new[]
            {
                new DialogueLine2D { speaker = "Cero", text = "¿Lo conseguimos?" },
                new DialogueLine2D { speaker = "Kael", text = "El flujo vuelve a moverse…" },
                new DialogueLine2D { speaker = "Kael", text = "Espera. ¿Eso estaba ahí antes?" },
                new DialogueLine2D { speaker = "Cero", text = "No lo sé." },
            });
        }

        private IEnumerator DissolveAperture()
        {
            BossAudio2D.Play(BossCue2D.Hiss);
            float t = 0f;
            var start = apertureVisual.color;
            while (t < 1.4f && apertureVisual != null)
            {
                t += Time.deltaTime;
                float u = t / 1.4f;
                apertureVisual.color = new Color(start.r, start.g, start.b, start.a * (1f - u));
                apertureVisual.transform.localScale = new Vector3(apertureVisual.transform.localScale.x * (1f - Time.deltaTime * .6f), apertureVisual.transform.localScale.y, 1f);
                yield return null;
            }
            if (apertureVisual != null) apertureVisual.enabled = false;
            director?.ShowMessage("La barrera vital se abre.", 2.5f);
        }

        private void OnRespawn()
        {
            if (finished) return;
            sealedIn = false;
            entryWall.enabled = false;
            BossCamera2D.Release();
            var camTarget = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (camTarget != null) camTarget.FocusPoint = null;
            BossAudio2D.SetCombatMusic(0);
            if (director != null && director.IsLocked) director.Unlock("boss_intro");
        }
    }
}
