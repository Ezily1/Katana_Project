using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KatanaGame.EditorTools
{
    /// <summary>
    /// Büyük harfli piksel bitmap fontlar üretir (Türkçe karakterler dahil). Küçük harfler büyük harf olarak çizilir.
    ///  PixelFont      : 5x7, Text Font Size 10 (20, 30 = 2x, 3x)
    ///  PixelFontSmall : 3x5, Text Font Size 8  (16 = 2x)
    /// Kendi fontunu çizersen PNG'yi aynı düzende değiştirebilirsin.
    /// </summary>
    public static class PixelFontBuilder
    {
        const string Dir = "Assets/_Game/Art/UI/Generated";
        const int Cols = 16;

        static readonly Dictionary<char, string> Big = new Dictionary<char, string>
        {
            { 'A', ".###.|#...#|#...#|#####|#...#|#...#|#...#" },
            { 'B', "####.|#...#|#...#|####.|#...#|#...#|####." },
            { 'C', ".###.|#...#|#....|#....|#....|#...#|.###." },
            { 'D', "####.|#...#|#...#|#...#|#...#|#...#|####." },
            { 'E', "#####|#....|#....|####.|#....|#....|#####" },
            { 'F', "#####|#....|#....|####.|#....|#....|#...." },
            { 'G', ".###.|#...#|#....|#.###|#...#|#...#|.####" },
            { 'H', "#...#|#...#|#...#|#####|#...#|#...#|#...#" },
            { 'I', "###|.#.|.#.|.#.|.#.|.#.|###" },
            { 'J', "..###|...#.|...#.|...#.|#..#.|#..#.|.##.." },
            { 'K', "#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#" },
            { 'L', "#....|#....|#....|#....|#....|#....|#####" },
            { 'M', "#...#|##.##|#.#.#|#.#.#|#...#|#...#|#...#" },
            { 'N', "#...#|#...#|##..#|#.#.#|#..##|#...#|#...#" },
            { 'O', ".###.|#...#|#...#|#...#|#...#|#...#|.###." },
            { 'P', "####.|#...#|#...#|####.|#....|#....|#...." },
            { 'Q', ".###.|#...#|#...#|#...#|#.#.#|#..#.|.##.#" },
            { 'R', "####.|#...#|#...#|####.|#.#..|#..#.|#...#" },
            { 'S', ".####|#....|#....|.###.|....#|....#|####." },
            { 'T', "#####|..#..|..#..|..#..|..#..|..#..|..#.." },
            { 'U', "#...#|#...#|#...#|#...#|#...#|#...#|.###." },
            { 'V', "#...#|#...#|#...#|#...#|#...#|.#.#.|..#.." },
            { 'W', "#...#|#...#|#...#|#.#.#|#.#.#|#.#.#|.#.#." },
            { 'X', "#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#" },
            { 'Y', "#...#|#...#|.#.#.|..#..|..#..|..#..|..#.." },
            { 'Z', "#####|....#|...#.|..#..|.#...|#....|#####" },
            { '0', ".###.|#...#|#..##|#.#.#|##..#|#...#|.###." },
            { '1', ".#.|##.|.#.|.#.|.#.|.#.|###" },
            { '2', ".###.|#...#|....#|...#.|..#..|.#...|#####" },
            { '3', "####.|....#|....#|.###.|....#|....#|####." },
            { '4', "...#.|..##.|.#.#.|#..#.|#####|...#.|...#." },
            { '5', "#####|#....|####.|....#|....#|#...#|.###." },
            { '6', ".###.|#....|#....|####.|#...#|#...#|.###." },
            { '7', "#####|....#|...#.|..#..|.#...|.#...|.#..." },
            { '8', ".###.|#...#|#...#|.###.|#...#|#...#|.###." },
            { '9', ".###.|#...#|#...#|.####|....#|....#|.###." },
            { '.', ".|.|.|.|.|.|#" },
            { ',', ".|.|.|.|.|.|#|#" },
            { ':', ".|.|#|.|.|#|." },
            { ';', ".|.|#|.|.|#|#|#" },
            { '!', "#|#|#|#|#|.|#" },
            { '?', ".###.|#...#|....#|...#.|..#..|.....|..#.." },
            { '-', "...|...|...|###|...|...|..." },
            { '_', ".....|.....|.....|.....|.....|.....|#####" },
            { '\'', "#|#|.|.|.|.|." },
            { '"', "#.#|#.#|...|...|...|...|..." },
            { '(', ".#|#.|#.|#.|#.|#.|.#" },
            { ')', "#.|.#|.#|.#|.#|.#|#." },
            { '[', "##|#.|#.|#.|#.|#.|##" },
            { ']', "##|.#|.#|.#|.#|.#|##" },
            { '/', "....#|....#|...#.|..#..|.#...|#....|#...." },
            { '\\', "#....|#....|.#...|..#..|...#.|....#|....#" },
            { '+', ".....|..#..|..#..|#####|..#..|..#..|....." },
            { '=', ".....|.....|#####|.....|#####|.....|....." },
            { '*', ".....|#.#.#|.###.|#####|.###.|#.#.#|....." },
            { '<', "...#|..#.|.#..|#...|.#..|..#.|...#" },
            { '>', "#...|.#..|..#.|...#|..#.|.#..|#..." },
            { '#', ".#.#.|.#.#.|#####|.#.#.|#####|.#.#.|.#.#." },
        };

        static readonly Dictionary<char, string> Small = new Dictionary<char, string>
        {
            { 'A', ".#.|#.#|###|#.#|#.#" },
            { 'B', "##.|#.#|##.|#.#|##." },
            { 'C', ".##|#..|#..|#..|.##" },
            { 'D', "##.|#.#|#.#|#.#|##." },
            { 'E', "###|#..|##.|#..|###" },
            { 'F', "###|#..|##.|#..|#.." },
            { 'G', ".##|#..|#.#|#.#|.##" },
            { 'H', "#.#|#.#|###|#.#|#.#" },
            { 'I', "###|.#.|.#.|.#.|###" },
            { 'J', "..#|..#|..#|#.#|.#." },
            { 'K', "#.#|#.#|##.|#.#|#.#" },
            { 'L', "#..|#..|#..|#..|###" },
            { 'M', "#...#|##.##|#.#.#|#...#|#...#" },
            { 'N', "#..#|##.#|#.##|#..#|#..#" },
            { 'O', ".#.|#.#|#.#|#.#|.#." },
            { 'P', "##.|#.#|##.|#..|#.." },
            { 'Q', ".#.|#.#|#.#|##.|.##" },
            { 'R', "##.|#.#|##.|#.#|#.#" },
            { 'S', ".##|#..|.#.|..#|##." },
            { 'T', "###|.#.|.#.|.#.|.#." },
            { 'U', "#.#|#.#|#.#|#.#|###" },
            { 'V', "#.#|#.#|#.#|#.#|.#." },
            { 'W', "#...#|#...#|#.#.#|##.##|#...#" },
            { 'X', "#.#|#.#|.#.|#.#|#.#" },
            { 'Y', "#.#|#.#|.#.|.#.|.#." },
            { 'Z', "###|..#|.#.|#..|###" },
            { '0', "###|#.#|#.#|#.#|###" },
            { '1', ".#.|##.|.#.|.#.|###" },
            { '2', "##.|..#|.#.|#..|###" },
            { '3', "##.|..#|.#.|..#|##." },
            { '4', "#.#|#.#|###|..#|..#" },
            { '5', "###|#..|##.|..#|##." },
            { '6', ".##|#..|###|#.#|###" },
            { '7', "###|..#|.#.|.#.|.#." },
            { '8', "###|#.#|###|#.#|###" },
            { '9', "###|#.#|###|..#|##." },
            { '.', ".|.|.|.|#" },
            { ',', ".|.|.|.|#|#" },
            { ':', ".|#|.|#|." },
            { '!', "#|#|#|.|#" },
            { '?', "##.|..#|.#.|...|.#." },
            { '-', "...|...|###|...|..." },
            { '_', "...|...|...|...|###" },
            { '\'', "#|#|.|.|." },
            { '"', "#.#|#.#|...|...|..." },
            { '(', ".#|#.|#.|#.|.#" },
            { ')', "#.|.#|.#|.#|#." },
            { '[', "##|#.|#.|#.|##" },
            { ']', "##|.#|.#|.#|##" },
            { '/', "..#|..#|.#.|#..|#.." },
            { '+', "...|.#.|###|.#.|..." },
            { '=', "...|###|...|###|..." },
            { '<', "..#|.#.|#..|.#.|..#" },
            { '>', "#..|.#.|..#|.#.|#.." },
        };

        // raise: harfleri satır içinde kaç piksel yukarı alalım (butonda dikey ortalama için)
        public static Font GetOrCreate() => Build("PixelFont", Big, 7, 3, ".#.#.", ".###.", ".#.", "..#..", 1);
        public static Font GetOrCreateSmall() => Build("PixelFontSmall", Small, 5, 2, "#.#", "###", ".#.", ".#.", 1);

        /// <param name="letterH">harf yüksekliği; hücre = 1 aksan + 1 boşluk + harf + 1 alt (ç, ş, virgül)</param>
        static Font Build(string name, Dictionary<char, string> src, int letterH, int spaceAdvance,
            string umlaut, string breve, string dot, string cedilla, int raise)
        {
            Directory.CreateDirectory(Dir);
            string texPath = $"{Dir}/{name}.png", matPath = $"{Dir}/{name}.mat", fontPath = $"{Dir}/{name}.fontsettings";
            int cellW = 6, cellH = letterH + 3;

            // Türkçe büyük harfler: temel harf + aksan (üstte) ya da çengel (altta)
            var glyphs = new Dictionary<char, (string rows, string accent, string below)>();
            foreach (var kv in src) glyphs[kv.Key] = (kv.Value, null, null);
            glyphs['Ç'] = (src['C'], null, cedilla);
            glyphs['Ş'] = (src['S'], null, cedilla);
            glyphs['Ğ'] = (src['G'], breve, null);
            glyphs['Ö'] = (src['O'], umlaut, null);
            glyphs['Ü'] = (src['U'], umlaut, null);
            glyphs['İ'] = (src['I'], dot, null);
            glyphs[' '] = ("", null, null);

            var chars = new List<char>(glyphs.Keys);
            int rows = Mathf.CeilToInt(chars.Count / (float)Cols);
            int texW = Cols * cellW, texH = rows * cellH;
            var tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
            var px = new Color32[texW * texH];
            var rects = new Dictionary<char, RectInt>();

            for (int i = 0; i < chars.Count; i++)
            {
                char ch = chars[i];
                var (body, accent, below) = glyphs[ch];
                var lines = new string[cellH]; // 0 aksan, 1 boşluk, 2.. harf, son satır alt
                if (accent != null) lines[0] = accent;
                var b = body.Length > 0 ? body.Split('|') : new string[0];
                for (int r = 0; r < b.Length && r < letterH + 1; r++) lines[2 + r] = b[r];
                if (below != null) lines[cellH - 1] = below;

                int x0 = (i % Cols) * cellW, y0 = texH - (i / Cols + 1) * cellH;
                int minC = int.MaxValue, maxC = -1;
                for (int r = 0; r < cellH; r++)
                {
                    if (lines[r] == null) continue;
                    for (int c = 0; c < lines[r].Length; c++)
                    {
                        if (lines[r][c] != '#') continue;
                        px[(y0 + cellH - 1 - r) * texW + x0 + c] = new Color32(255, 255, 255, 255);
                        minC = Mathf.Min(minC, c);
                        maxC = Mathf.Max(maxC, c);
                    }
                }
                if (maxC < 0) { minC = 0; maxC = -1; } // boşluk
                rects[ch] = new RectInt(x0 + minC, y0, maxC - minC + 1, cellH);
            }
            tex.SetPixels32(px);
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
            var texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            var infos = new List<CharacterInfo>();
            void Add(char code, char glyph)
            {
                var r = rects[glyph];
                float u0 = r.x / (float)texW, u1 = (r.x + r.width) / (float)texW;
                float v0 = r.y / (float)texH, v1 = (r.y + cellH) / (float)texH;
                infos.Add(new CharacterInfo
                {
                    index = code,
                    uvBottomLeft = new Vector2(u0, v0),
                    uvBottomRight = new Vector2(u1, v0),
                    uvTopLeft = new Vector2(u0, v1),
                    uvTopRight = new Vector2(u1, v1),
                    minX = 0,
                    maxX = r.width,
                    minY = -1 + raise,
                    maxY = cellH - 1 + raise,
                    advance = glyph == ' ' ? spaceAdvance : r.width + 1,
                });
            }
            foreach (var ch in chars) Add(ch, ch);
            for (char c = 'a'; c <= 'z'; c++) if (rects.ContainsKey(char.ToUpperInvariant(c))) Add(c, char.ToUpperInvariant(c));
            Add('ç', 'Ç'); Add('ş', 'Ş'); Add('ğ', 'Ğ'); Add('ö', 'Ö'); Add('ü', 'Ü'); Add('ı', 'I');

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("UI/Default"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.mainTexture = texAsset;
            EditorUtility.SetDirty(mat);

            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null)
            {
                font = new Font(name);
                AssetDatabase.CreateAsset(font, fontPath);
            }
            font.material = mat;
            font.characterInfo = infos.ToArray();
            var so = new SerializedObject(font);
            SetFloat(so, "m_FontSize", cellH);          // Text fontSize = cellH -> 1x
            SetFloat(so, "m_LineSpacing", cellH + 2);
            SetFloat(so, "m_Ascent", cellH - 1);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        static void SetFloat(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning("[Katana] Font alanı yok: " + name); return; }
            if (p.propertyType == SerializedPropertyType.Integer) p.intValue = (int)value;
            else p.floatValue = value;
        }
    }
}
