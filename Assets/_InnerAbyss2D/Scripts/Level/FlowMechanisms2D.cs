using System;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>A sealed organic door (sphincter/hatch) that opens once every listed flag is set.</summary>
    [Serializable]
    public sealed class GeoDoor2D
    {
        public string id;
        public float x, y;            // bottom centre
        public float w = 1.2f, h = 5f;
        public string[] flags;        // all required to open
        public string label;          // hint shown while sealed
        public string openMessage;    // shown once when it opens
        public bool horizontal;       // a hatch in a floor (w is its length)
    }

    /// <summary>An organic valve the protagonist turns (E): sets its flag (id), optionally needs another flag first.</summary>
    [Serializable]
    public sealed class GeoValve2D
    {
        public string id;
        public float x, y;
        public string label;          // interaction prompt
        public string requires;       // flag needed before it responds
        public string lockedMessage;
        public string message;        // shown after turning it
    }

    /// <summary>
    /// Living door of the Mar Carmesí: two fleshy lobes sealing a passage. Persistent: it opens (with a
    /// retracting animation) the moment its flags exist and stays open on reload. While sealed it tells
    /// the player what it is waiting for. The blocking collider is a plain BoxCollider2D on the ground
    /// layer, so reachability analysis and the cave carver treat it as a wall until it opens.
    /// </summary>
    public sealed class FlowDoor2D : MonoBehaviour
    {
        public string Id { get; private set; }
        public bool IsOpen { get; private set; }
        private GeoDoor2D def;
        private BoxCollider2D wall;
        private Transform lobeA, lobeB;
        private SpriteRenderer seam;
        private float openT = -1f, poll;
        private bool hinted;

        public static FlowDoor2D Create(GeoDoor2D d, Transform root)
        {
            var go = new GameObject($"Flow door [{d.id}]");
            go.layer = LevelGeometry2D.GroundLayer;
            go.transform.SetParent(root, false);
            Vector2 size = d.horizontal ? new Vector2(d.w, .6f) : new Vector2(d.w, d.h);
            go.transform.position = d.horizontal ? new Vector3(d.x, d.y - .3f, 0f) : new Vector3(d.x, d.y + d.h * .5f, 0f);
            var door = go.AddComponent<FlowDoor2D>();
            door.Id = d.id;
            door.def = d;
            door.wall = go.AddComponent<BoxCollider2D>();
            door.wall.size = size;

            // two lobes meeting at a glowing seam (vertical: top/bottom, hatch: left/right)
            float along = d.horizontal ? d.w : d.h;
            door.lobeA = Lobe(go.transform, d.horizontal ? new Vector3(-along * .25f, 0f, 0f) : new Vector3(0f, along * .25f, 0f), d.horizontal, along * .55f, Mathf.Max(d.w, 1.2f));
            door.lobeB = Lobe(go.transform, d.horizontal ? new Vector3(along * .25f, 0f, 0f) : new Vector3(0f, -along * .25f, 0f), d.horizontal, along * .55f, Mathf.Max(d.w, 1.2f));
            door.seam = WorldArt2D.CreateSprite("glow_soft", go.transform, Vector3.zero, Mathf.Max(1f, d.w * 1.4f), new Color(1f, .45f, .5f, .8f), 2);
            WorldPickup2D.AddGlow(go, new Color(1f, .35f, .4f), 2.2f, .55f);

            var hint = new GameObject("Hint area");
            hint.transform.SetParent(go.transform, false);
            var area = hint.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = size + new Vector2(3.2f, 2f);
            hint.AddComponent<FlowDoorHint2D>().Door = door;

            if (door.Ready()) door.SetOpen(true, false);
            return door;
        }

        private static Transform Lobe(Transform parent, Vector3 local, bool horizontal, float length, float thickness)
        {
            var r = WorldArt2D.CreateSprite("membrane_gate", parent, local, length, new Color(.95f, .55f, .6f, 1f), 1);
            if (horizontal) r.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var t = r.transform;
            float sx = thickness / Mathf.Max(.01f, r.sprite.bounds.size.x);
            t.localScale = new Vector3(Mathf.Max(t.localScale.x, sx * .6f), t.localScale.y, 1f);
            return t;
        }

        private bool Ready()
        {
            if (def.flags == null || def.flags.Length == 0) return false;
            foreach (var f in def.flags) if (!GameSession.HasFlag(f)) return false;
            return true;
        }

        private void SetOpen(bool open, bool animate)
        {
            IsOpen = open;
            wall.enabled = !open;
            if (!open) return;
            if (animate)
            {
                openT = 0f;
                WorldArt2D.Flash("ring_cyan", transform.position, new Color(1f, .7f, .75f, 1f), 3.2f, .6f);
                if (!string.IsNullOrEmpty(def.openMessage)) GameplayDirector2D.Instance?.ShowMessage(def.openMessage, 3.5f);
            }
            else { openT = 1f; ApplyOpen(1f); }
        }

        private void ApplyOpen(float u)
        {
            float k = 1f - Mathf.SmoothStep(0f, 1f, u);
            Vector3 axisA = def.horizontal ? Vector3.left : Vector3.up;
            float along = def.horizontal ? def.w : def.h;
            lobeA.localPosition = axisA * along * (.25f + .3f * (1f - k));
            lobeB.localPosition = -axisA * along * (.25f + .3f * (1f - k));
            var ra = lobeA.GetComponent<SpriteRenderer>(); var rb = lobeB.GetComponent<SpriteRenderer>();
            var c = new Color(.95f, .55f, .6f, Mathf.Lerp(.25f, 1f, k));
            ra.color = c; rb.color = c;
            seam.color = new Color(1f, .45f, .5f, .8f * k);
        }

        private void Update()
        {
            if (openT >= 0f && openT < 1f)
            {
                openT = Mathf.Min(1f, openT + Time.deltaTime / .9f);
                ApplyOpen(openT);
            }
            if (IsOpen) return;
            seam.color = new Color(1f, .45f, .5f, .55f + .3f * Mathf.Sin(Time.time * 2.4f));
            poll -= Time.deltaTime;
            if (poll > 0f) return;
            poll = .2f;
            if (Ready()) SetOpen(true, true);
        }

        internal void Hint()
        {
            if (IsOpen || hinted || string.IsNullOrEmpty(def.label)) return;
            hinted = true;
            GameplayDirector2D.Instance?.ShowMessage(def.label, 3.5f);
            Invoke(nameof(ResetHint), 6f);
        }

        private void ResetHint() => hinted = false;
    }

    /// <summary>Shows the sealed door's hint when the active protagonist comes close.</summary>
    public sealed class FlowDoorHint2D : MonoBehaviour
    {
        public FlowDoor2D Door;
        private void OnTriggerEnter2D(Collider2D other)
        {
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            if (motor != null && GameplayDirector2D.Instance != null && motor == GameplayDirector2D.Instance.Active) Door?.Hint();
        }
    }

    /// <summary>Organic valve: E turns it once (flag = id, persistent). It may need another flag first.</summary>
    public sealed class FlowValve2D : MonoBehaviour, IInteractable2D
    {
        private GeoValve2D def;
        private SpriteRenderer visual;
        public string Id => def.id;
        public bool Turned => GameSession.HasFlag(def.id);
        public bool CanInteract => !Turned;
        public string Prompt => string.IsNullOrEmpty(def.label) ? "Girar la válvula" : def.label;

        public static FlowValve2D Create(GeoValve2D d, Transform root)
        {
            var go = new GameObject($"Flow valve [{d.id}]");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(d.x, d.y, 0f);
            var v = go.AddComponent<FlowValve2D>();
            v.def = d;
            v.visual = WorldArt2D.CreateSprite("valve", go.transform, new Vector3(0f, .55f, .1f), 1.1f, Color.white, 3);
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.4f, 1.8f);
            trigger.offset = new Vector2(0f, .7f);
            v.Refresh();
            return v;
        }

        private void Refresh()
        {
            if (visual != null) visual.color = Turned ? new Color(.6f, 1f, .75f) : Color.white;
        }

        private void Update()
        {
            if (visual != null && !Turned) visual.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.6f) * 4f);
        }

        public void Interact(CharacterMotor2D actor)
        {
            if (Turned) return;
            if (!string.IsNullOrEmpty(def.requires) && !GameSession.HasFlag(def.requires))
            {
                GameplayDirector2D.Instance?.ShowMessage(string.IsNullOrEmpty(def.lockedMessage) ? "El mecanismo no responde todavía." : def.lockedMessage, 3f);
                return;
            }
            GameSession.SetFlag(def.id);
            Refresh();
            WorldArt2D.Flash("ring_green", transform.position + Vector3.up * .6f, Color.white, 2.6f, .45f);
            if (!string.IsNullOrEmpty(def.message)) GameplayDirector2D.Instance?.ShowMessage(def.message, 3.5f);
        }
    }
}
