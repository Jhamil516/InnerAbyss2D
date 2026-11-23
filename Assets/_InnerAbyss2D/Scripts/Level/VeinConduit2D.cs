using System.Collections;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Acto III, C22 to C11: a vein of the city that carries both protagonists between the Calle del Eco and the
    /// Enfermería Celular (the emotional return to the citizens), so the long way back through the labs is not
    /// needed. Both mouths share one flag, the id of the outer mouth (the vein becomes known once used from there);
    /// the inner mouth names that flag in its <c>style</c> and stays dormant until then. Interact (E): a green pulse swallows the pair, both
    /// arrive together, the camera follows at once.
    /// </summary>
    public sealed class VeinConduit2D : MonoBehaviour, IInteractable2D
    {
        private string flag, label;
        private Vector2 destination;
        private bool needsFlag, busy;
        private SpriteRenderer mouth;
        private Vector3 mouthScale;

        public string Flag => flag;
        public Vector2 Destination => destination;
        public bool CanInteract => !busy;
        public string Prompt => string.IsNullOrEmpty(label) ? "Entrar en el conducto" : label;

        public static VeinConduit2D Create(string flag, string label, Vector2 groundPoint, Vector2 destination, bool needsFlag)
        {
            var go = new GameObject($"Vein conduit [{flag}] to {destination}");
            go.transform.position = groundPoint;
            var v = go.AddComponent<VeinConduit2D>();
            v.flag = flag; v.label = label; v.destination = destination; v.needsFlag = needsFlag;
            v.mouth = WorldArt2D.CreateSprite("deco_sac", go.transform, new Vector3(0f, .8f, .1f), 1.6f, new Color(1f, .7f, .78f), -2);
            v.mouthScale = v.mouth.transform.localScale;
            WorldPickup2D.AddGlow(go, new Color(.6f, 1f, .6f), 2.2f, .45f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.6f, 2f);
            box.offset = new Vector2(0f, 1f);
            return v;
        }

        private void Update()
        {
            if (mouth == null) return;
            float b = Mathf.Sin(Time.time * 1.7f + transform.position.x);
            mouth.transform.localScale = Vector3.Scale(mouthScale, new Vector3(1f + .05f * b, 1f - .04f * b, 1f));
        }

        public void Interact(CharacterMotor2D actor)
        {
            var d = GameplayDirector2D.Instance;
            if (busy || d == null || d.IsLocked) return;
            if (needsFlag && !GameSession.HasFlag(flag))
            {
                d.ShowMessage("El conducto late hacia el este, pero todavía no sabes adónde lleva.", 3.5f);
                return;
            }
            StartCoroutine(Travel(d));
        }

        private IEnumerator Travel(GameplayDirector2D d)
        {
            busy = true;
            d.Lock("vein_conduit", true);
            WorldArt2D.Flash("ring_green", transform.position + Vector3.up, Color.white, 3.2f, .5f);
            BossAudio2D.Play(BossCue2D.Swoosh);
            yield return new WaitForSeconds(.45f);
            GameSession.SetFlag(flag);
            var active = d.Active ?? d.Cero;
            var other = active == d.Cero ? d.Kael : d.Cero;
            active?.TryWarpTo(destination + Vector2.up * .1f);
            other?.TryWarpTo(destination + new Vector2(-.9f, .1f));
            FindAnyObjectByType<CharacterCameraTarget2D>()?.SnapTo(destination + Vector2.up * 1.5f);
            WorldArt2D.Flash("ring_green", destination + Vector2.up, Color.white, 3.2f, .5f);
            BossAudio2D.Play(BossCue2D.Heartbeat);
            yield return new WaitForSeconds(.35f);
            d.Unlock("vein_conduit");
            busy = false;
        }
    }
}
