using UnityEngine;
using UnityEngine.UI;

namespace KatanaGame
{
    /// <summary>
    /// Arayüzü tam sayı katla büyütür (1080p'de 5x). Böylece piksel çizimler bulanıklaşmaz.
    /// Tasarımı 384x216 piksellik bir tuvale göre yap.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class PixelCanvasScaler : MonoBehaviour
    {
        public int referenceWidth = 384;
        public int referenceHeight = 216;

        CanvasScaler scaler;

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.referencePixelsPerUnit = 16; // PPU 16 sprite'lar: 1 çizim pikseli = 1 arayüz pikseli (9-slice dahil)
        }

        void Update()
        {
            scaler.scaleFactor = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(Screen.width / (float)referenceWidth, Screen.height / (float)referenceHeight)));
        }
    }
}
