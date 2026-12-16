using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace KatanaGame.EditorTools
{
    // Geçici: menünün 1080p görüntüsünü PNG olarak alır (batch mode, grafikli)
    public static class MenuCapture
    {
        public static void Capture()
        {
            string outDir = System.Environment.GetEnvironmentVariable("KATANA_CAPTURE_DIR");
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/MainMenu.unity");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            var cam = Camera.main;
            var menu = canvas.GetComponent<MainMenu>();
            var rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.GetComponent<CanvasScaler>().scaleFactor = 5f;

            void Shot(string name)
            {
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                RenderTexture.active = null;
            }

            var refresh = typeof(MainMenu).GetMethod("Refresh", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            foreach (var lang in new[] { "en", "tr" })
            {
                PlayerPrefs.SetString("lang", lang);
                foreach (var lt in canvas.GetComponentsInChildren<LocalizedText>(true)) lt.GetComponent<Text>().text = Loc.T(lt.key);
                refresh.Invoke(menu, null);
                menu.mainPanel.SetActive(true);
                menu.settingsPanel.SetActive(false);
                menu.aboutPanel.SetActive(false);
                Shot(lang + "_main");
                menu.mainPanel.SetActive(false);
                menu.settingsPanel.SetActive(true);
                for (int i = 0; i < 3; i++)
                {
                    for (int j = 0; j < 3; j++) menu.pages[j].SetActive(i == j);
                    Shot(lang + "_settings_" + i);
                }
                menu.settingsPanel.SetActive(false);
                menu.aboutPanel.SetActive(true);
                Shot(lang + "_about");
            }
            PlayerPrefs.SetString("lang", "en");
        }
    }
}
