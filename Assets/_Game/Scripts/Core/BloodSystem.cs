using System.Collections.Generic;
using UnityEngine;

namespace KatanaGame
{
    /// <summary>
    /// Yüzeylere yapışan kan. Damlalar fizikle uçar, zemine/duvara/tavana çarpınca orada kalır
    /// (leke olur). Tavana yapışanlar bazen aşağı damlar. Duvara yapışanlar biraz aşağı süzülür.
    ///
    /// Çizim: dropletSprites (uçan damla 1-3 px), floorSplatSprites (yerde yatay leke),
    /// wallSplatSprites (duvarda dikey leke). Boşsa düz renkli piksel kullanılır.
    /// Sahneye eklemezsen ilk kanda kendini oluşturur.
    /// </summary>
    public class BloodSystem : MonoBehaviour
    {
        public static BloodSystem Instance { get; private set; }

        [Header("Elle çizilecek sprite'lar (boş bırakılabilir)")]
        public Sprite[] dropletSprites;
        public Sprite[] floorSplatSprites;
        public Sprite[] wallSplatSprites;
        public Sprite[] ceilingSplatSprites;

        [Header("Renk (sprite yoksa)")]
        public Color32[] colors =
        {
            new Color32(150, 10, 20, 255),
            new Color32(120, 5, 15, 255),
            new Color32(185, 25, 30, 255),
            new Color32(90, 0, 10, 255),
        };

        [Tooltip("Açıksa çizdiğin sprite'lar da yukarıdaki renklerle boyanır (beyaz/gri çizdiysen işine yarar).")]
        public bool tintDrawnSprites;

        [Header("Ayarlar")]
        public int maxStuck = 2000;
        public int maxFlying = 500;
        public float gravity = 45f;
        public float drag = 0.6f;
        [Range(0f, 1f)] public float ceilingDripChance = 0.15f;
        public float wallSlideDistance = 0.4f;
        public int pixelsPerUnit = 16;
        public int sortingOrder = 5;
        public LayerMask surfaceMask;
        public LayerMask oneWayMask;

        class Drop
        {
            public Transform t;
            public SpriteRenderer sr;
            public Vector2 pos, vel;
            public float life, slideLeft;
            public bool stuck;
        }

        readonly List<Drop> flying = new List<Drop>();
        readonly List<Drop> sliding = new List<Drop>();
        readonly Queue<Drop> stuck = new Queue<Drop>();
        readonly Stack<Drop> pool = new Stack<Drop>();

        static BloodSystem Get()
        {
            if (Instance == null)
            {
                Instance = FindAnyObjectByType<BloodSystem>();
                if (Instance == null) Instance = new GameObject("[BloodSystem]").AddComponent<BloodSystem>();
            }
            return Instance;
        }

        void Awake()
        {
            Instance = this;
            if (surfaceMask == 0) surfaceMask = GameLayers.AllSurfaces;
            if (oneWayMask == 0) oneWayMask = GameLayers.Platforms;
        }

        /// <summary>Kan püskürt. dir: vuruş yönü, spreadDeg: koni açısı.</summary>
        public static void Spray(Vector2 position, Vector2 dir, int count, float speed = 11f, float spreadDeg = 40f)
        {
            Get().SprayInternal(position, dir, count, speed, spreadDeg);
        }

        void SprayInternal(Vector2 position, Vector2 dir, int count, float speed, float spreadDeg)
        {
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
            dir.Normalize();
            float baseAngle = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < count && flying.Count < maxFlying; i++)
            {
                float a = baseAngle + Random.Range(-spreadDeg, spreadDeg) * Mathf.Deg2Rad;
                float s = speed * Random.Range(0.3f, 1.2f);
                var d = Take();
                d.pos = position + Random.insideUnitCircle * 0.15f;
                d.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s + Vector2.up * Random.Range(0f, 3f);
                SetSprite(d, dropletSprites, 1, Random.value < 0.3f ? 2 : 1);
                d.sr.flipX = false;
                flying.Add(d);
            }
        }

