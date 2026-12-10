using System.Collections;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Act I meeting in the «Pliegue del Encuentro»: Cero (unarmed since the capsule) stumbles to a
    /// knee, Kael walks up and offers his hand, they talk, Kael hands over one of the two sister
    /// swords and Cero learns to strike. Sets <see cref="GameSession.CeroSwordFlag"/> at the moment
    /// the sword reaches Cero's hand and the meeting flag at the end; both persist with the save, so
    /// the scene never replays and a reload never removes the sword.
    /// The sword is a real object parented to Kael's back hand, then to Cero's hand (no pop-in).
    /// </summary>
    public sealed class SisterSwordCeremony2D : MonoBehaviour
    {
        public const string MeetingFlag = "act1.dialogue.awakening";
        public const string HandoffFlag = "act1.dialogue.sister_sword";

        private DialogueLine2D[] lines;
        private bool running;

        public static bool IsRunning { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsRunning = false;

        /// <summary>Lines (GDD P3–P5): [0..1] after the rescue, [2] hand, [3..4] rising, [5..6] sword offered, [7..] with the sword.</summary>
        public static SisterSwordCeremony2D Create(Rect area, DialogueLine2D[] lines)
        {
            if (GameSession.HasFlag(MeetingFlag)) return null;
            var go = new GameObject("Sister sword ceremony (Pliegue del Encuentro)");
            go.transform.position = area.center;
            var ceremony = go.AddComponent<SisterSwordCeremony2D>();
            ceremony.lines = lines;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = area.size;
            return ceremony;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var director = GameplayDirector2D.Instance;
            if (running || director == null || director.IsDeathSequence || !director.IsActiveProtagonist(other)) return;
            if (director.Active != director.Cero || director.Kael == null) return;
            running = true;
            StartCoroutine(Run(director));
        }

        private DialogueLine2D[] Slice(int from, int count)
        {
            if (lines == null || from >= lines.Length) return new DialogueLine2D[0];
            count = Mathf.Min(count, lines.Length - from);
            var result = new DialogueLine2D[count];
            System.Array.Copy(lines, from, result, 0, count);
            return result;
        }

        private IEnumerator Say(GameplayDirector2D director, DialogueLine2D[] chunk)
        {
            if (chunk.Length == 0) yield break;
            bool done = false;
            director.PlayDialogue(chunk, () => done = true);
            while (!done) yield return null;
        }

        private IEnumerator Run(GameplayDirector2D director)
        {
            IsRunning = true;
            var cero = director.Cero;
            var kael = director.Kael;
            director.Lock("ceremony");
            cero.SetAutomatedInput(0f);
            var ceroAnim = cero.GetComponent<CutoutAnimator2D>();
            var kaelAnim = kael.GetComponent<CutoutAnimator2D>();
            var ceroRig = cero.GetComponent<CutoutRig2D>();
            var kaelRig = kael.GetComponent<CutoutRig2D>();

            // Let Cero settle on the ground.
            float settle = 0f;
            while (!cero.IsGrounded && settle < 1.5f) { settle += Time.deltaTime; yield return null; }
            var cam = FindAnyObjectByType<CharacterCameraTarget2D>();
            if (cam != null) cam.FocusPoint = (cero.transform.position + kael.transform.position) * .5f + Vector3.up * .8f;
            BossCamera2D.Frame(3.9f, 1.1f);
            int side = kael.transform.position.x >= cero.transform.position.x ? 1 : -1;
            cero.FaceDirection(side);
            kael.FaceDirection(-side);
            // 0a. They see each other: Kael, wary, studies the stranger from his ledge.
            kaelAnim?.Hold("wary", .3f);
            yield return new WaitForSeconds(1.4f);
            // 0b. Danger: a Fragmento tears out of the tissue behind Cero; unarmed, he can only back away.
            cero.GetComponent<CombatHealth2D>()?.GrantInvulnerability(30f);
            yield return Threat(director, cero, kael, ceroAnim, kaelAnim, side);
            // Cero ended on his knees after the scare; Kael turns to him.
            int towardCero = cero.transform.position.x >= kael.transform.position.x ? 1 : -1;
            side = -towardCero;
            cero.FaceDirection(towardCero * -1);
            if (cam != null) cam.FocusPoint = (cero.transform.position + kael.transform.position) * .5f + Vector3.up * .8f;
            yield return new WaitForSeconds(.5f);
            // P3: a brief distrust, Kael judges by actions
            yield return Say(director, Slice(0, 2));

            // 1. Kael approaches and offers his hand.
            float targetX = cero.transform.position.x + side * 1.15f;
            float walk = 0f;
            while (Mathf.Abs(kael.transform.position.x - targetX) > .12f && walk < 4f)
            {
                walk += Time.deltaTime;
                kael.SetAutomatedInput(Mathf.Sign(targetX - kael.transform.position.x) * .55f);
                yield return null;
            }
            kael.SetAutomatedInput(0f);
            kael.FaceDirection(-side);
            kaelAnim?.Hold("offer_hand", .3f);
            yield return Say(director, Slice(2, 1));

            // 2. Cero takes the hand and rises.
            ceroAnim?.Hold("rise_take_hand", .1f);
            yield return new WaitForSeconds(.9f);
            kaelAnim?.Release(.35f);
            yield return new WaitForSeconds(.25f);
            ceroAnim?.Release(.3f);
            // standing: who Cero is, who Kael is, and the question Kael answers with the sword (lines 3–7; three of them
            // were added after the human playtest of 2026-12-09 so the player learns who Kael is and why he helps)
            yield return Say(director, Slice(3, 5));

            // 3. Kael draws the second sister sword with his free hand.
            var handoff = CreateHandoffSword(kaelRig);
            kaelAnim?.Hold("offer_sword", .35f);
            if (handoff != null) WorldArt2D.Flash("ring_green", handoff.position, new Color(.55f, 1f, .7f, .8f), 1.2f, .35f);
            if (handoff != null) { Sfx2D.PlayAt("sword.draw", handoff.position); Fx2D.Play("fx_glow", handoff.position, .9f, new Color(.6f, 1f, .75f, 1f), order: 62); }
            yield return Say(director, Slice(8, 2));

            // 4. Cero reaches out; the sword travels from Kael's palm into Cero's grip.
            ceroAnim?.Hold("receive_sword", .12f);
            yield return new WaitForSeconds(.22f);
            yield return Transfer(handoff, ceroRig);
            GameSession.SetFlag(GameSession.CeroSwordFlag);
            director.ApplyWeaponState();
            Sfx2D.PlayAt("sword.draw", cero.transform.position + Vector3.up, 1f, 1.1f);   // the blade settles in Cero's grip
            WorldArt2D.Flash("ring_green", ceroRig != null && ceroRig.Bone("hand_f") != null ? ceroRig.Bone("hand_f").position : cero.transform.position + Vector3.up,
                new Color(.55f, 1f, .7f, .95f), 2.2f, .45f);
            kaelAnim?.Release(.4f);
            yield return new WaitForSeconds(.4f);
            // Cero studies the blade and tries a first, careful swing.
            ceroAnim?.Hold("test_swing", .12f);
            yield return new WaitForSeconds(.32f);
            BossVfx2D.Sparks((Vector2)cero.transform.position + new Vector2(cero.FacingDirection * 1.1f, 1.1f), new Color(.6f, 1f, .8f, .9f), 8);
            Sfx2D.PlayAt("sword.swing", cero.transform.position + Vector3.up, .8f, 1.15f);
            Fx2D.Play("fx_slash", (Vector2)cero.transform.position + new Vector2(cero.FacingDirection * 1f, 1f), .95f, new Color(.55f, 1f, .5f, .85f), 0f, cero.FacingDirection < 0, speed: 1.3f, order: 62);
            BossAudio2D.Play(BossCue2D.Chime);
            yield return new WaitForSeconds(.7f);
            ceroAnim?.Hold("sword_raise", .12f);
            director.ShowMessage("ESPADA HERMANA — Cero puede atacar.", 3f);
            yield return new WaitForSeconds(1.3f);
            ceroAnim?.Release(.25f);

            // 5. With the sword in hand (the controls go to the HUD, not into their mouths).
            yield return Say(director, Slice(10, 8));
            GameSession.SetFlag(HandoffFlag);
            GameSession.SetFlag(MeetingFlag);
            if (cam != null) cam.FocusPoint = null;
            BossCamera2D.Release();
            director.Unlock("ceremony");
            director.ShowMessage("J / clic: golpe · Arriba/Abajo + J: golpe dirigido · K / clic derecho: esquivar (Cero) o bloquear (Kael) · Tab: cambiar · Q: poder", 7f);
            IsRunning = false;
            Destroy(gameObject);
        }

        /// <summary>
        /// The small danger that decides Kael: a Fragmento emerges behind Cero and advances; Cero
        /// recoils and falls; Kael leaps down and cuts it down. The enemy is scripted (no free AI),
        /// Cero cannot be hurt, and a safety timer guarantees the scene always completes.
        /// </summary>
        private IEnumerator Threat(GameplayDirector2D director, CharacterMotor2D cero, CharacterMotor2D kael, CutoutAnimator2D ceroAnim, CutoutAnimator2D kaelAnim, int side)
        {
            Vector2 spawn = (Vector2)cero.transform.position + new Vector2(-side * 3.4f, .1f);
            var enemy = EnemyFactory2D.Spawn(WaveEnemyKind2D.CorruptedFragment, spawn, 4f, 2);
            enemy.ScriptedState = EnemyState2D.Detect;
            enemy.FaceTowardX(cero.transform.position.x);   // it emerges looking at Cero (it advanced tail first)
            var body = enemy.GetComponent<Rigidbody2D>();
            var health = enemy.GetComponent<CombatHealth2D>();
            BossVfx2D.Dust(spawn, 12, 1.2f);
            BossVfx2D.Shards(spawn + Vector2.up * .4f, side, 8);
            BossAudio2D.Play(BossCue2D.Growl);
            BossCamera2D.Shake(.12f, .25f);
            yield return new WaitForSeconds(.6f);
            ceroAnim?.Hold("recoil", .1f);
            cero.FaceDirection(-side);
            enemy.ScriptedState = EnemyState2D.Chase;
            bool kaelJumped = false;
            float t = 0f;
            while (health != null && !health.IsDead && t < 6f)
            {
                t += Time.deltaTime;
                float gap = cero.transform.position.x - enemy.transform.position.x;
                enemy.FaceTowardX(cero.transform.position.x);   // head and claws toward its prey, never its back
                if (Mathf.Abs(gap) > 1.7f && enemy.ScriptedState == EnemyState2D.Chase)
                    body.linearVelocity = new Vector2(Mathf.Sign(gap) * 1.6f, body.linearVelocity.y);
                else if (enemy.ScriptedState == EnemyState2D.Chase)
                {
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    enemy.ScriptedState = EnemyState2D.Windup;   // the tell holds while Kael closes in
                    ceroAnim?.Hold("kneel", .25f);                 // Cero stumbles back onto his knees
                }
                // Kael decides: leaps from the ledge toward the threat and strikes
                if (t > 1.1f)
                {
                    kaelAnim?.Release(.15f);
                    float target = enemy.transform.position.x + side * 1.05f;
                    float dx = target - kael.transform.position.x;
                    if (!kaelJumped && kael.IsGrounded) { kael.SetAutomatedInput(Mathf.Sign(dx), true, 1.3f); kaelJumped = true; }
                    else if (Mathf.Abs(dx) > .25f) kael.SetAutomatedInput(Mathf.Sign(dx), false, 1.3f);
                    else
                    {
                        kael.SetAutomatedInput(0f);
                        kael.FaceDirection(enemy.transform.position.x >= kael.transform.position.x ? 1 : -1);
                        if (kael.IsGrounded && kael.TryGetComponent(out MeleeAttack2D melee)) melee.TryAutomatedAttack();
                    }
                }
                yield return null;
            }
            if (health != null && !health.IsDead) health.ApplyDamage(99, CombatTeam2D.Protagonists);   // safety: the scene always resolves
            cero.GetComponent<CombatHealth2D>()?.ClearInvulnerability();   // the protection only lasts for the scripted danger
            kael.SetAutomatedInput(0f);
            yield return new WaitForSeconds(.6f);
        }

        /// <summary>A copy of Cero's sword part held upright in Kael's back hand.</summary>
        private static Transform CreateHandoffSword(CutoutRig2D kaelRig)
        {
            var hand = kaelRig != null ? kaelRig.Bone("hand_b") : null;
            var texture = Resources.Load<Texture2D>("Characters/Cero/sword");
            if (hand == null || texture == null) return null;
            float ppu = 333.76f;
            var asset = Resources.Load<TextAsset>("Characters/Cero_rig");
            if (asset != null)
            {
                var def = JsonUtility.FromJson<CutoutRigDef2D>(asset.text);
                if (def != null) ppu = def.pixelsPerUnit;
            }
            var go = new GameObject("Sister sword (hand-off)");
            go.transform.SetParent(hand, false);
            go.transform.localPosition = new Vector3(0f, -.11f, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(.5f, .5f, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.14f, .5f), ppu, 0, SpriteMeshType.FullRect);
            var kaelPart = kaelRig.PartRenderer("hand_b");
            if (kaelPart != null)
            {
                renderer.sortingLayerID = kaelPart.sortingLayerID;
                renderer.sortingOrder = kaelPart.sortingOrder - 1;
            }
            return go.transform;
        }

        private static IEnumerator Transfer(Transform sword, CutoutRig2D ceroRig)
        {
            var target = ceroRig != null ? ceroRig.Bone("sword") : null;
            if (sword == null || target == null)
            {
                if (sword != null) Destroy(sword.gameObject);
                yield break;
            }
            var renderer = sword.GetComponent<SpriteRenderer>();
            var ceroPart = ceroRig.PartRenderer("sword");
            sword.SetParent(null, true);
            if (renderer != null) renderer.sortingOrder = 30;
            Vector3 p0 = sword.position;
            Quaternion r0 = sword.rotation;
            Vector3 s0 = sword.lossyScale;
            const float duration = .32f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / duration);
                // Cero's grip keeps moving with the animation: chase its live transform.
                Transform grip = ceroPart != null ? ceroPart.transform : target;
                sword.position = Vector3.Lerp(p0, grip.position, u);
                sword.rotation = Quaternion.Slerp(r0, grip.rotation, u);
                sword.localScale = Vector3.Lerp(s0, grip.lossyScale, u);
                yield return null;
            }
            Destroy(sword.gameObject);
        }
    }
}
