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
            if (preserveZ) desired.z = fixedZ;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref smoothVelocity, smoothTime);
        }
    }
}
