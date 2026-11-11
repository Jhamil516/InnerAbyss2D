using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class ParallaxLayer2D : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField, Range(0f, 1f)] private float parallaxFactor = .5f;

        private Vector3 cameraOrigin;
        private Vector3 layerOrigin;

        private void Start()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;
            cameraOrigin = targetCamera.transform.position;
            layerOrigin = transform.position;
        }

        private void LateUpdate()
        {
            if (targetCamera == null) return;
            Vector3 cameraDelta = targetCamera.transform.position - cameraOrigin;
            transform.position = layerOrigin + cameraDelta * (1f - parallaxFactor);
        }

        public void Configure(Camera camera, float factor)
        {
            targetCamera = camera;
            parallaxFactor = Mathf.Clamp01(factor);
            cameraOrigin = camera != null ? camera.transform.position : Vector3.zero;
            layerOrigin = transform.position;
        }
    }
}
