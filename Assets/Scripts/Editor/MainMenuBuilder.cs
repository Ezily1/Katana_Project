using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace KatanaGame.EditorTools
{
    /// <summary>
    /// Menü: Katana > Ana Menu Olustur. MainMenu sahnesini kurar (384x216 piksel tasarım alanı).
    /// Kurduktan sonra her şeyi sahnede elle taşıyabilir, Image'lara kendi sprite'larını verebilirsin.
    /// Tekrar çalıştırırsan MainMenu.unity'nin üzerine yazar.
    /// </summary>
    public static class MainMenuBuilder
    {
        const string ScenePath = "Assets/Scenes/MainMenu.unity";
        static readonly Color ButtonColor = new Color32(40, 34, 60, 255);
        static readonly Color PanelColor = new Color32(20, 18, 32, 235);
        static Font font, smallFont; // 5x7 (boyut 10) ve 3x5 (boyut 8)

        [MenuItem("Katana/Ana Menu Olustur")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            font = PixelFontBuilder.GetOrCreate(); // piksel font: boyut 10 = 1x, 20 = 2x, 30 = 3x
            smallFont = PixelFontBuilder.GetOrCreateSmall(); // küçük piksel font: boyut 8
            MakeUISprites(); // sahne açıldıktan sonra (NewScene önceki asset'leri bellekten atar)

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(10, 9, 16, 255);
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvasGo.AddComponent<CanvasScaler>().referencePixelsPerUnit = 16; // PPU 16 sprite: 1 piksel = 1 arayüz pikseli
            canvasGo.AddComponent<PixelCanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();
            var menu = canvasGo.AddComponent<MainMenu>();

            // 384x216 tasarım alanı, ekranın ortasında
            var screen = new GameObject("Screen", typeof(RectTransform)).GetComponent<RectTransform>();
            screen.SetParent(canvasGo.transform, false);
            screen.sizeDelta = new Vector2(384, 216);

            ApplyBackground(Img(screen, "Background", 0, 0, 384, 216, new Color32(18, 16, 28, 255)));

            // ---- ana panel
            var main = Panel(screen, "MainPanel", 0, 0, 384, 216, Color.clear, false);
            var title = Txt(main, "Title", 0, 34, 384, 40, null, "KATANA", 30, TextAnchor.MiddleCenter);
            title.rectTransform.pivot = new Vector2(0.5f, 0.5f); // ortadan nefes alsın
            title.rectTransform.anchoredPosition = new Vector2(192, -54);
            title.gameObject.AddComponent<TitleBreathe>();
            menu.playButton = Btn(main, "PlayButton", 142, 100, 100, 18, "play", true);
            menu.settingsButton = Btn(main, "SettingsButton", 142, 122, 100, 18, "settings", true);
            menu.aboutButton = Btn(main, "AboutButton", 142, 144, 100, 18, "about", true);
            menu.quitButton = Btn(main, "QuitButton", 142, 166, 100, 18, "quit", true);

            // ---- ayarlar paneli
            var settings = Panel(screen, "SettingsPanel", 16, 8, 352, 200, PanelColor, true);
            string[] tabKeys = { "controls", "audio", "language" };
            for (int i = 0; i < 3; i++)
            {
                menu.tabs[i] = Btn(settings, "Tab_" + tabKeys[i], 16 + i * 110, 6, 100, 16, tabKeys[i], false);
                menu.pages[i] = new GameObject("Page_" + tabKeys[i], typeof(RectTransform));
                Place(menu.pages[i].GetComponent<RectTransform>(), settings, 16, 30, 320, 140);
            }

            // Controls
            var ctrl = menu.pages[0].transform;
            Txt(ctrl, "ResolutionLabel", 0, 0, 120, 12, "resolution", null, 8);
            menu.resolutionPrev = Btn(ctrl, "ResPrev", 130, 0, 14, 12, null, true, "<");
            menu.resolutionText = Txt(ctrl, "ResolutionValue", 146, 0, 100, 12, null, "1920 x 1080", 8, TextAnchor.MiddleCenter);
            menu.resolutionNext = Btn(ctrl, "ResNext", 248, 0, 14, 12, null, true, ">");
            Txt(ctrl, "BrightnessLabel", 0, 16, 120, 12, "brightness", null, 8);
            menu.brightnessSlider = Sld(ctrl, "BrightnessSlider", 130, 17, 132);

            var actions = (GameAction[])System.Enum.GetValues(typeof(GameAction));
            var rows = new List<MainMenu.RebindRow>();
            for (int i = 0; i < actions.Length; i++)
            {
                int col = i < 5 ? 0 : 1, row = i < 5 ? i : i - 5;
                float x = col * 165, y = 34 + row * 14;
                Txt(ctrl, "Label_" + actions[i], x, y, 90, 12, "act_" + actions[i], null, 8);
                var b = Btn(ctrl, "Key_" + actions[i], x + 92, y, 64, 12, null, true, "-");
                rows.Add(new MainMenu.RebindRow { action = actions[i], button = b, keyText = b.GetComponentInChildren<Text>() });
            }
            menu.rebindRows = rows.ToArray();
            menu.resetKeysButton = Btn(ctrl, "ResetKeys", 165, 90, 156, 12, "reset_keys", true);

            // Audio
            var audio = menu.pages[1].transform;
            Txt(audio, "MasterLabel", 0, 10, 120, 12, "master", null, 8);
            menu.masterSlider = Sld(audio, "MasterSlider", 130, 11, 170);
            Txt(audio, "SfxLabel", 0, 30, 120, 12, "sfx", null, 8);
            menu.sfxSlider = Sld(audio, "SfxSlider", 130, 31, 170);
            Txt(audio, "MusicLabel", 0, 50, 120, 12, "music", null, 8);
            menu.musicSlider = Sld(audio, "MusicSlider", 130, 51, 170);

            // Language
            var lang = menu.pages[2].transform;
            menu.englishButton = Btn(lang, "EnglishButton", 110, 10, 100, 18, null, false, "English");
            menu.turkishButton = Btn(lang, "TurkishButton", 110, 34, 100, 18, null, false, "Türkçe");

            menu.settingsBackButton = Btn(settings, "BackButton", 126, 176, 100, 16, "back", true);

            // ---- hakkında paneli
            var about = Panel(screen, "AboutPanel", 72, 48, 240, 120, PanelColor, true);
            Txt(about, "AboutTitle", 0, 6, 240, 16, "about", null, 20, TextAnchor.MiddleCenter);
            Txt(about, "MadeByLabel", 0, 30, 240, 12, "made_by", null, 10, TextAnchor.MiddleCenter);
            Txt(about, "Name", 0, 42, 240, 12, null, "YİĞİT DUTAR", 10, TextAnchor.MiddleCenter);
            Txt(about, "StudentNoLabel", 0, 60, 240, 12, "student_no", null, 10, TextAnchor.MiddleCenter);
            Txt(about, "StudentNo", 0, 72, 240, 12, null, "240404020", 10, TextAnchor.MiddleCenter);
            menu.aboutBackButton = Btn(about, "BackButton", 70, 98, 100, 16, "back", true);

            menu.mainPanel = main.gameObject;
            menu.settingsPanel = settings.gameObject;
            menu.aboutPanel = about.gameObject;
            for (int i = 1; i < 3; i++) menu.pages[i].SetActive(false);
            settings.gameObject.SetActive(false);
            about.gameObject.SetActive(false);

            // Play'in açacağı sahne
            string level = FindScene("Game") ?? FindScene("TestLevel2");
            menu.playScene = level != null ? System.IO.Path.GetFileNameWithoutExtension(level) : "";

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildScenes(level);
            Selection.activeGameObject = canvasGo;
            Debug.Log("[Katana] Ana menü hazır: " + ScenePath + " (Play açılacak sahne: " + menu.playScene + ")");
        }

        const string BackgroundPath = "Assets/Art/UI/UI_Background_Menu.png";
        const string BackgroundMatPath = "Assets/Art/Materials/MenuBackground.mat";

        /// <summary>Var olan MainMenu sahnesindeki arkaplanı günceller (resmi değiştirince tekrar çalıştır).</summary>
        [MenuItem("Katana/Ana Menu Arkaplanini Uygula")]
        public static void ApplyBackgroundToScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var bg = GameObject.Find("Canvas/Screen/Background");
            if (bg == null) { Debug.LogError("[Katana] MainMenu sahnesinde Canvas/Screen/Background yok."); return; }
            ApplyBackground(bg.GetComponent<Image>());
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Katana] Ana menü arkaplanı uygulandı.");
        }

        static void ApplyBackground(Image img)
        {
            var imp = AssetImporter.GetAtPath(BackgroundPath) as TextureImporter;
            if (imp == null) return; // resim yoksa düz renk kalır

            // Piksel çizim ayarları
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();

            var mat = AssetDatabase.LoadAssetAtPath<Material>(BackgroundMatPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Katana/UIPincushion"));
                AssetDatabase.CreateAsset(mat, BackgroundMatPath);
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            img.sprite = sprite;
            img.color = Color.white;
            img.type = Image.Type.Simple;
            img.material = mat;
            img.raycastTarget = false;

            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = sprite.rect.size; // 1 resim pikseli = 1 arayüz pikseli
            var mb = img.GetComponent<MenuBackground>();
            if (mb == null) mb = img.gameObject.AddComponent<MenuBackground>();
            // Resim görünen alandan (216) uzunsa alt kısmını göster (karakter + çimen), kenarda fare payı bırak
            mb.basePosition = new Vector2(0f, Mathf.Max(0f, (sprite.rect.height - 216f) / 2f - mb.mouseRange.y - 2f));
            rt.anchoredPosition = mb.basePosition;
        }

        // ------------------------------------------------------------ piksel-art arayüz sprite'ları
        // Assets/Art/UI içine PNG olarak yazılır. Kendi çizimini aynı isimle üzerine
        // kaydedebilir ya da Inspector'dan değiştirebilirsin. 9-slice kenarları import ayarında hazır.

        const string UIDir = "Assets/Art/UI";
        static Sprite sprButton, sprHover, sprPressed, sprPanel, sprTrack, sprFill, sprHandle;
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 Outline = new Color32(13, 10, 20, 255);
        static readonly Color32 Moon = new Color32(230, 217, 160, 255);   // arkaplandaki ayın rengi

        static Color32 C(byte r, byte g, byte b, byte a = 255) => new Color32(r, g, b, a);

        // Yuvarlatılmış köşe, dış çizgi, üstte ışık, altta gölge
        static Color32 Bevel(int x, int y, int w, int h, Color32 outline, Color32 fill, Color32 top, Color32 bottom)
        {
            bool ex = x == 0 || x == w - 1, ey = y == 0 || y == h - 1;
            if (ex && ey) return Clear;
            if (ex || ey) return outline;
            if (y == h - 2) return top;
            if (y == 1) return bottom;
            return fill;
        }

        static Color32 PanelPixel(int x, int y)
        {
            const int s = 24;
            bool ex = x == 0 || x == s - 1, ey = y == 0 || y == s - 1;
            if (ex && ey) return Clear;
            if (ex || ey) return Outline;
            bool corner = (x == 3 || x == s - 4) && (y == 3 || y == s - 4);
            if (corner) return Moon; // köşe perçinleri
            bool inset = ((x == 2 || x == s - 3) && y >= 2 && y <= s - 3) || ((y == 2 || y == s - 3) && x >= 2 && x <= s - 3);
            return inset ? C(77, 61, 107) : C(25, 19, 36, 245);
        }

        static void MakeUISprites()
        {
            var b4 = new Vector4(4, 4, 4, 4);
            sprButton = KatanaSetup.MakeSprite("UI_Button", 16, 16, false, (x, y) => Bevel(x, y, 16, 16, Outline, C(46, 36, 66), C(77, 61, 107), C(28, 21, 41)), UIDir, b4);
            sprHover = KatanaSetup.MakeSprite("UI_Button_Hover", 16, 16, false, (x, y) => Bevel(x, y, 16, 16, Moon, C(61, 47, 88), C(107, 85, 144), C(40, 30, 58)), UIDir, b4);
            sprPressed = KatanaSetup.MakeSprite("UI_Button_Pressed", 16, 16, false, (x, y) => Bevel(x, y, 16, 16, Moon, C(35, 27, 51), C(20, 15, 30), C(35, 27, 51)), UIDir, b4);
            sprPanel = KatanaSetup.MakeSprite("UI_Panel", 24, 24, false, PanelPixel, UIDir, new Vector4(6, 6, 6, 6));
            var b3 = new Vector4(3, 2, 3, 2);
            sprTrack = KatanaSetup.MakeSprite("UI_Slider_Track", 8, 6, false, (x, y) => Bevel(x, y, 8, 6, Outline, C(28, 21, 41), C(20, 15, 30), C(46, 36, 66)), UIDir, b3);
            sprFill = KatanaSetup.MakeSprite("UI_Slider_Fill", 8, 6, false, (x, y) => Bevel(x, y, 8, 6, Outline, C(224, 195, 90), C(245, 227, 154), C(170, 140, 60)), UIDir, b3);
            sprHandle = KatanaSetup.MakeSprite("UI_Slider_Handle", 6, 10, false, (x, y) => Bevel(x, y, 6, 10, Outline, Moon, C(255, 250, 220), C(170, 160, 120)), UIDir);
        }

        static void SetSprite(Image img, Sprite s, Image.Type type)
        {
            img.sprite = s;
            img.type = type;
            img.color = Color.white;
        }

        // ------------------------------------------------------------ yardımcılar

        static void Place(RectTransform rt, Transform parent, float x, float y, float w, float h)
        {
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f); // sol üst köşeden piksel konumu
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static Image Img(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Place(go.GetComponent<RectTransform>(), parent, x, y, w, h);
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color, bool pop)
        {
            var img = Img(parent, name, x, y, w, h, color);
            img.raycastTarget = color.a > 0f;
            var rt = img.rectTransform;
            rt.pivot = new Vector2(0.5f, 0.5f); // ortadan büyüsün
            rt.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
            if (pop) // çerçeveli pencere (Settings, About)
            {
                img.sprite = sprPanel;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            img.gameObject.AddComponent<CanvasGroup>();
            img.gameObject.AddComponent<PanelAnimator>(); // açılış: pop + fade, kapanış: daha hızlı küçül + kaybol
            return img.rectTransform;
        }

        static Text Txt(Transform parent, string name, float x, float y, float w, float h, string key, string literal = null, int size = 10, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            Place(go.GetComponent<RectTransform>(), parent, x, y, w, h);
            var t = go.GetComponent<Text>();
            t.font = size == 8 ? smallFont : font;
            t.fontSize = size;
            t.alignment = align;
            t.color = Color.white;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = key != null ? Loc.T(key) : literal;
            if (key != null) go.AddComponent<LocalizedText>().key = key;
            return t;
        }

        static Button Btn(Transform parent, string name, float x, float y, float w, float h, string key, bool tint, string literal = null)
        {
            var img = Img(parent, name, x, y, w, h, ButtonColor);
            var rt = img.rectTransform;
            rt.pivot = new Vector2(0.5f, 0.5f); // ortadan büyüsün
            rt.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
            img.sprite = sprButton;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { highlightedSprite = sprHover, pressedSprite = sprPressed };
            var label = Txt(rt, "Label", 0, 0, w, h, key, literal, h < 16 ? 8 : 10, TextAnchor.MiddleCenter); // küçük butona küçük font
            var juice = img.gameObject.AddComponent<UIJuice>();
            if (tint) juice.tintTarget = label;
            if (h < 16) juice.hoverScale = 1.08f;
            return b;
        }

        static Slider Sld(Transform parent, string name, float x, float y, float w)
        {
            var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.name = name;
            Place(go.GetComponent<RectTransform>(), parent, x, y, w, 10);
            SetSprite(go.transform.Find("Background").GetComponent<Image>(), sprTrack, Image.Type.Sliced);
            SetSprite(go.transform.Find("Fill Area/Fill").GetComponent<Image>(), sprFill, Image.Type.Sliced);
            var handle = go.transform.Find("Handle Slide Area/Handle").GetComponent<Image>();
            SetSprite(handle, sprHandle, Image.Type.Simple);
            handle.rectTransform.sizeDelta = new Vector2(6, 0);
            return go.GetComponent<Slider>();
        }

        static string FindScene(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Scene"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return p;
            }
            return null;
        }

        static void SetBuildScenes(string level)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath || s.path == level);
            // Sıra: 0 Splash (varsa) · 1 MainMenu · 2 Game
            int first = list.Count > 0 && list[0].path.EndsWith("/Splash.unity") ? 1 : 0;
            if (level != null) list.Insert(first, new EditorBuildSettingsScene(level, true));
            list.Insert(first, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
