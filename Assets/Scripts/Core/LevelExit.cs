using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KatanaGame
{
    /// <summary>
    /// Level sonundaki kapı: oyuncu içine girince bir sonraki sahneyi açar
    /// (Level01 -> Level02 -> Level03 -> MainMenu). Kapı yavaşça yanıp söner.
    /// Trigger bir BoxCollider2D gerekir. Sahne Build Profiles listesinde olmalı.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class LevelExit : MonoBehaviour
    {
        [Tooltip("Oyuncu kapıya girince açılacak sahne.")]
        public string nextScene = "MainMenu";
        public float pulseAlpha = 0.6f;
        public float pulseDuration = 0.8f;

        bool used;

        void Start()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
                sr.DOFade(pulseAlpha, pulseDuration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (used || string.IsNullOrEmpty(nextScene)) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null || !player.IsAlive) return;
            used = true;
            SceneManager.LoadScene(nextScene);
        }
    }
}
