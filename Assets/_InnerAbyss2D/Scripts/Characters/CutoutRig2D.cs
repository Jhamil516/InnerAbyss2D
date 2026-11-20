using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace InnerAbyss2D.Characters
{
    [Serializable]
    public sealed class CutoutBoneDef2D
    {
        public string name;
        public string parent;
        public string sprite;
        public float[] pivot;
        public float[] offset;
        public int order;
        public float[] scale;
        public float[] tint;
        public float rot;
    }

    [Serializable]
    public sealed class CutoutRigDef2D
    {
        public float pixelsPerUnit = 300f;
        public float hipsHeight = .9f;
        public CutoutBoneDef2D[] bones;
    }

    /// <summary>
    /// Articulated cutout character built from separated part PNGs (Resources/Characters/&lt;Name&gt;/)
    /// and a bone definition (Resources/Characters/&lt;Name&gt;_rig.json). Bones are Transforms; each
    /// carries a child SpriteRenderer pivoted at the joint. The physics body/colliders are untouched;
    /// the previous single-sprite visuals are hidden at runtime (the prefab is not modified).
    /// Hierarchy: CutoutRig (facing flip, SortingGroup) → Body (feet pivot: _x/_y/_spin) → hips → ...
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CutoutRig2D : MonoBehaviour
    {
        public string Kind { get; private set; }
        public Transform RigRoot { get; private set; }
        public Transform Body { get; private set; }
        public float HipsHeight { get; private set; }
        public SortingGroup Sorting { get; private set; }
        public bool IsBuilt => RigRoot != null;

        private readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        private readonly Dictionary<string, float> baseRotation = new Dictionary<string, float>();
        private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        private readonly Dictionary<SpriteRenderer, Color> baseColors = new Dictionary<SpriteRenderer, Color>();
        private readonly List<string> boneOrder = new List<string>();

        public IReadOnlyList<SpriteRenderer> Renderers => renderers;
        /// <summary>Parts built with a normal map (lit with volume by 2D lights).</summary>
        public int NormalMappedParts => normalMappedParts;
        private int normalMappedParts;
        public IEnumerable<string> BoneNames => boneOrder;

        public Transform Bone(string boneName) => bones.TryGetValue(boneName, out var t) ? t : null;

        /// <summary>Builds the rig for "Cero" or "Kael". Returns false if data is missing.</summary>
        public bool Build(string kind)
        {
            if (IsBuilt) return true;
            var json = Resources.Load<TextAsset>($"Characters/{kind}_rig");
            if (json == null)
            {
                Debug.LogWarning($"[CutoutRig2D] Missing Resources/Characters/{kind}_rig.json; keeping legacy visuals.");
                return false;
            }
            var def = JsonUtility.FromJson<CutoutRigDef2D>(json.text);
            if (def?.bones == null || def.bones.Length == 0) return false;
            Kind = kind;
            HipsHeight = def.hipsHeight;

            int sortingLayer = 0, baseOrder = 0;
            var legacy = FindLegacyRenderers();
            if (legacy.Count > 0)
            {
                sortingLayer = legacy[0].sortingLayerID;
                baseOrder = legacy[0].sortingOrder;
            }

            RigRoot = new GameObject("CutoutRig").transform;
            RigRoot.SetParent(transform, false);
            Sorting = RigRoot.gameObject.AddComponent<SortingGroup>();
            Sorting.sortingLayerID = sortingLayer;
            Sorting.sortingOrder = baseOrder;
            Body = new GameObject("Body (feet pivot)").transform;
            Body.SetParent(RigRoot, false);

            var spriteCache = new Dictionary<string, Texture2D>();
            foreach (var b in def.bones)
            {
                var bone = new GameObject(b.name).transform;
                Transform parent = string.IsNullOrEmpty(b.parent) ? Body : Bone(b.parent);
                if (parent == null)
                {
                    Debug.LogError($"[CutoutRig2D] Bone '{b.name}' has unknown parent '{b.parent}'.");
                    parent = Body;
                }
                bone.SetParent(parent, false);
                bone.localPosition = string.IsNullOrEmpty(b.parent)
                    ? new Vector3(0f, def.hipsHeight, 0f)
                    : new Vector3(b.offset[0], b.offset[1], 0f);
                bones[b.name] = bone;
                boneOrder.Add(b.name);
                baseRotation[b.name] = b.rot;

                if (!spriteCache.TryGetValue(b.sprite, out var texture))
                {
                    texture = Resources.Load<Texture2D>($"Characters/{kind}/{b.sprite}");
                    spriteCache[b.sprite] = texture;
                }
                if (texture == null)
                {
                    Debug.LogWarning($"[CutoutRig2D] Missing part texture {kind}/{b.sprite}.");
                    continue;
                }
                // Optional generated normal map (<part>_n.png): 2D lights then shade the part with volume.
                var normal = Resources.Load<Texture2D>($"Characters/{kind}/{b.sprite}_n");
                var secondary = normal != null
                    ? new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } }
                    : System.Array.Empty<SecondarySpriteTexture>();
                var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(b.pivot[0], b.pivot[1]), def.pixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.zero, false, secondary);
                if (normal != null) normalMappedParts++;
                sprite.name = $"{kind}_{b.sprite}";
                var visual = new GameObject(b.sprite);
                visual.transform.SetParent(bone, false);
                visual.transform.localScale = new Vector3(b.scale[0], b.scale[1], 1f);
                var renderer = visual.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingLayerID = sortingLayer;
                renderer.sortingOrder = b.order;
                var color = b.tint != null && b.tint.Length >= 4 ? new Color(b.tint[0], b.tint[1], b.tint[2], b.tint[3]) : Color.white;
                renderer.color = color;
                renderers.Add(renderer);
                baseColors[renderer] = color;
            }

            foreach (var r in legacy) r.enabled = false;
            return true;
        }

        /// <summary>Renderers of the previous single-sprite presentation (VisualRoot subtree + blade).</summary>
        private List<SpriteRenderer> FindLegacyRenderers()
        {
            var list = new List<SpriteRenderer>();
            var visualRoot = transform.Find("VisualRoot") ?? transform.Find("CharacterVisualRoot");
            if (visualRoot != null) list.AddRange(visualRoot.GetComponentsInChildren<SpriteRenderer>(true));
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
                if (r.name == "WeaponBlade" && !list.Contains(r)) list.Add(r);
            list.RemoveAll(r => RigRoot != null && r.transform.IsChildOf(RigRoot));
            return list;
        }

        /// <summary>Compensates a scaled owner (e.g. the boss prefab) so parts keep their authored size.</summary>
        public Vector3 BaseScale { get; set; } = Vector3.one;

        public void SetFacing(int direction)
        {
            if (RigRoot == null) return;
            RigRoot.localScale = new Vector3((direction >= 0 ? 1f : -1f) * BaseScale.x, BaseScale.y, 1f);
        }

        /// <summary>Applies a sampled pose (degrees per bone, plus _x/_y/_spin).</summary>
        public void ApplyPose(Dictionary<string, float> pose)
        {
            if (!IsBuilt) return;
            pose.TryGetValue("_x", out float x);
            pose.TryGetValue("_y", out float y);
            pose.TryGetValue("_spin", out float spin);
            Body.localPosition = new Vector3(x, y, 0f);
            Body.localRotation = Quaternion.Euler(0f, 0f, spin);
            foreach (var name in boneOrder)
            {
                pose.TryGetValue(name, out float angle);
                bones[name].localRotation = Quaternion.Euler(0f, 0f, angle + baseRotation[name]);
            }
        }

        /// <summary>Multiplies every part colour (used for corruption variants); null restores.</summary>
        public void SetColorMultiplier(Color? multiplier)
        {
            foreach (var pair in baseColors)
                if (pair.Key != null) pair.Key.color = multiplier.HasValue ? pair.Value * multiplier.Value : pair.Value;
        }

        /// <summary>Shows or hides the part drawn by one bone (e.g. Cero's sword before the hand-off).</summary>
        public void SetBoneVisible(string boneName, bool visible)
        {
            var renderer = PartRenderer(boneName);
            if (renderer != null) renderer.enabled = visible;
        }

        public bool IsBoneVisible(string boneName)
        {
            var renderer = PartRenderer(boneName);
            return renderer != null && renderer.enabled;
        }

        /// <summary>The SpriteRenderer that belongs directly to a bone (not to its children).</summary>
        public SpriteRenderer PartRenderer(string boneName)
        {
            var bone = Bone(boneName);
            if (bone == null) return null;
            foreach (var r in renderers)
                if (r != null && r.transform.parent == bone) return r;
            return null;
        }

        /// <summary>Global opacity of the whole rig (discreet companion regroup fades).</summary>
        public void SetAlpha(float alpha)
        {
            foreach (var pair in baseColors)
            {
                if (pair.Key == null) continue;
                var c = pair.Key.color;
                c.a = pair.Value.a * Mathf.Clamp01(alpha);
                pair.Key.color = c;
            }
        }

        public void SetPartColor(string boneName, Color color)
        {
            var bone = Bone(boneName);
            if (bone == null) return;
            foreach (var r in bone.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.transform.parent == bone) r.color = color;
        }

        /// <summary>Spawns a fading copy of the current pose (dash / evade afterimages).</summary>
        public void SpawnAfterimage(Color tint, float seconds)
        {
            if (!IsBuilt) return;
            var ghost = new GameObject($"{Kind} afterimage");
            var group = ghost.AddComponent<SortingGroup>();
            group.sortingLayerID = Sorting.sortingLayerID;
            group.sortingOrder = Sorting.sortingOrder - 1;
            var copies = new List<SpriteRenderer>();
            foreach (var r in renderers)
            {
                if (r == null || !r.enabled) continue;
                var go = new GameObject(r.name);
                go.transform.SetParent(ghost.transform, true);
                go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                go.transform.localScale = r.transform.lossyScale;
                var copy = go.AddComponent<SpriteRenderer>();
                copy.sprite = r.sprite;
                copy.sortingLayerID = r.sortingLayerID;
                copy.sortingOrder = r.sortingOrder;
                copy.color = tint;
                copies.Add(copy);
            }
            var fader = ghost.AddComponent<CutoutAfterimageFade2D>();
            fader.Begin(copies, tint, seconds);
        }
    }
}
