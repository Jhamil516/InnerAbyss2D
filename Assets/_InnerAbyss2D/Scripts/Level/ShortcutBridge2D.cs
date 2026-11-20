using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Unlockable shortcut: a slack tissue bridge that a valve (E) tightens into a walkable one-way
    /// platform. The unlock is persistent (flag = id), so later visits skip the detour.
    /// </summary>
    public sealed class ShortcutBridge2D : MonoBehaviour, IInteractable2D
    {
        private string id;
        private string label;
        private GameObject bridge;
        private SpriteRenderer valveVisual;

        public bool IsOpen => GameSession.HasFlag(id);
        public bool CanInteract => !IsOpen;
        public string Prompt => string.IsNullOrEmpty(label) ? "Tensar el puente de tejido" : label;

        public static ShortcutBridge2D Create(GeoBridge2D def, Transform root)
        {
            var lever = new GameObject($"Shortcut valve [{def.id}]");
            lever.transform.SetParent(root, false);
            lever.transform.position = new Vector3(def.leverX, def.leverY, 0f);
            var s = lever.AddComponent<ShortcutBridge2D>();
            s.id = def.id;
            s.label = def.label;
            s.valveVisual = WorldArt2D.CreateSprite("valve", lever.transform, new Vector3(0f, .55f, .1f), 1.1f, Color.white, 3);
            var trigger = lever.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.4f, 1.8f);
            trigger.offset = new Vector2(0f, .7f);
            s.bridge = LevelGeometry2D.Platform(def.x0, def.x1, def.top, root, "Shortcut bridge", SurfaceKind2D.Membrane, true);
            s.Apply(false);
            return s;
        }

        private void Apply(bool animate)
        {
            bool open = IsOpen;
            foreach (var c in bridge.GetComponents<Collider2D>()) c.enabled = open;
            foreach (var r in bridge.GetComponentsInChildren<SpriteRenderer>()) r.color = open ? Color.white : new Color(1f, 1f, 1f, .18f);
            var surface = bridge.GetComponentInChildren<OrganicSurface2D>();
            if (surface != null) surface.SetTint(open ? Color.white : new Color(1f, .8f, .85f, .2f));
            if (valveVisual != null) valveVisual.color = open ? new Color(.6f, 1f, .7f) : Color.white;
            if (animate) WorldArt2D.Flash("ring_green", bridge.transform.position, Color.white, 4f, .5f);
        }

        public void Interact(CharacterMotor2D actor)
        {
            if (IsOpen) return;
            GameSession.SetFlag(id);
            Apply(true);
            GameplayDirector2D.Instance?.ShowMessage("El puente de tejido se tensa: nuevo atajo abierto.", 3f);
        }
    }
}
