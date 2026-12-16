using UnityEngine;
using UnityEngine.InputSystem;

namespace KatanaGame
{
    /// <summary>
    /// Oyuncuyu takip eden kamera. Pixel Perfect Camera ile birlikte çalışır:
    /// son konumu piksel ızgarasına yuvarlar, böylece sprite'lar titremez.
    /// Sarsıntı (shake) da burada.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        public Transform target;
        public Vector2 offset = new Vector2(0f, 1.5f);
        [Tooltip("Takip yumuşaklığı. Küçük = daha sıkı takip.")]
        public float smoothTime = 0.08f;
        [Tooltip("Kamera imlece doğru en fazla bu kadar kayar (birim).")]
        public float mouseLookAhead = 1.25f;

        [Header("Sınırlar (isteğe bağlı)")]
        public bool useBounds;
        public Vector2 boundsMin = new Vector2(-50, -50);
        public Vector2 boundsMax = new Vector2(50, 50);

        [Header("Pixel Perfect")]
        public int pixelsPerUnit = 16;
        public bool snapToPixelGrid = true;

        Camera cam;
        Vector3 velocity;
        Vector2 focus;
        float shakeTime, shakeDuration, shakeStrength;

        void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            if (target == null)
            {
                var p = FindAnyObjectByType<PlayerController>();
                if (p != null) target = p.transform;
            }
            if (target != null) focus = (Vector2)target.position + offset;
        }

        public static void Shake(float strength, float duration)
        {
            if (Instance == null) return;
            if (strength >= Instance.shakeStrength * (Instance.shakeTime / Mathf.Max(0.0001f, Instance.shakeDuration)))
            {
                Instance.shakeStrength = strength;
                Instance.shakeDuration = duration;
                Instance.shakeTime = duration;
            }
        }

        void LateUpdate()
        {
            if (target == null) return;

            Vector2 desired = (Vector2)target.position + offset;
            if (mouseLookAhead > 0f && Mouse.current != null)
            {
                Vector2 mouseWorld = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                Vector2 toMouse = mouseWorld - (Vector2)target.position;
                desired += Vector2.ClampMagnitude(toMouse * 0.15f, mouseLookAhead);
            }

            focus = Vector3.SmoothDamp(focus, desired, ref velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            Vector2 pos = focus;

            if (useBounds)
            {
                float h = cam.orthographicSize, w = h * cam.aspect;
                pos.x = Mathf.Clamp(pos.x, boundsMin.x + w, Mathf.Max(boundsMin.x + w, boundsMax.x - w));
                pos.y = Mathf.Clamp(pos.y, boundsMin.y + h, Mathf.Max(boundsMin.y + h, boundsMax.y - h));
            }

            if (shakeTime > 0f)
            {
                shakeTime -= Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(shakeTime / shakeDuration);
                pos += Random.insideUnitCircle * shakeStrength * k;
                if (shakeTime <= 0f) shakeStrength = 0f;
            }

            if (snapToPixelGrid)
            {
                pos.x = Mathf.Round(pos.x * pixelsPerUnit) / pixelsPerUnit;
                pos.y = Mathf.Round(pos.y * pixelsPerUnit) / pixelsPerUnit;
            }

            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        }
    }
}
