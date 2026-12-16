using UnityEngine;

namespace KatanaGame
{
    /// <summary>
    /// Elle çizdiğin efekt karelerini (slash, toz, kıvılcım, namlu alevi...) Animator kurmadan oynatır.
    /// Kullanım: boş GameObject -> SpriteRenderer + SpriteFX ekle -> Frames'e kareleri sırayla sürükle -> prefab yap.
    /// Sonra prefabı Player / Gun / Enemy üzerindeki ilgili FX alanına sürükle.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFX : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps = 24f;
        public bool loop;
        [Tooltip("Döngü değilse son kareden sonra kendini yok eder.")]
        public bool destroyOnEnd = true;
        [Tooltip("Zaman durdurma (hit stop) sırasında da oynasın mı?")]
        public bool useUnscaledTime;
        public int sortingOrder = 30;

        SpriteRenderer sr;
        float t;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            if (frames != null && frames.Length > 0) sr.sprite = frames[0];
        }

        void Update()
        {
            if (frames == null || frames.Length == 0) { if (destroyOnEnd) Destroy(gameObject); return; }
            t += (useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) * fps;
            int i = Mathf.FloorToInt(t);
            if (i >= frames.Length)
            {
                if (loop) { t %= frames.Length; i = Mathf.FloorToInt(t); }
                else { if (destroyOnEnd) Destroy(gameObject); return; }
            }
            sr.sprite = frames[i];
        }

        /// <summary>Prefab null ise hiçbir şey yapmaz, yani çizmediğin efektler oyunu bozmaz.</summary>
        public static SpriteFX Spawn(SpriteFX prefab, Vector2 position, float angleDeg = 0f, bool flipX = false, Transform parent = null, bool flipY = false)
        {
            if (prefab == null) return null;
            var fx = Instantiate(prefab, position, Quaternion.Euler(0, 0, angleDeg), parent);
            var sr = fx.GetComponent<SpriteRenderer>();
            sr.flipX = flipX;
            sr.flipY = flipY;
            return fx;
        }

        /// <summary>Yöne doğru dönmüş efekt (slash gibi). Sola bakarken baş aşağı görünmesin diye dikey çevirir.</summary>
        public static SpriteFX SpawnAimed(SpriteFX prefab, Vector2 position, Vector2 dir, Transform parent = null)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            return Spawn(prefab, position, angle, false, parent, dir.x < 0f);
        }
    }
}
