using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KatanaGame
{
    /// <summary>Çeviri tablosu. Yeni yazı eklemek için bir satır ekle: { "anahtar", ("English", "Türkçe") }</summary>
    public static class Loc
    {
        static readonly Dictionary<string, (string en, string tr)> table = new Dictionary<string, (string, string)>
        {
            { "play", ("Play", "Oyna") },
            { "settings", ("Settings", "Ayarlar") },
            { "about", ("About", "Hakkında") },
            { "quit", ("Quit", "Çıkış") },
            { "back", ("Back", "Geri") },
            { "controls", ("Controls", "Kontroller") },
            { "audio", ("Audio", "Ses") },
            { "language", ("Language", "Dil") },
            { "resolution", ("Resolution", "Çözünürlük") },
            { "brightness", ("Brightness", "Parlaklık") },
            { "master", ("Master Volume", "Ana Ses") },
            { "sfx", ("Sound Effects", "Ses Efektleri") },
            { "music", ("Music", "Müzik") },
            { "press_key", ("Press key", "Tuşa bas") },
            { "reset_keys", ("Reset Keys", "Tuşları Sıfırla") },
            { "made_by", ("Made by", "Yapımcı") },
            { "student_no", ("Student No", "Öğrenci No") },
            { "mouse_left", ("LMB", "Sol Tık") },
            { "mouse_right", ("RMB", "Sağ Tık") },
            { "mouse_middle", ("MMB", "Orta Tık") },
            { "act_MoveLeft", ("Move Left", "Sola Git") },
            { "act_MoveRight", ("Move Right", "Sağa Git") },
            { "act_Jump", ("Jump", "Zıpla") },
            { "act_Down", ("Down", "Aşağı") },
            { "act_Dash", ("Dash", "Atılma") },
            { "act_Attack", ("Attack", "Saldırı") },
            { "act_HeavyAttack", ("Heavy Attack", "Ağır Saldırı") },
            { "act_Shoot", ("Shoot", "Ateş Et") },
            { "act_Rewind", ("Rewind", "Geri Sar") },
        };

        public static string T(string key)
        {
            if (!table.TryGetValue(key, out var v)) return key;
            bool tr = GameSettings.Language == "tr";
            // Piksel font büyük harfli: Türkçede i -> İ doğru çevrilsin diye dile göre büyüt
            return (tr ? v.tr : v.en).ToUpper(System.Globalization.CultureInfo.GetCultureInfo(tr ? "tr-TR" : "en-US"));
        }
    }

    /// <summary>Text'e çeviri anahtarı verir; dil değişince yazı kendiliğinden güncellenir.</summary>
    [RequireComponent(typeof(Text))]
    public class LocalizedText : MonoBehaviour
    {
        public string key;

        void OnEnable()
        {
            GameSettings.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => GameSettings.Changed -= Refresh;

        void Refresh() => GetComponent<Text>().text = Loc.T(key);
    }
}
