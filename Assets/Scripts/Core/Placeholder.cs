using System.Collections.Generic;
using UnityEngine;

namespace KatanaGame
{
    /// <summary>
    /// Sen çizimleri yapana kadar oyunun test edilebilmesi için düz renkli geçici sprite'lar üretir.
    /// Kendi sprite'ını Inspector'dan atadığında bunlar hiç kullanılmaz.
    /// </summary>
    public static class Placeholder
    {
        public const int PPU = 16;
        static readonly Dictionary<long, Sprite> cache = new Dictionary<long, Sprite>();

        /// <summary>w x h piksellik düz renk sprite. Pivot: alttan orta (bottom) ya da merkez.</summary>
        public static Sprite Rect(int w, int h, Color32 color, bool pivotBottom = false)
        {
            long key = ((long)w << 48) ^ ((long)h << 36) ^ ((long)color.r << 24) ^ ((long)color.g << 16) ^ ((long)color.b << 8) ^ color.a ^ (pivotBottom ? 1L << 62 : 0);
            if (cache.TryGetValue(key, out var s) && s != null) return s;

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = color;
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, w, h), pivotBottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f), PPU);
            s.name = "placeholder";
            cache[key] = s;
            return s;
        }

        /// <summary>Çizim yokken saldırı alanını kısa süre gösteren yarı saydam kutu.</summary>
        public static void FlashBox(Vector2 center, Vector2 size, float angleDeg, Color color, float duration = 0.08f)
        {
            var go = new GameObject("DebugHitbox");
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(0, 0, angleDeg));
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Rect(PPU, PPU, Color.white);
            sr.color = color;
            sr.sortingOrder = 40;
            Object.Destroy(go, duration);
        }
    }
}
