using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace KatanaGame
{
    /// <summary>
    /// Geri sarma sırasında "eski televizyon / VHS" görüntüsü:
    /// - URP Volume: renk tamamen gri, film grain, kromatik sapma, lens bükülmesi, vinyet
    /// - UI katmanı: tarama çizgileri (scanline), statik parazit, aşağı kayan bozuk şerit, isteğe bağlı "geri sar" ikonu
    /// Sahneye koyman gerekmez, ilk kullanımda kendini oluşturur. Kendi çizdiğin ikonu/şeridi vermek istersen
    /// sahneye bu componenti ekleyip alanları doldur.
    /// </summary>
    public class RewindScreenEffect : MonoBehaviour
    {
        static RewindScreenEffect instance;

        [Tooltip("Sol üstte yanıp sönecek 'geri sar' ikonu (elle çizilecek, ör. ◀◀ REW). Boş olabilir.")]
        public Sprite rewindIcon;
        [Tooltip("Ekranda aşağı kayan bozuk VHS şeridi. Boşsa düz beyaz şerit kullanılır.")]
        public Sprite trackingBandSprite;
        public int referenceHeight = 216;
        public float fadeSpeed = 8f;
        [Range(0f, 1f)] public float scanlineAlpha = 0.35f;
        [Range(0f, 1f)] public float noiseAlpha = 0.12f;

        Volume volume;
        Canvas canvas;
        RawImage scanlines, noise;
        Image band, icon;
        Texture2D noiseTex;
        Color32[] noisePixels;
        float weight, target, noiseTimer, bandY;

        public static void Play(bool on)
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<RewindScreenEffect>();
                if (instance == null) instance = new GameObject("[RewindScreenEffect]").AddComponent<RewindScreenEffect>();
            }
            instance.target = on ? 1f : 0f;
            if (on) instance.bandY = 1.2f;
        }

        void Awake()
        {
            instance = this;
            BuildVolume();
            BuildOverlay();
            EnablePostProcessingOnMainCamera();
        }

        static void EnablePostProcessingOnMainCamera()
        {
            var cam = Camera.main;
            if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        void BuildVolume()
        {
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            volume.weight = 0f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var color = profile.Add<ColorAdjustments>();
            color.saturation.Override(-100f);
            color.contrast.Override(25f);
            color.postExposure.Override(-0.2f);

            var grain = profile.Add<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Medium4);
            grain.intensity.Override(0.9f);
            grain.response.Override(0.5f);

            var ca = profile.Add<ChromaticAberration>();
            ca.intensity.Override(0.8f);

            var lens = profile.Add<LensDistortion>();
            lens.intensity.Override(-0.3f);

            var vig = profile.Add<Vignette>();
            vig.intensity.Override(0.45f);
            vig.smoothness.Override(0.4f);

            volume.sharedProfile = profile;
        }

        void BuildOverlay()
        {
            var cgo = new GameObject("RewindOverlay", typeof(Canvas));
            cgo.transform.SetParent(transform, false);
            canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            canvas.enabled = false;

            // Tarama çizgileri: 1x2 doku, her 2 oyun pikselinde bir koyu satır
            var scanTex = new Texture2D(1, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            scanTex.SetPixels32(new[] { new Color32(0, 0, 0, 255), new Color32(0, 0, 0, 0) });
            scanTex.Apply();
            scanlines = CreateRaw("Scanlines", scanTex);

            noiseTex = new Texture2D(192, 108, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            noisePixels = new Color32[noiseTex.width * noiseTex.height];
            noise = CreateRaw("Noise", noiseTex);

            band = CreateImage("TrackingBand", trackingBandSprite);
            var brt = band.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(0f, 18f);

            if (rewindIcon != null)
            {
                icon = CreateImage("RewindIcon", rewindIcon);
                var irt = icon.rectTransform;
                irt.sizeDelta = rewindIcon.rect.size;
                irt.anchorMin = irt.anchorMax = new Vector2(0f, 1f);
                irt.pivot = new Vector2(0f, 1f);
                irt.anchoredPosition = new Vector2(24f, -24f);
                irt.localScale = Vector3.one * 4f;
            }
        }

        RawImage CreateRaw(string name, Texture tex)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(canvas.transform, false);
            var img = go.GetComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            Stretch(img.rectTransform);
            return img;
        }

        Image CreateImage(string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            Stretch(img.rectTransform);
            return img;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            weight = Mathf.MoveTowards(weight, target, dt * fadeSpeed);
            volume.weight = weight;
            canvas.enabled = weight > 0.001f;
            if (!canvas.enabled) return;

            // Scanline: ekran yüksekliği referans çözünürlükte kaç satırsa o kadar tekrar
            int rows = Mathf.Max(1, referenceHeight / 2);
            scanlines.uvRect = new Rect(0f, Time.unscaledTime * 3f, 1f, rows);
            scanlines.color = new Color(1f, 1f, 1f, scanlineAlpha * weight);

            // Statik parazit, saniyede ~30 kez yenilenir
            noiseTimer -= dt;
            if (noiseTimer <= 0f)
            {
                noiseTimer = 1f / 30f;
                for (int i = 0; i < noisePixels.Length; i++)
                {
                    byte v = (byte)Random.Range(0, 256);
                    noisePixels[i] = new Color32(v, v, v, 255);
                }
                noiseTex.SetPixels32(noisePixels);
                noiseTex.Apply(false);
            }
            noise.color = new Color(1f, 1f, 1f, noiseAlpha * weight);

            // Aşağı kayan VHS şeridi
            bandY -= dt * 0.9f;
            if (bandY < -0.2f) bandY = 1.2f;
            var brt = band.rectTransform;
            brt.anchorMin = new Vector2(0f, bandY);
            brt.anchorMax = new Vector2(1f, bandY);
            brt.sizeDelta = new Vector2(0f, Screen.height * 0.06f);
            band.color = new Color(1f, 1f, 1f, 0.12f * weight);

            if (icon != null) icon.enabled = Mathf.Repeat(Time.unscaledTime * 2f, 1f) > 0.35f;
        }
    }
}
