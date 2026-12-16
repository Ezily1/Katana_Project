using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KatanaGame
{
    /// <summary>
    /// Butonlara DOTween ile "juice": üstüne gelince büyür, basınca ezilir, tıklayınca punch yapar.
    /// Yazı rengi değişir, isteğe bağlı seçim oku görünür ve ses çalar.
    /// Panellere koyup Pop On Enable açarsan açılırken "pop" yaparak gelir.
    /// Bütün tween'ler unscaled time kullanır, oyun duraklatılınca (timeScale = 0) da çalışır.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [Header("Ölçek")]
        public float hoverScale = 1.12f;
        public float pressScale = 0.9f;
        public float scaleDuration = 0.12f;

        [Header("Tıklama punch (DOPunchScale)")]
        public float punchStrength = 0.25f;
        public float punchDuration = 0.3f;
        public int punchVibrato = 8;
        [Range(0f, 1f)] public float punchElasticity = 0.8f;

        [Tooltip("Kapalıysa fareye tepki vermez (paneller için: sabit dursun).")]
        public bool reactToPointer = true;

        [Header("Panel açılışı")]
        public bool popOnEnable;
        public float popFrom = 0.7f;
        public float popDuration = 0.35f;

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
            SetHover(false);
            rt.DOKill();
            if (popOnEnable)
            {
                rt.localScale = Vector3.one * popFrom;
                rt.DOScale(1f, popDuration).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            }
            else rt.localScale = Vector3.one;
        }

        void OnDisable() => rt.DOKill();

        bool Interactable()
        {
            var s = GetComponent<Selectable>();
            return s == null || s.IsInteractable();
        }

        void ScaleTo(float target, Ease ease)
        {
            rt.DOKill();
            rt.DOScale(target, scaleDuration).SetEase(ease).SetUpdate(true).SetLink(gameObject);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!reactToPointer || !Interactable()) return;
            hovered = true;
            ScaleTo(hoverScale, Ease.OutBack);
            SetHover(true);
            Play(hoverSound);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (!reactToPointer) return;
            hovered = false;
            ScaleTo(1f, Ease.OutQuad);
            SetHover(false);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!reactToPointer || !Interactable()) return;
            ScaleTo(pressScale, Ease.OutQuad);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!reactToPointer) return;
            ScaleTo(hovered ? hoverScale : 1f, Ease.OutBack);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!reactToPointer || !Interactable()) return;
            Punch();
            Play(clickSound);
        }

        /// <summary>Klavye/gamepad ile basılınca da çağrılabilir.</summary>
        public void Punch()
        {
            rt.DOKill();
            rt.localScale = Vector3.one * (hovered ? hoverScale : 1f);
            rt.DOPunchScale(Vector3.one * punchStrength, punchDuration, punchVibrato, punchElasticity)
              .SetUpdate(true).SetLink(gameObject);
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
                var go = new GameObject("UISound");
                DontDestroyOnLoad(go);
                sfx = go.AddComponent<AudioSource>();
                sfx.spatialBlend = 0f;
            }
            sfx.PlayOneShot(clip, GameSettings.SfxVolume);
        }
    }
}
