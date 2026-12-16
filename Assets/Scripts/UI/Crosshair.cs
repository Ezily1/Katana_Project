using UnityEngine;
using UnityEngine.InputSystem;

namespace KatanaGame
{
    /// <summary>Fareyi takip eden nişangah. Sistem imlecini gizler. Kendi çizdiğin nişangahı Sprite'a ver.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [DefaultExecutionOrder(100)]
    public class Crosshair : MonoBehaviour
    {
        public int pixelsPerUnit = 16;
        public bool hideSystemCursor = true;

        SpriteRenderer sr;
        Camera cam;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            sr.sortingOrder = 100;
            if (sr.sprite == null) sr.sprite = MakePlaceholder();
        }

        void OnEnable() { if (hideSystemCursor) Cursor.visible = false; }
        void OnDisable() { Cursor.visible = true; }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || Mouse.current == null) return;
            Vector2 p = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            p.x = Mathf.Round(p.x * pixelsPerUnit) / pixelsPerUnit;
            p.y = Mathf.Round(p.y * pixelsPerUnit) / pixelsPerUnit;
            transform.position = new Vector3(p.x, p.y, 0f);
        }

        Sprite MakePlaceholder()
        {
            const int s = 7;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    px[y * s + x] = (x == 3 || y == 3) && !(x == 3 && y == 3) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }
    }
}
