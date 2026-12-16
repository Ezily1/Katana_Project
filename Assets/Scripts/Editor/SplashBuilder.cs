using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace KatanaGame.EditorTools
{
    /// <summary>
    /// Menü: Katana > Splash Sahnesi Olustur. Assets/Scenes/Splash.unity sahnesini kurar
    /// (logo + yükleme çubuğu) ve Build Profiles listesinde 0. sıraya koyar.
    /// Tekrar çalıştırırsan Splash.unity'nin üzerine yazar.
    /// </summary>
    public static class SplashBuilder
    {
        const string ScenePath = "Assets/Scenes/Splash.unity";
        const string TrackPath = "Assets/Art/UI/UI_Slider_Track.png";
        const string FillPath = "Assets/Art/UI/UI_Slider_Fill.png";

        [MenuItem("Katana/Splash Sahnesi Olustur")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = PixelFontBuilder.GetOrCreate();

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(10, 9, 16, 255);
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var canvasGo = new GameObject("SplashCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvasGo.AddComponent<CanvasScaler>().referencePixelsPerUnit = 16;
            canvasGo.AddComponent<PixelCanvasScaler>();
            var fade = canvasGo.AddComponent<CanvasGroup>();
            var splash = canvasGo.AddComponent<SplashScreen>();

            var screen = new GameObject("Screen", typeof(RectTransform)).GetComponent<RectTransform>();
            screen.SetParent(canvasGo.transform, false);
            screen.sizeDelta = new Vector2(384, 216);

            var bg = Rect(screen, "Background", Vector2.zero, new Vector2(384, 216)).gameObject.AddComponent<Image>();
            bg.color = new Color32(18, 16, 28, 255);
            bg.raycastTarget = false;

            var logo = Rect(screen, "LogoText", new Vector2(0, 24), new Vector2(384, 40));
            var logoText = logo.gameObject.AddComponent<Text>();
            logoText.font = font;
            logoText.fontSize = 30;
            logoText.alignment = TextAnchor.MiddleCenter;
            logoText.horizontalOverflow = HorizontalWrapMode.Overflow;
            logoText.verticalOverflow = VerticalWrapMode.Overflow;
            logoText.color = Color.white;
            logoText.raycastTarget = false;
            logoText.text = "KATANA";
            logo.gameObject.AddComponent<CanvasGroup>(); // logonun fade-in'i için

            var bar = Rect(screen, "LoadingBar", new Vector2(0, -40), new Vector2(160, 6));
            var track = bar.gameObject.AddComponent<Image>();
            track.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TrackPath);
            track.type = Image.Type.Sliced;
            track.color = track.sprite != null ? Color.white : new Color32(28, 21, 41, 255);
            track.raycastTarget = false;

            var fillRt = Rect(bar, "LoadingFill", Vector2.zero, Vector2.zero);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            var fill = fillRt.gameObject.AddComponent<Image>();
            fill.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FillPath);
            fill.color = fill.sprite != null ? Color.white : new Color32(224, 195, 90, 255);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;

            splash.logo = logo;
            splash.loadingBar = bar;
            splash.loadingFill = fill;
            splash.fadeGroup = fade;

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetFirstBuildScene();
            Selection.activeGameObject = canvasGo;
            Debug.Log("[Katana] Splash sahnesi hazır: " + ScenePath);
        }

        static RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); // ortadan büyüsün (punch için)
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static void SetFirstBuildScene()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
