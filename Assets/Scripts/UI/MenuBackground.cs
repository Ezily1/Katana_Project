using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KatanaGame
{
    /// <summary>
    /// Ana menü arkaplanı: fareye göre hafifçe kayar (parallax), üstünde hafif ters balıkgözü efekti.
    /// Konum ekran pikseline yuvarlanır: akıcı kayar, piksel çizim bozulmaz.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class MenuBackground : MonoBehaviour
    {
        [Tooltip("Resmin ekran merkezine göre konumu (piksel). Y'yi değiştirerek resmin hangi kısmının görüneceğini seç.")]
        public Vector2 basePosition = new Vector2(0f, -86f);
        [Tooltip("Fareyle en fazla kaç piksel kayar. Resim, görünen alandan en az bu kadar taşmalı.")]
        public Vector2 mouseRange = new Vector2(6f, 4f);
        public float smooth = 5f;
        [Range(0f, 0.3f)] public float fisheye = 0.05f;
        public int visibleWidth = 384;

        RectTransform rt;
        Material mat;
        Canvas canvas;
        Vector2 offset;

        void Awake()
        {
            rt = (RectTransform)transform;
            var img = GetComponent<Image>();
            mat = new Material(img.material); // her sahnede kendi kopyası
            img.material = mat;
        }

        void Update()
        {
            Vector2 target = Vector2.zero;
            var m = Mouse.current;
            if (m != null && Screen.width > 0 && Screen.height > 0)
            {
                Vector2 p = m.position.ReadValue();
                float x = Mathf.Clamp(p.x / Screen.width * 2f - 1f, -1f, 1f);
                float y = Mathf.Clamp(p.y / Screen.height * 2f - 1f, -1f, 1f);
                target = new Vector2(-x * mouseRange.x, -y * mouseRange.y); // fareye ters: derinlik hissi
            }
            offset = Vector2.Lerp(offset, target, 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime));

            // Ekran pikseline yuvarla (çizim pikseline değil): 1080p'de 5 kat daha ince adım, kayma akıcı olur
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            float step = canvas != null && canvas.scaleFactor > 0f ? 1f / canvas.scaleFactor : 1f;
            Vector2 pos = basePosition + new Vector2(Mathf.Round(offset.x / step) * step, Mathf.Round(offset.y / step) * step);
            rt.anchoredPosition = pos;

            Vector2 size = rt.rect.size;
            mat.SetVector("_Center", new Vector4(0.5f - pos.x / size.x, 0.5f - pos.y / size.y, 0f, 0f));
            mat.SetFloat("_Strength", fisheye);
            mat.SetFloat("_HalfWidth", visibleWidth * 0.5f / size.x);
        }
    }
}
