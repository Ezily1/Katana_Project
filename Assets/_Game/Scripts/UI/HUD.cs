using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KatanaGame
{
    /// <summary>
    /// Basit oyun içi arayüz: can, mermi, silah dolum çubuğu, geri sarma çubuğu.
    /// Arayüzü çalışma anında kendisi kurar; sen sadece çizdiğin sprite'ları alanlara sürükle.
    /// Tam sayı ölçekleme kullanır (216 piksel yüksekliğe göre), bu yüzden piksel çizimin bulanıklaşmaz.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [Header("Elle çizilecek sprite'lar (boşsa düz kutular)")]
        public Sprite healthFull;
        public Sprite healthEmpty;
        public Sprite bulletFull;
        public Sprite bulletEmpty;
        public Sprite barBackground;
        public Sprite barFill;
        public Sprite rewindIcon;
        public Sprite gunIcon;

        [Header("Yerleşim (oyun pikseli)")]
        public int referenceHeight = 216;
        public Vector2Int margin = new Vector2Int(6, 6);

        PlayerController player;
        PlayerGun gun;
        TimeRewind rewind;
        CanvasScaler scaler;
        RectTransform root;
        readonly List<Image> hearts = new List<Image>();
        readonly List<Image> bullets = new List<Image>();
        Image reloadFill, rewindFill;

        void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                gun = player.GetComponent<PlayerGun>();
                rewind = player.GetComponent<TimeRewind>();
            }
            Build();
            if (player != null) player.HealthChanged += (h, m) => RefreshHearts();
            RefreshHearts();
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            canvas.pixelPerfect = true;
            scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            gameObject.AddComponent<GraphicRaycaster>();

            root = NewRect("Root", transform);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(margin.x, -margin.y);

            int y = 0;
            if (player != null)
            {
                for (int i = 0; i < player.maxHealth; i++)
                    hearts.Add(NewImage("Heart" + i, root, healthFull, new Vector2(i * 10, -y), new Vector2(8, 8), new Color32(220, 40, 60, 255)));
                y += 11;
            }

            if (gun != null)
            {
                if (gunIcon != null) NewImage("GunIcon", root, gunIcon, new Vector2(0, -y), Vector2.zero, Color.white);
                int x0 = gunIcon != null ? Mathf.CeilToInt(gunIcon.rect.width) + 3 : 0;
                for (int i = 0; i < gun.magazineSize; i++)
                    bullets.Add(NewImage("Bullet" + i, root, bulletFull, new Vector2(x0 + i * 5, -y), new Vector2(3, 7), new Color32(255, 220, 120, 255)));
                y += 9;
                reloadFill = NewBar("Reload", new Vector2(0, -y), new Color32(255, 220, 120, 255));
                y += 6;
            }

            if (rewind != null)
            {
                int x0 = 0;
                if (rewindIcon != null) { NewImage("RewindIcon", root, rewindIcon, new Vector2(0, -y), Vector2.zero, Color.white); x0 = Mathf.CeilToInt(rewindIcon.rect.width) + 3; }
                rewindFill = NewBar("Rewind", new Vector2(x0, -y), new Color32(120, 200, 255, 255));
            }
        }

        Image NewBar(string name, Vector2 pos, Color fillColor)
        {
            NewImage(name + "Bg", root, barBackground, pos, new Vector2(40, 3), new Color32(40, 40, 50, 255));
            var fill = NewImage(name + "Fill", root, barFill != null ? barFill : Placeholder.Rect(4, 4, Color.white), pos, new Vector2(40, 3), fillColor);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            return fill;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        Image NewImage(string name, RectTransform parent, Sprite sprite, Vector2 pos, Vector2 size, Color placeholderColor)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            if (sprite != null) { img.sprite = sprite; rt.sizeDelta = sprite.rect.size; } // 1 sprite pikseli = 1 arayüz pikseli
            else { img.color = placeholderColor; rt.sizeDelta = size; }
            return img;
        }

        void RefreshHearts()
        {
            if (player == null) return;
            for (int i = 0; i < hearts.Count; i++)
            {
                bool full = i < player.Health;
                if (healthFull != null) hearts[i].sprite = full ? healthFull : (healthEmpty != null ? healthEmpty : healthFull);
                var c = hearts[i].color;
                c.a = full || healthEmpty != null ? 1f : 0.25f;
                hearts[i].color = c;
            }
        }

        void Update()
        {
            // Tam sayı ölçek: 1080p'de 5x, 720p'de 3x...
            scaler.scaleFactor = Mathf.Max(1, Mathf.FloorToInt(Screen.height / (float)referenceHeight));

            if (gun != null)
            {
                for (int i = 0; i < bullets.Count; i++)
                {
                    bool full = i < gun.Ammo;
                    if (bulletFull != null) bullets[i].sprite = full ? bulletFull : (bulletEmpty != null ? bulletEmpty : bulletFull);
                    var c = bullets[i].color;
                    c.a = full || bulletEmpty != null ? 1f : 0.25f;
                    bullets[i].color = c;
                }
                reloadFill.fillAmount = gun.Reloading ? gun.ReloadProgress : 1f;
            }
            if (rewindFill != null) rewindFill.fillAmount = rewind.Charge;
        }
    }
}
