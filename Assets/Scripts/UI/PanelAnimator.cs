using System;
using DG.Tweening;
using UnityEngine;

namespace KatanaGame
{
    /// <summary>
    /// Paneli DOTween ile açar/kapatır: açılırken küçükten büyüyüp belirir (pop + fade),
    /// kapanırken daha hızlı küçülüp kaybolur. Unscaled time kullanır (Pause menüsünde de çalışır).
    /// </summary>
    public class PanelAnimator : MonoBehaviour
    {
        public float showDuration = 0.3f;
        public float hideDuration = 0.15f;
        [Tooltip("Açılırken başladığı / kapanırken küçüldüğü ölçek.")]
        public float fromScale = 0.8f;

        CanvasGroup group;
        Sequence seq;

        CanvasGroup Group
        {
            get
            {
                if (group == null) group = GetComponent<CanvasGroup>();
                if (group == null) group = gameObject.AddComponent<CanvasGroup>();
                return group;
            }
        }

        public void Show()
        {
            gameObject.SetActive(true);
            seq?.Kill();
            var g = Group;
            g.alpha = 0f;
            g.interactable = g.blocksRaycasts = true;
            transform.localScale = Vector3.one * fromScale;

            seq = DOTween.Sequence()
                .Join(g.DOFade(1f, showDuration * 0.7f))
                .Join(transform.DOScale(1f, showDuration).SetEase(Ease.OutBack))
                .SetUpdate(true).SetLink(gameObject);
        }

        public void Hide(Action onHidden = null)
        {
            if (!gameObject.activeSelf) { onHidden?.Invoke(); return; }
            seq?.Kill();
            var g = Group;
            g.interactable = g.blocksRaycasts = false;

            seq = DOTween.Sequence()
                .Join(g.DOFade(0f, hideDuration))
                .Join(transform.DOScale(fromScale, hideDuration).SetEase(Ease.InQuad))
                .SetUpdate(true).SetLink(gameObject)
                .OnComplete(() =>
                {
                    gameObject.SetActive(false);
                    transform.localScale = Vector3.one;
                    onHidden?.Invoke();
                });
        }

        /// <summary>Animasyonsuz anında aç/kapat (sahne açılışı için).</summary>
        public void SetVisibleInstant(bool visible)
        {
            seq?.Kill();
            var g = Group;
            g.alpha = visible ? 1f : 0f;
            g.interactable = g.blocksRaycasts = visible;
            transform.localScale = Vector3.one;
            gameObject.SetActive(visible);
        }
    }
}
