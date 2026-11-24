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
        /// <summary>Cinematic override: the camera travels to this point instead of following the target.</summary>
        public Vector3? OverridePosition { get; set; }
        /// <summary>Smoothing used while <see cref="OverridePosition"/> is set (slow, cinematic moves).</summary>
        public float OverrideSmoothTime { get; set; } = 1.2f;
        /// <summary>Stable lookahead (Acto IV chases): the frame leads in the direction of the run, eased in and out.</summary>
        public Vector3 Lookahead { get; set; }
        private Vector3 lookaheadNow;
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

        /// <summary>Places the camera instantly (start of a cinematic).</summary>
        public void SnapTo(Vector3 position)
        {
            smoothedPosition = new Vector3(position.x, position.y, preserveZ ? fixedZ : position.z);
            smoothVelocity = Vector3.zero;
            hasSmoothed = true;
            transform.position = smoothedPosition;
        }

        private void LateUpdate()
        {
            if (target == null && !OverridePosition.HasValue) return;
            if (target == null) { SnapTo(Vector3.SmoothDamp(transform.position, OverridePosition.Value, ref smoothVelocity, OverrideSmoothTime)); return; }
            Vector3 desired = target.position + targetOffset;
            lookaheadNow = Vector3.MoveTowards(lookaheadNow, Lookahead, 3f * Time.deltaTime);
            desired += lookaheadNow;
            if (FocusPoint.HasValue) desired = Vector3.Lerp(desired, FocusPoint.Value, focusWeight);
            if (OverridePosition.HasValue) desired = OverridePosition.Value;
            if (preserveZ) desired.z = fixedZ;
            if (!hasSmoothed) { smoothedPosition = transform.position; hasSmoothed = true; }
            smoothedPosition = Vector3.SmoothDamp(smoothedPosition, desired, ref smoothVelocity, OverridePosition.HasValue ? OverrideSmoothTime : smoothTime);
            transform.position = smoothedPosition + ExtraOffset;
        }
    }
}
