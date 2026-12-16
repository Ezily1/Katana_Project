using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace KatanaGame.EditorTools
{
    /// <summary>
    /// Menü: Katana > Levelleri Olustur. Assets/Scenes içine Level01, Level02, Level03 sahnelerini kurar.
    /// Zemin Assets/Art/Tilesets karolarıyla otomatik döşenir. Her levelin sonundaki kapı bir sonrakini açar:
    /// Level01 -> Level02 -> Level03 -> MainMenu. Build sırası: Splash, MainMenu, Level01, Level02, Level03.
    ///
    /// Ölçüler karo cinsinden (1 karo = 16 piksel). Oyuncu: zıplama 3.2, çift zıplama +2.5, atılma 3.2 karo.
    /// Bütün levellerin etrafı duvar + tavanla kapalı, dipsiz çukur yok (her çukurun tabanı var).
    /// </summary>
    public static class LevelBuilder
    {
        const string Dir = "Assets/Scenes/";
        const int Bottom = -6; // zeminin alt sınırı

        static readonly string[] BuildOrder =
        {
            Dir + "Splash.unity", Dir + "MainMenu.unity", Dir + "Level01.unity", Dir + "Level02.unity", Dir + "Level03.unity",
        };

        [MenuItem("Katana/Levelleri Olustur (Level01-03)")]
        public static void BuildAll()
        {
            if (!KatanaSetup.BuildScene(Dir + "Level01.unity", PaintLevel01, new Vector2(2, 0.5f), new[]
                {
                    new Vector2(12, 0.5f), new Vector2(38, 2.5f), new Vector2(60, 4.5f), new Vector2(66, 4.5f), new Vector2(80, 0.5f),
                }, new Vector2(86, 0), "Level02")) return;

            if (!KatanaSetup.BuildScene(Dir + "Level02.unity", PaintLevel02, new Vector2(2, 0.5f), new[]
                {
                    new Vector2(10, 0.5f), new Vector2(26, 20.5f), new Vector2(33, 20.5f), new Vector2(42, 16.5f),
                    new Vector2(52, 20.5f), new Vector2(66, 8.5f), new Vector2(72, 8.5f),
                }, new Vector2(77, 8), "Level03")) return;

            if (!KatanaSetup.BuildScene(Dir + "Level03.unity", PaintLevel03, new Vector2(2, 0.5f), new[]
                {
                    new Vector2(9, 0.5f), new Vector2(20, 0.5f), new Vector2(26, 0.5f), new Vector2(32, 0.5f), new Vector2(44, -2.5f),
                    new Vector2(54, 0.5f), new Vector2(58, 0.5f), new Vector2(64, 0.5f), new Vector2(70, 0.5f), new Vector2(63, 9.5f), new Vector2(76, 0.5f),
                }, new Vector2(81, 0), "MainMenu")) return;

            SetBuildOrder();
            Debug.Log("[Katana] 3 level hazır. Build sırası: " + string.Join(", ", BuildOrder));
        }

        static void SetBuildOrder()
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (var path in BuildOrder)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null) list.Add(new EditorBuildSettingsScene(path, true));
                else Debug.LogError("[Katana] Build listesine eklenemedi, sahne yok: " + path);
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ------------------------------------------------------------ çizim yardımcıları

        class Painter
        {
            readonly Tilemap ground, oneWay;
            readonly TileBase solid, plat;
            public Painter(Tilemap g, Tilemap o, TileBase s, TileBase p) { ground = g; oneWay = o; solid = s; plat = p; }

            public void Box(int x0, int y0, int x1, int y1)
            {
                for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) ground.SetTile(new Vector3Int(x, y, 0), solid);
            }

            public void Clear(int x0, int y0, int x1, int y1)
            {
                for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) ground.SetTile(new Vector3Int(x, y, 0), null);
            }

            /// <summary>x0..x1 arası zemin, üst yüzeyi top yüksekliğinde (oyuncu y = top'ta durur).</summary>
            public void Col(int x0, int x1, int top) => Box(x0, Bottom, x1, top - 1);

            /// <summary>Tek yönlü platform: altından zıplanır, üstüne basılır (S + Space ile inilir).</summary>
            public void Plat(int x0, int x1, int y)
            {
                for (int x = x0; x <= x1; x++) oneWay.SetTile(new Vector3Int(x, y, 0), plat);
            }

            /// <summary>Sol/sağ duvar ve tavanla kapalı alan.</summary>
            public void Frame(int left, int right, int ceiling)
            {
                Box(left - 4, Bottom, left - 1, ceiling + 2);
                Box(right + 1, Bottom, right + 4, ceiling + 2);
                Box(left - 4, ceiling, right + 4, ceiling + 2);
            }
        }

        // ------------------------------------------------------------ Level 01: koşu, zıplama, çift zıplama, platform

        static void PaintLevel01(Tilemap ground, Tilemap oneWay, TileBase solid, TileBase plat)
        {
            var p = new Painter(ground, oneWay, solid, plat);
            p.Frame(0, 89, 14);
            p.Col(0, 18, 0);    // başlangıç
            p.Col(19, 24, 2);   // 2 karo basamak: tek zıplama
            p.Col(25, 30, -3);  // tabanı olan çukur (5 karo: çift zıplama ya da duvar zıplaması ile çık)
            p.Col(31, 44, 2);
            p.Plat(35, 40, 5);  // tek yönlü platform
            p.Col(45, 52, 0);
            p.Col(53, 72, 4);   // 4 karo duvar: çift zıplama
            p.Col(73, 89, 0);   // çıkış alanı (kapı x = 86)
        }

        // ------------------------------------------------------------ Level 02: baca tırmanışı, üst koridor, iniş

        static void PaintLevel02(Tilemap ground, Tilemap oneWay, TileBase solid, TileBase plat)
        {
            var p = new Painter(ground, oneWay, solid, plat);
            p.Frame(0, 80, 28);
            p.Col(0, 20, 0);            // başlangıç + baca tabanı
            p.Box(15, 4, 16, 27);       // asılı duvar: altından (4 karo boşluk) bacaya girilir
            p.Box(21, Bottom, 60, 19);  // büyük blok: bacanın sağ duvarı, üstü koridor (yüzey 20)
            for (int i = 0; i < 6; i++) // bacada zikzak tek yönlü platformlar (3 karo arayla)
                p.Plat(i % 2 == 0 ? 17 : 18, i % 2 == 0 ? 19 : 20, 3 + i * 3);
            p.Clear(40, 16, 45, 19);    // üst koridorda 4 karo derin çukur
            p.Col(61, 80, 8);           // aşağı iniş alanı (kapı x = 77)
        }

        // ------------------------------------------------------------ Level 03: alçak koridor (atılan kesik), çukur, arena

        static void PaintLevel03(Tilemap ground, Tilemap oneWay, TileBase solid, TileBase plat)
        {
            var p = new Painter(ground, oneWay, solid, plat);
            p.Frame(0, 84, 14);
            p.Col(0, 12, 0);            // başlangıç
            p.Col(13, 40, 0);           // alçak koridor tabanı
            p.Box(13, 3, 40, 13);       // koridor tavanı (3 karo yükseklik)
            p.Col(41, 48, -3);          // 8 karo geniş, 3 karo derin çukur
            p.Col(49, 84, 0);           // arena
            p.Plat(55, 61, 4);
            p.Plat(66, 72, 4);
            p.Plat(60, 67, 8);          // kapı x = 81 -> MainMenu
        }
    }
}
