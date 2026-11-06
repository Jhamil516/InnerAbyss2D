using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace InnerAbyss2D.UI
{
    public sealed class UIHealthBar : MonoBehaviour
    {
        [SerializeField] Slider fill;
        public void SetValue(float normalizedValue) { if (fill) fill.DOValue(Mathf.Clamp01(normalizedValue), .22f).SetEase(Ease.OutCubic); }
    }
}
