using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Linear cooperative puzzle (Act I «Barrera Carmesí»): the active protagonist asks the
    /// companion to hold a plate (E); while held, a living membrane opens. On the far side a valve
    /// (E) stabilizes the barrier permanently and releases the companion. Not a narrative branch.
    /// Switching to the holder or dying releases the plate (unless already stabilized).
    /// </summary>
    public sealed class CoopBarrierPuzzle2D : MonoBehaviour
    {
        public string FlagId { get; private set; }
        public bool Stabilized => GameSession.HasFlag(FlagId);
        public CharacterMotor2D Holder { get; private set; }

        private Transform plate, gate, valve;
        private Collider2D gateCollider;
        private SpriteRenderer gateVisual;
        private GameplayDirector2D director;

        public static CoopBarrierPuzzle2D Create(string flagId, Vector2 platePosition, Vector2 gateBase, float gateHeight, Vector2 valvePosition)
        {
            var go = new GameObject($"Coop barrier puzzle [{flagId}]");
            var puzzle = go.AddComponent<CoopBarrierPuzzle2D>();
            puzzle.FlagId = flagId;
            puzzle.director = GameplayDirector2D.Instance;

            puzzle.plate = new GameObject("Holding plate").transform;
            puzzle.plate.SetParent(go.transform);
            puzzle.plate.position = platePosition;
            WorldArt2D.CreateSprite("pressure_plate", puzzle.plate, new Vector3(0f, .12f, .1f), .32f, Color.white, 3);
            var plateTrigger = puzzle.plate.gameObject.AddComponent<BoxCollider2D>();
            plateTrigger.isTrigger = true;
            plateTrigger.size = new Vector2(1.6f, 1.6f);
            plateTrigger.offset = new Vector2(0f, .6f);
            puzzle.plate.gameObject.AddComponent<CoopPlateInteractable2D>().Puzzle = puzzle;

            puzzle.gate = new GameObject("Living membrane gate").transform;
            puzzle.gate.SetParent(go.transform);
            puzzle.gate.position = gateBase + Vector2.up * gateHeight / 2f;
            puzzle.gateVisual = WorldArt2D.CreateSprite("membrane_gate", puzzle.gate, Vector3.zero, gateHeight, Color.white, 2);
            var box = puzzle.gate.gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(.7f, gateHeight);
            puzzle.gateCollider = box;
            WorldPickup2D.AddGlow(puzzle.gate.gameObject, new Color(1f, .3f, .35f), 2.6f, .6f);

            puzzle.valve = new GameObject("Stabilizing valve").transform;
            puzzle.valve.SetParent(go.transform);
            puzzle.valve.position = valvePosition;
            WorldArt2D.CreateSprite("valve", puzzle.valve, new Vector3(0f, .55f, .1f), 1.1f, Color.white, 3);
            var valveTrigger = puzzle.valve.gameObject.AddComponent<BoxCollider2D>();
            valveTrigger.isTrigger = true;
            valveTrigger.size = new Vector2(1.4f, 1.8f);
            valveTrigger.offset = new Vector2(0f, .7f);
            puzzle.valve.gameObject.AddComponent<CoopValveInteractable2D>().Puzzle = puzzle;

            if (puzzle.director != null)
            {
                puzzle.director.PlayerRespawned += puzzle.Release;
                if (puzzle.director.Switcher != null) puzzle.director.Switcher.ActiveCharacterChanged += puzzle.OnActiveChanged;
            }
            puzzle.Refresh();
            return puzzle;
        }

        private void OnDestroy()
        {
            if (director == null) return;
            director.PlayerRespawned -= Release;
            if (director.Switcher != null) director.Switcher.ActiveCharacterChanged -= OnActiveChanged;
        }

        public bool CanAskHold => !Stabilized && Holder == null && !(director != null && director.CompanionHeld) && director != null && director.Companion != null
                                  && !(director.HealthOf(director.Companion)?.IsDead ?? true);

        public void AskCompanionToHold()
        {
            if (!CanAskHold) return;
            Holder = director.Companion;
            holderArrived = false;
            string name = Holder == director.Kael ? "Kael" : "Cero";
            if (Holder.TryGetComponent(out CompanionFollower2D follower) && follower.enabled)
            {
                // the companion walks to the plate itself and keeps it pressed
                var holder = Holder;
                follower.CommandHold((Vector2)plate.position + Vector2.up * .1f, () => { if (Holder == holder) OnHolderArrived(name); });
                director.ShowMessage($"{name} va hacia la placa.", 2f);
            }
            else
            {
                Holder.SetAutomatedInput(0f);
                Holder.TryWarpTo((Vector2)plate.position + Vector2.up * .1f);
                OnHolderArrived(name);
            }
            Refresh();
        }

        private bool holderArrived;

        private void OnHolderArrived(string name)
        {
            holderArrived = true;
            WorldArt2D.Flash("ring_cyan", plate.position + Vector3.up * .4f, Color.white, 1.8f, .35f);
            director?.ShowMessage($"{name} sostiene la placa. La membrana cede mientras resista.", 3f);
            Refresh();
        }

        /// <summary>Opens the membrane for good without the valve (the guardian behind it fell).</summary>
        public void ForceOpen()
        {
            if (Stabilized) return;
            GameSession.SetFlag(FlagId);
            Release();
            Refresh();
        }

        public void Stabilize()
        {
            if (Stabilized || director == null) return;
            if (Holder == null)
            {
                director.ShowMessage("La válvula no responde: la membrana debe estar abierta.", 2.5f);
                return;
            }
            GameSession.SetFlag(FlagId);
            WorldArt2D.Flash("ring_green", valve.position + Vector3.up * .5f, Color.white, 3f, .5f);
            var talk = new System.Collections.Generic.List<DialogueLine2D>
            {
                new DialogueLine2D { speaker = Holder == director.Kael ? "Kael" : "Cero", text = "¡Lo lograste! Ya puedo soltarla." },
                new DialogueLine2D { speaker = Holder == director.Kael ? "Cero" : "Kael", text = "Ven. El resto lo haremos juntos." }
            };
            if (FlagId == "act1.coop.first_steps")
            {
                // GDD P6 «El primer paso juntos»
                talk.Add(new DialogueLine2D { speaker = "Cero", text = "¿Siempre proteges a quien encuentras?" });
                talk.Add(new DialogueLine2D { speaker = "Kael", text = "Solo a quien intenta levantarse." });
            }
            director.PlayDialogue(talk.ToArray());
            Release();
        }

        private void OnActiveChanged(CharacterMotor2D active)
        {
            if (Holder != null && active == Holder) Release();
        }

        public void Release()
        {
            if (Holder != null && director != null && Holder.TryGetComponent(out CompanionFollower2D follower))
            {
                follower.ReleaseHold();   // back to normal following after the puzzle
                if (Holder == director.Companion)
                {
                    var health = director.HealthOf(Holder);
                    follower.enabled = health == null || !health.IsDead;
                }
            }
            Holder = null;
            holderArrived = false;
            Refresh();
        }

        private void Update()
        {
            if (Holder != null && director != null && holderArrived)
            {
                // the plate releases if the holder is knocked off it
                if (Vector2.Distance(Holder.transform.position, plate.position) > 1.6f) Release();
            }
            if (gateCollider != null && gateCollider.enabled == IsOpen) Refresh();   // holder down / risen
            if (gateVisual != null)
            {
                float target = IsOpen ? .12f : 1f;
                var c = gateVisual.color;
                c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 2.5f);
                gateVisual.color = c;
            }
        }

        // an incapacitated holder no longer presses the plate: the membrane closes while it kneels and opens again when it
        // rises still standing on the plate (its hold order is kept), so nobody is locked on either side for good
        public bool IsOpen => Stabilized || (Holder != null && holderArrived && !HolderDown);
        public bool HolderDown => Holder != null && director != null && (director.HealthOf(Holder)?.IsDead ?? false);
        public bool HolderOnTheWay => Holder != null && !holderArrived;

        private void Refresh()
        {
            if (gateCollider != null) gateCollider.enabled = !IsOpen;
        }
    }


}
