using UnityEngine;

namespace InnerAbyss2D.Characters
{
    public enum CharacterId
    {
        Cero,
        Kael
    }

    /// <summary>Stable identity metadata for future character-specific abilities and presentation.</summary>
    [DisallowMultipleComponent]
    public sealed class CharacterIdentity2D : MonoBehaviour
    {
        [SerializeField] private CharacterId characterId;
        [SerializeField] private Transform abilityAnchor;

        public CharacterId Id => characterId;
        public Transform AbilityAnchor => abilityAnchor != null ? abilityAnchor : transform;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (abilityAnchor == null)
            {
                var anchor = transform.Find("AbilityAnchor");
                if (anchor != null) abilityAnchor = anchor;
            }
        }
#endif
    }
}
