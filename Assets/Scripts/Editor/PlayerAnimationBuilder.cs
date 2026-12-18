using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace KatanaGame.EditorTools
{
    /// <summary>
    /// Menü: Katana > Oyuncu Animasyonlarini Kur.
    /// Assets/Art/Characters/Player içindeki sprite sheet'leri 80x40 karelere böler (pivot: alt orta, ayak hizası),
    /// animasyon kliplerini ve Player.controller'ı kurar.
    ///   Player_Idle.png (4 kare, döngü) · Player_Run.png (6 kare, döngü) · Player_Dash.png (4 kare, bir kez)
    /// Henüz çizilmeyen hareketler (Jump, Fall, WallSlide, Attack, Hurt, Death ...) idle'ın ilk karesini gösterir.
    /// Yeni bir hareket çizince Player_[Ad].png olarak bu klasöre koy ve Sheets listesine ekle.
    /// </summary>
    public static class PlayerAnimationBuilder
    {
        public const string Dir = "Assets/Art/Characters/Player";
        const string ControllerPath = Dir + "/Player.controller";
        const int FrameW = 80, FrameH = 40, PPU = 16;

        struct Sheet
        {
            public string state; public float fps; public bool loop;
            public Sheet(string s, float f, bool l) { state = s; fps = f; loop = l; }
        }

        static readonly Sheet[] Sheets =
        {
            new Sheet("Idle", 6f, true),
            new Sheet("Run", 12f, true),
            new Sheet("Dash", 25f, false), // atılma 0.16 sn sürer: 4 kare x 0.04 sn
        };

        // Çizimi olmayan durumlar: idle'ın ilk karesi. (DoubleJump -> Jump, Roll -> Dash kodda yedeğe düşer)
        static readonly string[] PoseStates = { "Jump", "Fall", "WallSlide", "Attack", "HeavyCharge", "HeavyAttack", "DashSlash", "Hurt", "Death" };

        [MenuItem("Katana/Oyuncu Animasyonlarini Kur")]
        public static void BuildMenu()
        {
            var ctrl = Build();
            if (ctrl != null) Debug.Log("[Katana] Oyuncu animasyonları hazır: " + ControllerPath + " (sahnelere uygulamak için: Katana > Levelleri Olustur)");
        }

        /// <summary>Oyuncunun ilk karesi (idle 0). Sheet yoksa null.</summary>
        public static Sprite FirstIdleFrame() => LoadFrames("Idle").FirstOrDefault();

        /// <summary>Sheet'leri böler, klipleri ve controller'ı kurar. Idle sheet yoksa null döner.</summary>
        public static RuntimeAnimatorController Build()
        {
            var frames = new Dictionary<string, Sprite[]>();
            foreach (var s in Sheets)
            {
                string path = SheetPath(s.state);
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null) continue;
                Slice(path, s.state);
                frames[s.state] = LoadFrames(s.state);
            }
            if (!frames.TryGetValue("Idle", out var idle) || idle.Length == 0)
            {
                Debug.LogError("[Katana] " + SheetPath("Idle") + " bulunamadı, oyuncu animasyonları kurulamadı.");
                return null;
            }

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                       ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);

            AnimatorState idleState = null;
            foreach (var s in Sheets)
            {
                if (!frames.TryGetValue(s.state, out var f) || f.Length == 0) continue;
                var st = sm.AddState(s.state);
                st.motion = MakeClip("Player_" + s.state, f, s.fps, s.loop);
                if (s.state == "Idle") idleState = st;
            }

            var pose = MakeClip("Player_Pose", new[] { idle[0] }, 12f, true);
            foreach (var name in PoseStates)
                if (!frames.ContainsKey(name)) sm.AddState(name).motion = pose;

            sm.defaultState = idleState;
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        static string SheetPath(string state) => Dir + "/Player_" + state + ".png";

        static Sprite[] LoadFrames(string state) =>
            AssetDatabase.LoadAllAssetsAtPath(SheetPath(state)).OfType<Sprite>()
                .OrderBy(sp => int.TryParse(sp.name.Substring(sp.name.LastIndexOf('_') + 1), out int i) ? i : 0)
                .ToArray();

        static void Slice(string path, string state)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = PPU;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            int count = tex.width / FrameW;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            dp.InitSpriteEditorDataProvider();

            // Aynı isimli kareler ID'sini korusun (kliplerdeki referanslar kopmasın)
            var old = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            var rects = new List<SpriteRect>();
            for (int i = 0; i < count; i++)
            {
                string name = "Player_" + state + "_" + i;
                rects.Add(new SpriteRect
                {
                    name = name,
                    rect = new Rect(i * FrameW, tex.height - FrameH, FrameW, FrameH),
                    alignment = SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, 0f),
                    spriteID = old.TryGetValue(name, out var id) ? id : GUID.Generate(),
                });
            }
            dp.SetSpriteRects(rects.ToArray());

            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());

            dp.Apply();
            imp.SaveAndReimport();
        }

        static AnimationClip MakeClip(string name, Sprite[] frames, float fps, bool loop)
        {
            string path = Dir + "/" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.frameRate = fps;

            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            // son kare de tam süre görünsün
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }
    }
}
