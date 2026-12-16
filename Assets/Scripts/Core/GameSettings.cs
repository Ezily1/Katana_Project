using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KatanaGame
{
    public enum GameAction { MoveLeft, MoveRight, Jump, Down, Dash, Attack, HeavyAttack, Shoot, Rewind }

    /// <summary>
    /// PlayerPrefs'e kaydedilen oyun ayarları: tuş atamaları, ses, parlaklık, dil.
    /// Çözünürlüğü Unity kendisi kaydeder (Screen.SetResolution).
    /// </summary>
    public static class GameSettings
    {
        // Tuş kodu: Key enum değeri ya da fare butonu
        public const int MouseLeft = 1000, MouseRight = 1001, MouseMiddle = 1002;

        static readonly int[] DefaultBindings =
        {
            (int)Key.A, (int)Key.D, (int)Key.Space, (int)Key.S, (int)Key.LeftShift,
            MouseLeft, MouseRight, (int)Key.E, (int)Key.R,
        };

        public static event Action Changed;

        // ---------------------------------------------------------------- tuşlar

        public static int GetBinding(GameAction a) => PlayerPrefs.GetInt("bind_" + a, DefaultBindings[(int)a]);

        /// <summary>Tuş başka bir eylemde kullanılıyorsa ikisi yer değiştirir.</summary>
        public static void SetBinding(GameAction a, int code)
        {
            int old = GetBinding(a);
            foreach (GameAction other in Enum.GetValues(typeof(GameAction)))
                if (other != a && GetBinding(other) == code) PlayerPrefs.SetInt("bind_" + other, old);
            PlayerPrefs.SetInt("bind_" + a, code);
            Save();
        }

        public static void ResetBindings()
        {
            foreach (GameAction a in Enum.GetValues(typeof(GameAction))) PlayerPrefs.DeleteKey("bind_" + a);
            Save();
        }

        public static bool IsPressed(GameAction a) { var c = Control(GetBinding(a)); return c != null && c.isPressed; }
        public static bool WasPressed(GameAction a) { var c = Control(GetBinding(a)); return c != null && c.wasPressedThisFrame; }

        static ButtonControl Control(int code)
        {
            if (code >= MouseLeft)
            {
                var m = Mouse.current;
                if (m == null) return null;
                return code == MouseLeft ? m.leftButton : code == MouseRight ? m.rightButton : m.middleButton;
            }
            var k = Keyboard.current;
            return k == null || code <= 0 ? null : k[(Key)code];
        }

        /// <summary>Bu karede basılan ilk tuş/fare butonu (yeniden atama için). Yoksa 0.</summary>
        public static int AnyPressedThisFrame()
        {
            var m = Mouse.current;
            if (m != null)
            {
                if (m.leftButton.wasPressedThisFrame) return MouseLeft;
                if (m.rightButton.wasPressedThisFrame) return MouseRight;
                if (m.middleButton.wasPressedThisFrame) return MouseMiddle;
            }
            var k = Keyboard.current;
            if (k != null)
                foreach (var key in k.allKeys)
                    if (key != null && key.wasPressedThisFrame) return (int)key.keyCode;
            return 0;
        }

        public static string BindingName(int code)
        {
            if (code == MouseLeft) return Loc.T("mouse_left");
            if (code == MouseRight) return Loc.T("mouse_right");
            if (code == MouseMiddle) return Loc.T("mouse_middle");
            var k = Keyboard.current;
            return k != null ? k[(Key)code].displayName : ((Key)code).ToString();
        }

        // ---------------------------------------------------------------- ses / görüntü / dil

        public static float MasterVolume { get => PlayerPrefs.GetFloat("vol_master", 1f); set => SetFloat("vol_master", value); }
        public static float SfxVolume { get => PlayerPrefs.GetFloat("vol_sfx", 1f); set => SetFloat("vol_sfx", value); }
        public static float MusicVolume { get => PlayerPrefs.GetFloat("vol_music", 0.8f); set => SetFloat("vol_music", value); }
        /// <summary>0..1, 0.5 = normal</summary>
        public static float Brightness { get => PlayerPrefs.GetFloat("brightness", 0.5f); set => SetFloat("brightness", value); }
        /// <summary>"en" ya da "tr"</summary>
        public static string Language { get => PlayerPrefs.GetString("lang", "en"); set { PlayerPrefs.SetString("lang", value); Save(); } }

        static void SetFloat(string key, float v) { PlayerPrefs.SetFloat(key, Mathf.Clamp01(v)); Save(); }

        static void Save()
        {
            PlayerPrefs.Save();
            Apply();
            Changed?.Invoke();
        }

        static ColorAdjustments brightness;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Apply()
        {
            AudioListener.volume = MasterVolume;

            // Parlaklık: oyun kamerasındaki post-processing'e global bir pozlama ayarı
            if (brightness == null)
            {
                var go = new GameObject("[Brightness]");
                UnityEngine.Object.DontDestroyOnLoad(go);
                var vol = go.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 50;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                brightness = profile.Add<ColorAdjustments>();
                vol.sharedProfile = profile;
            }
            brightness.postExposure.Override((Brightness - 0.5f) * 2f);
        }
    }
}
