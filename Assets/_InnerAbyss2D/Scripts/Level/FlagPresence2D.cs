using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Shows its children only while the story allows it: present once <see cref="RequiresFlag"/> exists and until
    /// <see cref="HideFlag"/> exists. The clean and the stricken versions of a room (the Distrito del Silencio before
    /// and after the healing attempt), patients who are evacuated, refugees who arrive. The holder itself stays active
    /// so it keeps watching the flags; a change made mid-scene shows at once, and after loading the saved state rules.
    /// </summary>
    public sealed class FlagPresence2D : MonoBehaviour
    {
        public string RequiresFlag { get; private set; }
        public string HideFlag { get; private set; }
        private bool shown = true, initialised;
        private float poll;

        public bool Shown => Allowed();

        /// <summary>A holder under <paramref name="parent"/>; content created under the returned transform obeys the flags.</summary>
        public static Transform Holder(Transform parent, string requiresFlag, string hideFlag, string label = null)
        {
            var go = new GameObject($"Flag presence [{label ?? "content"}] +{requiresFlag} -{hideFlag}");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<FlagPresence2D>();
            p.RequiresFlag = requiresFlag;
            p.HideFlag = hideFlag;
            return go.transform;
        }

        /// <summary>Moves an already created object under a new flag holder.</summary>
        public static void Wrap(Component content, string requiresFlag, string hideFlag)
        {
            if (content == null) return;
            var holder = Holder(content.transform.parent, requiresFlag, hideFlag, content.name);
            content.transform.SetParent(holder, true);
            holder.GetComponent<FlagPresence2D>().Apply(true);
        }

        private bool Allowed() =>
            (string.IsNullOrEmpty(RequiresFlag) || GameSession.HasFlag(RequiresFlag)) &&
            (string.IsNullOrEmpty(HideFlag) || !GameSession.HasFlag(HideFlag));

        private void Start() => Apply(true);

        private void Update()
        {
            poll -= Time.deltaTime;
            if (poll > 0f) return;
            poll = .25f;
            Apply(false);
        }

        /// <summary>Applies the flags now (right after the content is created, so nothing shows for a frame).</summary>
        public void Refresh() => Apply(true);

        private void Apply(bool force)
        {
            bool want = Allowed();
            if (!force && initialised && want == shown) return;
            initialised = true;
            shown = want;
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(want);
        }
    }
}
