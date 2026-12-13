using UnityEngine;

namespace VesperTwilightCourier
{
    /// <summary>
    /// Moves background layers proportionally to camera displacement to create twilight rooftop depth.
    /// Higher parallaxFactor keeps distant layers slower relative to foreground rooftops.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class ParallaxLayer : MonoBehaviour
    {
        [Range(0f, 1f)]
        [Tooltip("0 = locked in world space, 1 = moves at camera speed (infinitely far).")]
        public float parallaxFactorX = 0.5f;

        [Range(0f, 1f)]
        public float parallaxFactorY = 0.25f;

        private Camera view;
        private float skyHalfHeight;
        private Transform cameraTransform;
        private Vector3 startPosition;
        private Vector3 cameraStartPosition;
        private bool initialized;

        private void Start()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (initialized)
            {
                return;
            }

            UnityEngine.Camera mainCam = UnityEngine.Camera.main;
            if (mainCam == null)
            {
                return;
            }

            view = mainCam;
            var tile = GetComponentInChildren<SpriteRenderer>();
            if (tile && tile.sortingOrder == -30) skyHalfHeight = tile.bounds.extents.y;
            cameraTransform = mainCam.transform;
            startPosition = transform.position;
            cameraStartPosition = cameraTransform.position;
            initialized = true;
        }

        private void LateUpdate()
        {
            if (!initialized)
            {
                Initialize();
                if (!initialized)
                {
                    return;
                }
            }

            Vector3 camDelta = cameraTransform.position - cameraStartPosition;
            // Let the skyline rise with high districts, while keeping local jump parallax.
            float rise = Mathf.Clamp(camDelta.y, -4, 7);
            if (skyHalfHeight > 0)
            {
                float required = view.orthographicSize + Mathf.Abs(startPosition.y - cameraStartPosition.y)
                    + Mathf.Abs(rise * (1 - parallaxFactorY)) + .25f;
                transform.localScale = new Vector3(1, Mathf.Max(1, required / skyHalfHeight), 1);
            }
            transform.position = new Vector3(
                startPosition.x + camDelta.x * parallaxFactorX,
                startPosition.y + camDelta.y - rise * (1 - parallaxFactorY),
                startPosition.z
            );
        }
    }
}
