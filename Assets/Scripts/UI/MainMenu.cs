using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KatanaGame
{
    /// <summary>
    /// Ana menü: Play / Settings / About / Quit.
    /// Settings içinde 3 sekme: Controls (çözünürlük, parlaklık, tuş atama) / Audio / Language.
    /// Bütün referanslar "Katana > Ana Menu Olustur" ile otomatik bağlanır.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [Serializable]
        public class RebindRow
        {
            public GameAction action;
            public Button button;
            public Text keyText;
        }

        [Tooltip("Play'e basınca açılacak sahne (Build Profiles > Scene List'te olmalı).")]
        public string playScene = "Level01";

        [Header("Paneller")]
        public GameObject mainPanel;
        public GameObject settingsPanel;
        public GameObject aboutPanel;

        [Header("Ana butonlar")]
        public Button playButton;
        public Button settingsButton;
        public Button aboutButton;
        public Button quitButton;
        public Button settingsBackButton;
        public Button aboutBackButton;

        [Header("Sekmeler")]
        public Button[] tabs = new Button[3];
        public GameObject[] pages = new GameObject[3];
        public Color tabSelectedColor = new Color(1f, 0.82f, 0.3f);
        public Color tabNormalColor = new Color(0.6f, 0.6f, 0.7f);

        [Header("Controls")]
        public Button resolutionPrev;
        public Button resolutionNext;
        public Text resolutionText;
        public Slider brightnessSlider;
        public RebindRow[] rebindRows;
        public Button resetKeysButton;

        [Header("Audio")]
        public Slider masterSlider;
        public Slider sfxSlider;
        public Slider musicSlider;
        [Tooltip("Menü müziği (boş bırakılabilir).")]
        public AudioSource musicSource;

        [Header("Language")]
        public Button englishButton;
        public Button turkishButton;

        [Header("Font (pikselli fontunu buraya ver, tüm yazılara uygulanır)")]
        public Font menuFont;

        readonly List<Resolution> resolutions = new List<Resolution>();
        int resolutionIndex;
        RebindRow waiting;
        int waitFrame;

        void Awake()
        {
            if (menuFont != null)
                foreach (var t in GetComponentsInChildren<Text>(true)) t.font = menuFont;

            Time.timeScale = 1f;
            Cursor.visible = true;

            playButton.onClick.AddListener(() => SceneManager.LoadScene(playScene));
            settingsButton.onClick.AddListener(() => { Show(settingsPanel); SelectTab(0); });
            aboutButton.onClick.AddListener(() => Show(aboutPanel));
            quitButton.onClick.AddListener(Quit);
            settingsBackButton.onClick.AddListener(() => Show(mainPanel));
            aboutBackButton.onClick.AddListener(() => Show(mainPanel));

            for (int i = 0; i < tabs.Length; i++)
            {
                int idx = i;
                tabs[i].onClick.AddListener(() => SelectTab(idx));
            }

            // Çözünürlük: aynı genişlik x yükseklikteki tekrarları (farklı Hz) at
            foreach (var r in Screen.resolutions)
                if (!resolutions.Exists(x => x.width == r.width && x.height == r.height)) resolutions.Add(r);
            resolutionIndex = Mathf.Max(0, resolutions.FindIndex(r => r.width == Screen.width && r.height == Screen.height));
            resolutionPrev.onClick.AddListener(() => StepResolution(-1));
            resolutionNext.onClick.AddListener(() => StepResolution(1));

            BindSlider(brightnessSlider, GameSettings.Brightness, v => GameSettings.Brightness = v);
            BindSlider(masterSlider, GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
            BindSlider(sfxSlider, GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);
            BindSlider(musicSlider, GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);

            foreach (var row in rebindRows)
            {
                var r = row;
                r.button.onClick.AddListener(() => StartRebind(r));
            }
            resetKeysButton.onClick.AddListener(GameSettings.ResetBindings);

            englishButton.onClick.AddListener(() => GameSettings.Language = "en");
            turkishButton.onClick.AddListener(() => GameSettings.Language = "tr");

            ShowInstant(mainPanel);
        }

        void OnEnable() { GameSettings.Changed += Refresh; Refresh(); }
        void OnDisable() => GameSettings.Changed -= Refresh;

        static void BindSlider(Slider s, float value, Action<float> set)
        {
            s.minValue = 0f;
            s.maxValue = 1f;
            s.SetValueWithoutNotify(value);
            s.onValueChanged.AddListener(v => set(v));
        }

        GameObject current;

        /// <summary>Açık paneli hızlıca kapatır, sonra yenisini pop + fade ile açar.</summary>
        void Show(GameObject panel)
        {
            waiting = null;
            if (panel == current) return;
            var previous = current;
            current = panel;
            if (previous == null) { Open(panel); return; }
            Close(previous, () => { if (current == panel) Open(panel); });
        }

        void ShowInstant(GameObject panel)
        {
            current = panel;
            foreach (var p in new[] { mainPanel, settingsPanel, aboutPanel })
            {
                var anim = p.GetComponent<PanelAnimator>();
                if (anim != null) anim.SetVisibleInstant(p == panel);
                else p.SetActive(p == panel);
            }
        }

        static void Open(GameObject panel)
        {
            var anim = panel.GetComponent<PanelAnimator>();
            if (anim != null) anim.Show();
            else panel.SetActive(true);
        }

        static void Close(GameObject panel, Action onClosed)
        {
            var anim = panel.GetComponent<PanelAnimator>();
            if (anim != null) anim.Hide(onClosed);
            else { panel.SetActive(false); onClosed(); }
        }

        void SelectTab(int index)
        {
            waiting = null;
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].SetActive(i == index);
                var label = tabs[i].GetComponentInChildren<Text>();
                if (label != null) label.color = i == index ? tabSelectedColor : tabNormalColor;
            }
            Refresh();
        }

        void StepResolution(int dir)
        {
            if (resolutions.Count == 0) return;
            resolutionIndex = (resolutionIndex + dir + resolutions.Count) % resolutions.Count;
            var r = resolutions[resolutionIndex];
            Screen.SetResolution(r.width, r.height, Screen.fullScreenMode); // editörde etkisi yok, build'de çalışır
            Refresh();
        }

        void StartRebind(RebindRow row)
        {
            waiting = row;
            waitFrame = Time.frameCount;
            row.keyText.text = Loc.T("press_key");
        }

        void Update()
        {
            var kb = Keyboard.current;
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;

            if (waiting != null)
            {
                if (Time.frameCount == waitFrame) return; // tıklamanın kendisini tuş sanmasın
                if (esc) { waiting = null; Refresh(); return; }
                int code = GameSettings.AnyPressedThisFrame();
                if (code != 0)
                {
                    var a = waiting.action;
                    waiting = null;
                    GameSettings.SetBinding(a, code); // Changed -> Refresh
                }
                return;
            }

            if (esc && current != mainPanel) Show(mainPanel);
        }

        void Refresh()
        {
            if (resolutionText != null)
                resolutionText.text = resolutions.Count > 0
                    ? resolutions[resolutionIndex].width + " x " + resolutions[resolutionIndex].height
                    : Screen.width + " x " + Screen.height;

            if (rebindRows != null)
                foreach (var row in rebindRows)
                    if (row != waiting) row.keyText.text = GameSettings.BindingName(GameSettings.GetBinding(row.action));

            bool tr = GameSettings.Language == "tr";
            Highlight(englishButton, !tr);
            Highlight(turkishButton, tr);

            if (musicSource != null) musicSource.volume = GameSettings.MusicVolume;
        }

        void Highlight(Button b, bool on)
        {
            if (b == null) return;
            var label = b.GetComponentInChildren<Text>();
            if (label != null) label.color = on ? tabSelectedColor : tabNormalColor;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
