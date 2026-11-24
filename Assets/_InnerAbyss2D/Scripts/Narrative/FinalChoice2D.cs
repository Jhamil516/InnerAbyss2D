using System.Collections;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Acto IV · the decision D2 (guion §12.1–12.2). The route is a pair of story flags in the save: FinalRouteCero /
    /// FinalRouteKael plus FinalChoiceCommitted, set only after an explicit confirmation and a valid pre-decision snapshot
    /// (the protected fork save, <see cref="GameSession.SaveFork"/>, written on reaching the Dos Umbrales and never by a
    /// normal save). After the commitment Tab and the companion's commands are gone for good in that save; «Revive la
    /// decisión» later restores the fork.
    /// </summary>
    public static class FinalRoute2D
    {
        public const string CommittedFlag = "FinalChoiceCommitted";
        public const string CeroFlag = "FinalRouteCero";
        public const string KaelFlag = "FinalRouteKael";
        public const string SnapshotFlag = "PreFinalChoiceSnapshot";
        public const string AvailableFlag = "FinalChoiceAvailable";
        /// <summary>Set when the separation (IV-13) ends: the membrane of the route opens then, not under the dialogue.</summary>
        public const string SeparationFlag = "FinalSeparationDone";

        public static bool Committed => GameSession.HasFlag(CommittedFlag);
        /// <summary>The protagonist of the route (Cero or Kael), or null before the decision.</summary>
        public static CharacterId? Route => GameSession.HasFlag(CeroFlag) ? CharacterId.Cero : GameSession.HasFlag(KaelFlag) ? CharacterId.Kael : (CharacterId?)null;
    }

    /// <summary>
    /// On reaching the Dos Umbrales (and before any confirmation) the slot is copied to the protected pre-decision snapshot,
    /// atomically (SaveSystem writes temp + replace). Re-entering before deciding refreshes it; after the decision it is
    /// never touched again.
    /// </summary>
    public sealed class FinalChoiceSnapshot2D : MonoBehaviour
    {
        public static FinalChoiceSnapshot2D Create(Rect area)
        {
            var go = new GameObject("Pre-decision snapshot (D2)");
            go.transform.position = area.center;
            var s = go.AddComponent<FinalChoiceSnapshot2D>();
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = area.size;
            return s;
        }

        private bool inside;

        private void OnTriggerEnter2D(Collider2D other)
        {
            var d = GameplayDirector2D.Instance;
            if (inside || d == null || !d.IsActiveProtagonist(other) || FinalRoute2D.Committed) return;
            inside = true;
            Take();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var d = GameplayDirector2D.Instance;
            if (d != null && d.IsActiveProtagonist(other)) inside = false;
        }

        /// <summary>Writes the snapshot now (also used by the thresholds as a last guard).</summary>
        public static bool Take()
        {
            if (FinalRoute2D.Committed || GameSession.Data == null) return false;
            GameSession.SetFlag(FinalRoute2D.AvailableFlag);
            GameSession.SetFlag(FinalRoute2D.SnapshotFlag);
            GameplayDirector2D.Instance?.SnapshotHealthToSave();
            bool ok = GameSession.SaveFork();
            if (ok) GameSession.Save(FinalRoute2D.SnapshotFlag);
            return ok;
        }
    }

    /// <summary>
    /// One of the two thresholds of IV08 (Cero: green, Kael: cyan). Never triggered by walking past: E opens a themed
    /// confirmation that says what changes («controlarás únicamente a … hasta el final; podrás revivir la decisión»), with
    /// «Volver» selected. On confirmation: the snapshot is verified, the route flags are set and saved, and the separation
    /// (IV-13) plays — the other protagonist goes through the other membrane, which closes behind him.
    /// </summary>
    public sealed class FinalThreshold2D : MonoBehaviour, IInteractable2D
    {
        private CharacterId route;
        private string label;
        private Vector2 otherDoor;
        private DialogueLine2D[] separation;
        private SpriteRenderer art;
        private UnityEngine.Rendering.Universal.Light2D glow;
        private bool busy;

        public CharacterId Route => route;
        public bool Busy => busy;
        public bool CanInteract => !busy && !FinalRoute2D.Committed && GameplayDirector2D.Instance != null && !GameplayDirector2D.Instance.IsLocked;
        public string Prompt => "Cruzar · " + label;

        public static FinalThreshold2D Create(string routeName, string label, Vector2 groundPoint, Vector2 otherDoor, DialogueLine2D[] separation)
        {
            var go = new GameObject($"Final threshold [{routeName}]");
            go.transform.position = groundPoint;
            var t = go.AddComponent<FinalThreshold2D>();
            t.route = routeName == "kael" ? CharacterId.Kael : CharacterId.Cero;
            t.label = label; t.otherDoor = otherDoor; t.separation = separation;
            bool cero = t.route == CharacterId.Cero;
            Color tone = cero ? new Color(.45f, 1f, .5f) : new Color(.45f, .95f, 1f);
            if (VillagePiece2D.Exists("act4/valve_small"))
            {
                var tex = Resources.Load<Texture2D>("Npcs/Village/act4/valve_small");
                t.art = NpcArt2D.Part("Village/act4/valve_small", go.transform, new Vector2(.5f, 0f), Vector2.zero, tex.height / 3.2f, 1f, -2,
                                      cero ? new Color(.75f, 1f, .78f) : new Color(.75f, .95f, 1f));
            }
            t.glow = WorldPickup2D.AddGlow(go, tone, 3.4f, .9f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2.2f, 3f);
            box.offset = new Vector2(0f, 1.4f);
            return t;
        }

        private void Update()
        {
            if (glow == null) return;
            bool chosen = FinalRoute2D.Route == route, closed = FinalRoute2D.Committed && !chosen;
            glow.intensity = closed ? .05f : .7f + .25f * Mathf.Sin(Time.time * (route == CharacterId.Cero ? 1.7f : 1.3f));
            if (art != null && closed) art.color = new Color(.35f, .3f, .33f, 1f);
        }

        public void Interact(CharacterMotor2D actor)
        {
            var d = GameplayDirector2D.Instance;
            if (!CanInteract || d == null) return;
            string who = route == CharacterId.Cero ? "Cero" : "Kael";
            d.RequestConfirm($"EL CAMINO DE {who.ToUpperInvariant()}",
                $"Al cruzar este umbral controlarás únicamente a {who} hasta el final. La otra puerta quedará cerrada en esta partida.\nPodrás revivir la decisión cuando termines.",
                "CRUZAR", "VOLVER", ok => { if (ok) StartCoroutine(Commit(d)); });
        }

        /// <summary>Commits the route (tests call it through the confirmation as a player would).</summary>
        private IEnumerator Commit(GameplayDirector2D d)
        {
            busy = true;
            // a valid snapshot must exist before the route is fixed
            if (!GameSession.HasFlag(FinalRoute2D.SnapshotFlag) && !FinalChoiceSnapshot2D.Take())
            {
                d.ShowMessage("No se pudo proteger la partida antes de decidir. Inténtalo de nuevo.", 4f);
                busy = false;
                yield break;
            }
            var chosen = route == CharacterId.Cero ? d.Cero : d.Kael;
            var other = chosen == d.Cero ? d.Kael : d.Cero;
            if (d.Active != chosen) d.Switcher.SetActiveCharacter(chosen);
            // the one who crosses stands at his threshold (Cero may have pressed E at Kael's, or the other way round)
            if (Vector2.Distance(chosen.transform.position, transform.position) > 2.5f) chosen.TryWarpTo((Vector2)transform.position + Vector2.up * .1f);
            GameSession.SetFlag(route == CharacterId.Cero ? FinalRoute2D.CeroFlag : FinalRoute2D.KaelFlag);
            GameSession.SetFlag(FinalRoute2D.CommittedFlag);
            GameSession.Data.decisionActIV = route == CharacterId.Cero ? 0 : 1;   // the save's own decision field (D2)
            d.SnapshotHealthToSave();
            GameSession.Save(FinalRoute2D.CommittedFlag);
            // IV-13 · the separation: the other one goes through the other membrane, which closes behind him
            d.Lock("separation", true);
            if (other != null)
            {
                if (other.TryGetComponent(out CompanionFollower2D f)) f.enabled = false;
                // staging (mirror composition): the other one stands on the level of the membrane he leaves through
                if (Mathf.Abs(other.transform.position.y - otherDoor.y) > 1.5f || Mathf.Abs(other.transform.position.x - otherDoor.x) > 6f)
                    other.TryWarpTo(otherDoor + new Vector2(Mathf.Sign(chosen.transform.position.x - otherDoor.x) * 2.5f, .1f));
                other.FaceDirection(otherDoor.x >= other.transform.position.x ? 1 : -1);
                chosen.FaceDirection(other.transform.position.x >= chosen.transform.position.x ? 1 : -1);
            }
            bool done = false;
            d.PlayDialogue(separation, () => done = true);
            while (!done) yield return null;
            d.Lock("separation", true);
            if (other != null)
            {
                float end = Time.time + 2.2f;
                while (Time.time < end && Mathf.Abs(other.transform.position.x - otherDoor.x) > .4f)
                {
                    other.SetAutomatedInput(Mathf.Sign(otherDoor.x - other.transform.position.x) * .7f);
                    yield return null;
                }
                other.SetAutomatedInput(0f);
                WorldArt2D.Flash(route == CharacterId.Cero ? "ring_cyan" : "ring_green", other.transform.position + Vector3.up, Color.white, 3f, .6f);
            }
            yield return new WaitForSeconds(.4f);
            d.Unlock("separation");
            d.EnforceFinalRoute();      // now, not on the next frame: the other one is gone the moment control returns
            GameSession.SetFlag(FinalRoute2D.SeparationFlag);
            GameSession.Save(FinalRoute2D.SeparationFlag);
            d.ShowMessage(route == CharacterId.Cero ? "Cero sigue solo." : "Kael sigue solo.", 3f);
            busy = false;
        }
    }
}
