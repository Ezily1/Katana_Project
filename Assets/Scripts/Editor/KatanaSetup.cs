using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace KatanaGame.EditorTools
{
    /// <summary>
    /// Menü: Katana > ...
    /// 1) Katmanları kurar (Ground, OneWay, Player, Enemy)
    /// 2) Geçici karolar + oyuncu + mankenler + Pixel Perfect kamera ile bir test sahnesi oluşturur.
    /// Kendi tileset'ini hazırlayınca bu sahnedeki Tilemap'lere boyaman yeterli.
    /// </summary>
    public static class KatanaSetup
    {
        const string Root = "Assets";
        const string PlaceholderDir = Root + "/Art/Placeholder";
        const string ScenePath = Root + "/Scenes/Test/TestLevel.unity";
        const int PPU = 16;

        [MenuItem("Katana/1 - Katmanlari Kur")]
        public static void SetupLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            EnsureLayer(layers, GameLayers.Ground, 6);
            EnsureLayer(layers, GameLayers.OneWay, 7);
            EnsureLayer(layers, GameLayers.Player, 8);
            EnsureLayer(layers, GameLayers.Enemy, 9);
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[Katana] Katmanlar hazır: Ground, OneWay, Player, Enemy");
        }

        static void EnsureLayer(SerializedProperty layers, string name, int preferred)
        {
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == name) return;

            int index = preferred;
            if (!string.IsNullOrEmpty(layers.GetArrayElementAtIndex(index).stringValue))
            {
                index = -1;
                for (int i = 8; i < layers.arraySize; i++)
                    if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) { index = i; break; }
            }
            if (index < 0) { Debug.LogError("[Katana] Boş katman yok: " + name); return; }
            layers.GetArrayElementAtIndex(index).stringValue = name;
        }

        [MenuItem("Katana/2 - Test Sahnesi Olustur")]
        public static void CreateTestScene() =>
            BuildScene(ScenePath, PaintTestLevel, new Vector2(-8, 1), new[] { new Vector2(2, 1), new Vector2(6, 1), new Vector2(14, 1) });

        [MenuItem("Katana/3 - Test Level 2 Olustur")]
        public static void CreateTestLevel2() =>
            BuildScene(Root + "/Scenes/Test/TestLevel2.unity", PaintTestLevel2, new Vector2(-28, 0.5f), new[]
            {
                new Vector2(-24, 0.5f), new Vector2(-20, 0.5f),                          // başlangıç: düz saldırı
                new Vector2(1, 10.5f),                                                   // tek yönlü platform tepesi
                new Vector2(25, 18.5f), new Vector2(28, 18.5f), new Vector2(31, 18.5f),  // dar koridor: atılan kesik
                new Vector2(28, 0.5f), new Vector2(32, 0.5f),                            // çıkıntı altı oda (tavana kan)
                new Vector2(52, 0.5f), new Vector2(54, 0.5f), new Vector2(56, 0.5f), new Vector2(58, 0.5f), // arena: ağır saldırı
            });

        static void BuildScene(string scenePath, System.Action<Tilemap, Tilemap, TileBase, TileBase> paint, Vector2 playerStart, Vector2[] enemies)
        {
            SetupLayers();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Önce sahne: NewScene önceden yüklenen asset'leri bellekten atar (tile null olur, zemin boş kalırdı)
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Directory.CreateDirectory(PlaceholderDir);
            Directory.CreateDirectory(Root + "/Scenes/Test");

            // --- geçici sanat
            var solidSprite = MakeSprite("Tile_Solid", 16, 16, false, (x, y) =>
                (x == 0 || y == 0 || x == 15 || y == 15) ? new Color32(70, 70, 90, 255) :
                y >= 13 ? new Color32(150, 150, 175, 255) : new Color32(105, 105, 130, 255));
            var oneWaySprite = MakeSprite("Tile_OneWay", 16, 16, false, (x, y) =>
                y >= 12 ? (y == 15 ? new Color32(200, 170, 120, 255) : new Color32(150, 120, 80, 255)) : new Color32(0, 0, 0, 0));
            MakeSprite("Placeholder_Player", 10, 24, true, (x, y) => y > 18 ? new Color32(240, 210, 190, 255) : new Color32(60, 70, 120, 255));
            MakeSprite("Placeholder_Enemy", 12, 24, true, (x, y) => new Color32(200, 60, 70, 255));
            AssetDatabase.Refresh();
            solidSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderDir + "/Tile_Solid.png");
            oneWaySprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderDir + "/Tile_OneWay.png");
            var playerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderDir + "/Placeholder_Player.png");
            var enemySprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderDir + "/Placeholder_Enemy.png");

            var solidTile = MakeTile("Tile_Solid", solidSprite);
            var oneWayTile = MakeTile("Tile_OneWay", oneWaySprite);

            // --- sahne
            var lightGo = new GameObject("Global Light 2D");
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;

            // Kamera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0, 0, -10);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 216f / 2f / PPU;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(20, 18, 30, 255);
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = PPU;
            ppc.refResolutionX = 384;
            ppc.refResolutionY = 216;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;
            camGo.AddComponent<CameraFollow>();

            // Grid + tilemap katmanları
            var grid = new GameObject("Grid").AddComponent<Grid>();
            grid.cellSize = Vector3.one; // 1 birim = 16 piksel = 1 karo
            var decoBack = MakeTilemap(grid, "Deco_Back", null, -10, false, false);
            var ground = MakeTilemap(grid, "Ground", GameLayers.Ground, 0, true, false);
            var oneWay = MakeTilemap(grid, "OneWay", GameLayers.OneWay, 1, true, true);
            var decoFront = MakeTilemap(grid, "Deco_Front", null, 50, false, false);

            paint(ground, oneWay, solidTile, oneWayTile);
            foreach (var tm in new[] { ground, oneWay })
            {
                tm.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
                tm.GetComponent<CompositeCollider2D>().GenerateGeometry();
            }
            if (ground.GetComponent<CompositeCollider2D>().pathCount == 0) Debug.LogError("[Katana] Zemin çarpışması boş kaldı.");

            // Oyuncu
            var player = new GameObject("Player") { layer = LayerMask.NameToLayer(GameLayers.Player) };
            player.transform.position = playerStart;
            var prb = player.AddComponent<Rigidbody2D>();
            var pcol = player.AddComponent<BoxCollider2D>();
            pcol.size = new Vector2(0.6f, 1.45f);
            pcol.offset = new Vector2(0f, 0.725f);
            pcol.edgeRadius = 0.02f;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            var psr = visual.AddComponent<SpriteRenderer>();
            psr.sprite = playerSprite;
            psr.sortingOrder = 20;
            visual.AddComponent<Animator>();
            player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerController>();
            player.AddComponent<PlayerGun>();
            player.AddComponent<TimeRewind>();
            prb.gravityScale = 0f;

            // Mankenler
            foreach (var pos in enemies)
            {
                var e = new GameObject("EnemyDummy") { layer = LayerMask.NameToLayer(GameLayers.Enemy) };
                e.transform.position = pos;
                var erb = e.AddComponent<Rigidbody2D>();
                erb.gravityScale = 4f;
                var ecol = e.AddComponent<BoxCollider2D>();
                ecol.size = new Vector2(0.7f, 1.45f);
                ecol.offset = new Vector2(0f, 0.725f);
                var esr = e.AddComponent<SpriteRenderer>();
                esr.sprite = enemySprite;
                esr.sortingOrder = 10;
                e.AddComponent<EnemyDummy>();
            }

            new GameObject("BloodSystem").AddComponent<BloodSystem>();
            new GameObject("RewindScreenEffect").AddComponent<RewindScreenEffect>();
            new GameObject("HUD").AddComponent<HUD>();
            new GameObject("Crosshair").AddComponent<Crosshair>();

            EditorSceneManager.SaveScene(scene, scenePath);
            AddSceneToBuild(scenePath);
            Selection.activeGameObject = player;
            Debug.Log("[Katana] Test sahnesi hazır: " + scenePath + "  (Play'e bas)");
        }

        [MenuItem("Katana/Gecici Karolari Temizle")]
        public static void ClearPlaceholderTiles()
        {
            var placeholders = new TileBase[]
            {
                AssetDatabase.LoadAssetAtPath<TileBase>(PlaceholderDir + "/Tile_Solid.asset"),
                AssetDatabase.LoadAssetAtPath<TileBase>(PlaceholderDir + "/Tile_OneWay.asset"),
            };
            int removed = 0;
            foreach (var tm in Object.FindObjectsByType<Tilemap>())
            {
                Undo.RegisterCompleteObjectUndo(tm, "Gecici Karolari Temizle");
                foreach (var pos in tm.cellBounds.allPositionsWithin)
                {
                    var t = tm.GetTile(pos);
                    if (t != null && System.Array.IndexOf(placeholders, t) >= 0) { tm.SetTile(pos, null); removed++; }
                }
                tm.CompressBounds();
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Katana] {removed} geçici karo silindi. Kaydetmek için Ctrl+S.");
        }

        // Tileset sayfasındaki her karonun komşuluğu (sayfada hangi yanında karo var) örnek alınır;
        // leveldeki her gri karo, komşuluğu en çok benzeyen tileset karosuyla değiştirilir.
        [MenuItem("Katana/Gecici Karolari Tilesetle Degistir")]
        public static void ReplacePlaceholdersWithTileset()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string current = EditorSceneManager.GetActiveScene().path;

            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                // OpenScene önceden yüklenen asset'leri bellekten atar: tile'ları her sahneden sonra yükle
                var sheet = LoadSheetTiles(Root + "/Art/Tilesets");
                if (sheet.Count == 0) { Debug.LogError("[Katana] Assets/Art/Tilesets içinde tile yok."); return; }
                var placeholders = new TileBase[]
                {
                    AssetDatabase.LoadAssetAtPath<TileBase>(PlaceholderDir + "/Tile_Solid.asset"),
                    AssetDatabase.LoadAssetAtPath<TileBase>(PlaceholderDir + "/Tile_OneWay.asset"),
                };

                int n = 0;
                foreach (var tm in Object.FindObjectsByType<Tilemap>()) n += Retile(tm, placeholders, sheet);
                if (n == 0) continue;
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[Katana] {path}: {n} karo değiştirildi.");
            }

            if (!string.IsNullOrEmpty(current)) EditorSceneManager.OpenScene(current);
        }

        // sprite'ın sayfadaki hücresi -> tile
        static System.Collections.Generic.Dictionary<Vector2Int, TileBase> LoadSheetTiles(string folder)
        {
            var d = new System.Collections.Generic.Dictionary<Vector2Int, TileBase>();
            foreach (var guid in AssetDatabase.FindAssets("t:Tile", new[] { folder }))
            {
                var t = AssetDatabase.LoadAssetAtPath<Tile>(AssetDatabase.GUIDToAssetPath(guid));
                if (t == null || t.sprite == null) continue;
                var r = t.sprite.rect;
                d[new Vector2Int((int)r.x / PPU, (int)r.y / PPU)] = t;
            }
            return d;
        }

        static readonly Vector2Int[] Dirs =
        {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left,           // 0-3 yanlar
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 1), // 4-7 çaprazlar
        };

        static int Mask(System.Func<Vector2Int, bool> filled, Vector2Int c)
        {
            int m = 0;
            for (int i = 0; i < 8; i++) if (filled(c + Dirs[i])) m |= 1 << i;
            // çapraz sadece iki yanı da doluysa önemli (NE: N+E, SE: E+S, SW: S+W, NW: W+N)
            for (int i = 0; i < 4; i++)
                if ((m & (1 << i)) == 0 || (m & (1 << ((i + 1) % 4))) == 0) m &= ~(1 << (4 + i));
            return m;
        }

        static int Retile(Tilemap tm, TileBase[] placeholders, System.Collections.Generic.Dictionary<Vector2Int, TileBase> sheet)
        {
            var cells = new System.Collections.Generic.List<Vector3Int>();
            foreach (var pos in tm.cellBounds.allPositionsWithin)
                if (System.Array.IndexOf(placeholders, tm.GetTile(pos)) >= 0) cells.Add(pos);
            if (cells.Count == 0) return 0;

            var sheetMasks = new System.Collections.Generic.List<(int mask, TileBase tile)>();
            foreach (var kv in sheet) sheetMasks.Add((Mask(p => sheet.ContainsKey(p), kv.Key), kv.Value));

            var best = new System.Collections.Generic.Dictionary<int, TileBase>();
            Undo.RegisterCompleteObjectUndo(tm, "Tilesetle Degistir");
            foreach (var c in cells)
            {
                int m = Mask(p => tm.HasTile(new Vector3Int(p.x, p.y, 0)), new Vector2Int(c.x, c.y));
                if (!best.TryGetValue(m, out var tile))
                {
                    int bestScore = int.MaxValue;
                    foreach (var (sm, st) in sheetMasks)
                    {
                        int diff = m ^ sm, score = 0;
                        for (int i = 0; i < 8; i++) if ((diff & (1 << i)) != 0) score += i < 4 ? 10 : 1;
                        if (score < bestScore) { bestScore = score; tile = st; }
                    }
                    best[m] = tile;
                }
                tm.SetTile(c, tile);
            }

            var tc = tm.GetComponent<TilemapCollider2D>();
            if (tc != null) tc.ProcessTilemapChanges();
            var comp = tm.GetComponent<CompositeCollider2D>();
            if (comp != null) comp.GenerateGeometry();
            return cells.Count;
        }

        static Tilemap MakeTilemap(Grid grid, string name, string layer, int order, bool collider, bool oneWay)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid.transform, false);
            if (layer != null) go.layer = LayerMask.NameToLayer(layer);
            var tm = go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = order;
            if (!collider) return tm;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var tc = go.AddComponent<TilemapCollider2D>();
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var comp = go.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            if (oneWay)
            {
                comp.usedByEffector = true;
                var eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 170f;
            }
            return tm;
        }

        static void PaintTestLevel(Tilemap ground, Tilemap oneWay, TileBase solid, TileBase plat)
        {
            void Box(int x0, int y0, int x1, int y1) { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) ground.SetTile(new Vector3Int(x, y, 0), solid); }

            Box(-20, -4, 40, -1);      // zemin
            Box(-22, -4, -21, 20);     // sol duvar
            Box(41, -4, 42, 20);       // sağ duvar
            Box(9, 0, 10, 10);         // duvar zıplaması için iki uzun duvar
            Box(17, 3, 18, 14);
            Box(24, 0, 30, 1);         // basamak
            Box(28, 2, 30, 4);
            Box(-6, 8, 4, 8);          // tavan (kan yapışsın diye)

            for (int x = -16; x <= -11; x++) oneWay.SetTile(new Vector3Int(x, 2, 0), plat);
            for (int x = -10; x <= -5; x++) oneWay.SetTile(new Vector3Int(x, 5, 0), plat);
            for (int x = 32; x <= 38; x++) oneWay.SetTile(new Vector3Int(x, 4, 0), plat);
        }

        // Soldan sağa parkur: çukur (duvar zıplama) > platform merdiveni > baca (duvar tırmanma) >
        // dar koridor (atılan kesik) > çıkıntı altı oda > geniş boşluk (double jump + dash, düşersen R) > arena
        static void PaintTestLevel2(Tilemap ground, Tilemap oneWay, TileBase solid, TileBase plat)
        {
            void Box(int x0, int y0, int x1, int y1) { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) ground.SetTile(new Vector3Int(x, y, 0), solid); }
            void Plat(int x0, int x1, int y) { for (int x = x0; x <= x1; x++) oneWay.SetTile(new Vector3Int(x, y, 0), plat); }

            Box(-34, -24, -33, 30);    // sol sınır
            Box(65, -24, 66, 30);      // sağ sınır

            Box(-32, -14, -11, -1);    // A: başlangıç zemini
            Box(-10, -14, -5, -13);    // çukur 1 tabanı (6 geniş, 12 derin: duvar zıplamayla çık)
            Box(-4, -14, 11, -1);      // B: zemin
            Plat(-2, 2, 3);            // platform merdiveni
            Plat(4, 8, 6);
            Plat(-1, 3, 9);

            Box(12, -14, 13, 15);      // baca sol duvarı
            Box(14, -14, 17, -1);      // baca tabanı
            Box(18, -14, 19, 16);      // baca sağ duvarı (4 geniş, tırman)
            Box(18, 15, 36, 17);       // üst çıkıntı (alttaki odanın tavanı)
            Box(22, 22, 36, 23);       // koridor tavanı

            Box(20, -14, 41, -1);      // C: çıkıntı altı oda
            Box(20, -24, 41, -15);
            Box(42, -24, 48, -23);     // çukur 2 tabanı (7 geniş, 22 derin)
            Box(49, -24, 64, -1);      // D: arena
            Plat(52, 58, 4);
        }

        internal delegate Color32 PixelFn(int x, int y);

        internal static Sprite MakeSprite(string name, int w, int h, bool pivotBottom, PixelFn fn, string folder = PlaceholderDir, Vector4 border = default)
        {
            Directory.CreateDirectory(folder);
            string path = folder + "/" + name + ".png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, fn(x, y));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            // Piksel sanatı için doğru import ayarları (kendi çizimlerinde de AYNISINI yap)
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PPU;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)(pivotBottom ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = border; // 9-slice kenarları (sol, alt, sağ, üst)
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Tile MakeTile(string name, Sprite sprite)
        {
            string path = PlaceholderDir + "/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(tile);
            AssetDatabase.SaveAssets();
            return tile;
        }

        static void AddSceneToBuild(string path)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == path);
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // Batch mode'dan çalıştırmak için
        public static void CreateTestSceneBatch()
        {
            CreateTestScene();
        }
    }
}
