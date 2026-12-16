using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KatanaGame
{
    /// <summary>
    /// Splash / yükleme ekranı: logo büyüyerek ve belirerek gelir, yükleme çubuğu dolar, çubuk ve logo punch yapar,
    /// sonra ana menü açılır. Referanslar "Katana > Splash Sahnesi Olustur" ile otomatik bağlanır.
    /// </summary>
    public class SplashScreen : MonoBehaviour
    {
        [Tooltip("Splash bitince açılacak sahne (Build Profiles > Scene List'te olmalı).")]
        public string nextScene = "MainMenu";

        public RectTransform logo;
        public RectTransform loadingBar;
        [Tooltip("Image Type: Filled, Fill Method: Horizontal")]
        public Image loadingFill;
        public CanvasGroup fadeGroup;

        public float logoInDuration = 0.5f;
        public float fillDuration = 1.6f;
        public float holdAfterFill = 0.35f;
        public float fadeOutDuration = 0.3f;

        void Start()
        {
            Time.timeScale = 1f;
            loadingFill.fillAmount = 0f;
            logo.localScale = Vector3.one * 0.3f;
            var logoGroup = logo.GetComponent<CanvasGroup>();
            if (logoGroup == null) logoGroup = logo.gameObject.AddComponent<CanvasGroup>();
            logoGroup.alpha = 0f;
            if (fadeGroup != null) fadeGroup.alpha = 1f;

            DOTween.Sequence()
                .Append(logo.DOScale(1f, logoInDuration).SetEase(Ease.OutBack))
                .Join(logoGroup.DOFade(1f, logoInDuration))
                .Append(DOTween.To(() => loadingFill.fillAmount, v => loadingFill.fillAmount = v, 1f, fillDuration).SetEase(Ease.InOutQuad))
                .Append(loadingBar.DOPunchScale(Vector3.one * 0.15f, 0.3f, 8, 0.8f))
                .Join(logo.DOPunchScale(Vector3.one * 0.2f, 0.3f, 8, 0.8f))
                .AppendInterval(holdAfterFill)
                .Append(FadeOut())
                .OnComplete(() => SceneManager.LoadScene(nextScene))
                .SetLink(gameObject);
        }

        Tween FadeOut() => fadeGroup == null
            ? DOVirtual.DelayedCall(0f, () => { })
            : fadeGroup.DOFade(0f, fadeOutDuration);
    }
}
