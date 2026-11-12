using UnityEngine;

namespace InnerAbyss2D.Characters
{
    [DisallowMultipleComponent]
    public sealed class CharacterCameraTarget2D : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float smoothTime = 0.28f;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 0.35f, 0f);
        [SerializeField] private bool preserveZ = true;

        private Transform target;
        private Vector3 smoothVelocity;
        private bool initialized;
        private float fixedZ;

        public Transform Target => target;
        /// <summary>Additive offset (camera shake) applied after smoothing.</summary>
        public Vector3 ExtraOffset { get; set; }
        /// <summary>Optional framing point (boss fights): the camera aims between the target and this point.</summary>
        public Vector3? FocusPoint { get; set; }
        [SerializeField, Range(0f, 1f)] private float focusWeight = .35f;
        private Vector3 smoothedPosition;
        private bool hasSmoothed;

        private void Awake()
        {
            fixedZ = transform.position.z;
        }

        public void SetTarget(Transform newTarget)
        {
            if (newTarget == null || target == newTarget) return;
            target = newTarget;
            if (!initialized)
            {
                Vector3 initial = target.position + targetOffset;
                transform.position = preserveZ ? new Vector3(initial.x, initial.y, fixedZ) : initial;
                initialized = true;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = target.position + targetOffset;
            if (FocusPoint.HasValue) desired = Vector3.Lerp(desired, FocusPoint.Value, focusWeight);
            if (preserveZ) desired.z = fixedZ;
            if (!hasSmoothed) { smoothedPosition = transform.position; hasSmoothed = true; }
            smoothedPosition = Vector3.SmoothDamp(smoothedPosition, desired, ref smoothVelocity, smoothTime);
            transform.position = smoothedPosition + ExtraOffset;
        }
    }
}
