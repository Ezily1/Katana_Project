using DG.Tweening;
using UnityEngine;

namespace KatanaGame
{
    /// <summary>
    /// Başlığın yavaşça "nefes almasını" sağlar: DOScale + Yoyo, sonsuz döngü.
    /// Objenin pivotu ortada olmalı, yoksa köşeden büyür.
    /// </summary>
    public class TitleBreathe : MonoBehaviour
    {
        [Tooltip("Nefes alırken ulaşılan ölçek.")]
        public float breatheScale = 1.06f;
        [Tooltip("Bir nefesin (büyüme) süresi, saniye.")]
        public float duration = 1.6f;
        public Ease ease = Ease.InOutSine;

        Vector3 baseScale;

        void Awake() => baseScale = transform.localScale;

        void OnEnable()
        {
            transform.localScale = baseScale;
            transform.DOScale(baseScale * breatheScale, duration)
                .SetEase(ease)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        void OnDisable() => transform.DOKill();
    }
}
