using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KatanaGame
{
    /// <summary>
    /// Butonlara "juice": üstüne gelince yaylanarak büyür, basınca ezilir, bırakınca zıplar.
    /// Yazı rengi değişir, isteğe bağlı seçim oku görünür ve ses çalar.
    /// Panellere koyup Pop On Enable açarsan açılırken "pop" yaparak gelir.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [Header("Yay (bounce)")]
        public float hoverScale = 1.12f;
        public float pressScale = 0.9f;
        public float stiffness = 450f;
        public float damping = 14f;
        [Tooltip("Üstüne gelince yaya verilen ekstra itki: büyükse daha çok sallanır.")]
        public float hoverKick = 3f;

        [Tooltip("Kapalıysa fareye tepki vermez (paneller için: sabit dursun).")]
        public bool reactToPointer = true;

        [Header("Panel açılışı")]
        public bool popOnEnable;
        public float popFrom = 0.7f;

        [Header("Görsel")]
        public Graphic tintTarget;
        public Color hoverColor = new Color(1f, 0.82f, 0.3f);
        [Tooltip("Üstüne gelince açılan obje (ör. elle çizilmiş seçim oku).")]
        public GameObject hoverIndicator;

        [Header("Ses (boş bırakılabilir)")]
        public AudioClip hoverSound;
        public AudioClip clickSound;

        RectTransform rt;
        Color normalColor = Color.white;
        float scale = 1f, velocity, target = 1f;
        bool hovered;
        static AudioSource sfx;

        void Awake()
        {
            rt = (RectTransform)transform;
            if (tintTarget != null) normalColor = tintTarget.color;
        }

        void OnEnable()
        {
            hovered = false;
            target = 1f;
            velocity = 0f;
            scale = popOnEnable ? popFrom : 1f;
            SetHover(false);
            rt.localScale = Vector3.one * scale;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            velocity += (target - scale) * stiffness * dt;
            velocity *= Mathf.Exp(-damping * dt);
            scale += velocity * dt;
            rt.localScale = new Vector3(scale, scale, 1f);
        }

        bool Interactable()
        {
            var s = GetComponent<Selectable>();
            return s == null || s.IsInteractable();
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!reactToPointer || !Interactable()) return;
            hovered = true;
            target = hoverScale;
            velocity += hoverKick;
            SetHover(true);
            Play(hoverSound);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (!reactToPointer) return;
            hovered = false;
            target = 1f;
            SetHover(false);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!reactToPointer || !Interactable()) return;
            target = pressScale;
            Play(clickSound);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!reactToPointer) return;
            target = hovered ? hoverScale : 1f;
            velocity += hoverKick * 1.5f; // bırakınca zıplasın
        }

        void SetHover(bool on)
        {
            if (tintTarget != null) tintTarget.color = on ? hoverColor : normalColor;
            if (hoverIndicator != null) hoverIndicator.SetActive(on);
        }

        static void Play(AudioClip clip)
        {
            if (clip == null) return;
            if (sfx == null)
            {
                var go = new GameObject("[UISound]");
                DontDestroyOnLoad(go);
                sfx = go.AddComponent<AudioSource>();
                sfx.spatialBlend = 0f;
            }
            sfx.PlayOneShot(clip, GameSettings.SfxVolume);
        }
    }
}
