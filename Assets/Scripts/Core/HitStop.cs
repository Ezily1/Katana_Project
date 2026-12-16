using System.Collections;
using UnityEngine;

namespace KatanaGame
{
    /// <summary>Vuruş anında oyunu çok kısa dondurur (vuruşa "ağırlık" verir).</summary>
    public class HitStop : MonoBehaviour
    {
        static HitStop instance;
        float until;
        bool running;

        public static void Do(float seconds)
        {
            if (seconds <= 0f) return;
            if (instance == null)
            {
                instance = new GameObject("[HitStop]").AddComponent<HitStop>();
                DontDestroyOnLoad(instance.gameObject);
            }
            instance.until = Mathf.Max(instance.until, Time.unscaledTime + seconds);
            if (!instance.running) instance.StartCoroutine(instance.Run());
        }

        IEnumerator Run()
        {
            running = true;
            float prev = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            while (Time.unscaledTime < until) yield return null;
            Time.timeScale = prev;
            running = false;
        }
    }
}