        Drop Take()
        {
            Drop d = pool.Count > 0 ? pool.Pop() : null;
            if (d == null)
            {
                var go = new GameObject("blood");
                go.transform.SetParent(transform, false);
                d = new Drop { t = go.transform, sr = go.AddComponent<SpriteRenderer>() };
                d.sr.sortingOrder = sortingOrder;
            }
            d.t.gameObject.SetActive(true);
            d.sr.color = colors.Length > 0 ? (Color)colors[Random.Range(0, colors.Length)] : Color.red;
            d.life = 0f;
            d.stuck = false;
            d.slideLeft = 0f;
            return d;
        }

        void Release(Drop d)
        {
            d.t.gameObject.SetActive(false);
            pool.Push(d);
        }

        void SetSprite(Drop d, Sprite[] arr, int fallbackW, int fallbackH)
        {
            if (arr != null && arr.Length > 0)
            {
                d.sr.sprite = arr[Random.Range(0, arr.Length)];
                if (!tintDrawnSprites) d.sr.color = Color.white; // kendi renklerinle çizdiysen boyama
            }
            else d.sr.sprite = Placeholder.Rect(fallbackW, fallbackH, Color.white);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var d = flying[i];
                d.life += dt;
                d.vel.y -= gravity * dt;
                d.vel.x *= 1f - drag * dt;
                Vector2 step = d.vel * dt;
                float len = step.magnitude;

                if (len > 0f)
                {
                    var hit = Physics2D.Raycast(d.pos, step / len, len, surfaceMask);
                    bool ignore = hit && d.vel.y > 0f && ((1 << hit.collider.gameObject.layer) & oneWayMask) != 0;
                    if (hit && !ignore)
                    {
                        Stick(d, hit);
                        flying.RemoveAt(i);
                        continue;
                    }
                }

                d.pos += step;
                SetPos(d);
                if (d.life > 4f) { flying.RemoveAt(i); Release(d); }
            }

            // Duvarda aşağı süzülen lekeler
            for (int i = sliding.Count - 1; i >= 0; i--)
            {
                var d = sliding[i];
                float m = Mathf.Min(d.slideLeft, dt * 0.5f);
                d.slideLeft -= m;
                d.pos.y -= m;
                SetPos(d);
                if (d.slideLeft <= 0f) sliding.RemoveAt(i);
            }
        }

        void Stick(Drop d, RaycastHit2D hit)
        {
            d.stuck = true;
            Vector2 n = hit.normal;
            float px = 1f / pixelsPerUnit;
            d.pos = hit.point + n * px * 0.5f;

            if (n.y > 0.5f) SetSprite(d, floorSplatSprites, Random.Range(1, 4), 1);
            else if (n.y < -0.5f)
            {
                SetSprite(d, ceilingSplatSprites != null && ceilingSplatSprites.Length > 0 ? ceilingSplatSprites : floorSplatSprites, Random.Range(1, 3), 1);
                if (Random.value < ceilingDripChance)
                    SprayInternal(d.pos + Vector2.down * px, Vector2.down, 1, 0.5f, 5f); // tavandan damla
            }
            else
            {
                SetSprite(d, wallSplatSprites, 1, Random.Range(1, 4));
                d.sr.flipX = n.x < 0f;
                if (Random.value < 0.4f)
                {
                    d.slideLeft = Random.Range(0f, wallSlideDistance);
                    sliding.Add(d);
                }
            }
            SetPos(d);

            stuck.Enqueue(d);
            while (stuck.Count > maxStuck)
            {
                var old = stuck.Dequeue();
                sliding.Remove(old);
                Release(old);
            }
        }

        void SetPos(Drop d)
        {
            // Piksel ızgarasına oturt: kan hep tam piksel üstünde dursun
            float x = Mathf.Round(d.pos.x * pixelsPerUnit) / pixelsPerUnit;
            float y = Mathf.Round(d.pos.y * pixelsPerUnit) / pixelsPerUnit;
            d.t.position = new Vector3(x, y, 0f);
        }

        /// <summary>Bölüm yeniden başlarken tüm lekeleri temizle.</summary>
        public static void Clear()
        {
            if (Instance == null) return;
            var s = Instance;
            foreach (var d in s.flying) s.Release(d);
            while (s.stuck.Count > 0) s.Release(s.stuck.Dequeue());
            s.flying.Clear();
            s.sliding.Clear();
        }
    }
}
