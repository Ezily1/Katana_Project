using UnityEngine;

namespace KatanaGame
{
    /// <summary>
    /// Arka plan katmanı (gökyüzü, uzak şehir, yakın binalar...). Kameradan daha yavaş hareket ederek derinlik verir.
    /// 0 = dünyaya sabit (normal obje), 1 = kamerayla birlikte hareket eder (çok uzak gökyüzü).
    /// </summary>
    [DefaultExecutionOrder(100)] // kamera hareket ettikten sonra çalışsın (titreme olmasın)
    public class ParallaxLayer : MonoBehaviour
    {
        [Range(0f, 1f)] public float factorX = 0.5f;
        [Range(0f, 1f)] public float factorY = 0.2f;
        public int pixelsPerUnit = 16;

        Transform cam;
        Vector3 startPos, camStart;

        void Start()
        {
            cam = Camera.main != null ? Camera.main.transform : null;
            startPos = transform.position;
            if (cam != null) camStart = cam.position;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            Vector3 delta = cam.position - camStart;
            float x = startPos.x + delta.x * factorX;
            float y = startPos.y + delta.y * factorY;
            x = Mathf.Round(x * pixelsPerUnit) / pixelsPerUnit;
            y = Mathf.Round(y * pixelsPerUnit) / pixelsPerUnit;
            transform.position = new Vector3(x, y, startPos.z);
        }
    }
}
