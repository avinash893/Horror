using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.UI;

public static class HorrorUIOverhaulV2
{
    private const string FontsDir = "Assets/UI/Fonts";
    private const string MatsDir = "Assets/UI/Materials";
    private const string SpritesDir = "Assets/UI/Sprites";
    private const string IconsDir = "Assets/UI/Sprites/Icons";
    private const string BigIconsRoot = "Assets/ThirdParty/HorrorSurvivalKit/Ui/Inventory Icons/Big";
    private const string AmmoIconsRoot = "Assets/ThirdParty/HorrorSurvivalKit/Ui/Inventory Icons/Ammo+icons/Ammo icons";

    private static string ProjectRoot
    {
        get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); }
    }

    // Bio-Containment Field Telemetry Palette
    private static readonly Color ColVoid = Hex(0x07, 0x08, 0x0A, 1f);
    private static readonly Color ColSurface = Hex(0x0D, 0x0F, 0x13, 1f);
    private static readonly Color ColSlot = Hex(0x14, 0x17, 0x1D, 0.94f);
    private static readonly Color ColBone = Hex(0xE6, 0xE1, 0xD6, 1f);
    private static readonly Color ColAsh = Hex(0x9A, 0x96, 0x8D, 1f);
    private static readonly Color ColMuted = Hex(0x63, 0x60, 0x5A, 1f);
    private static readonly Color ColHairline = Hex(0xE6, 0xE1, 0xD6, 0.18f);
    private static readonly Color ColBtnNormal = Hex(0x14, 0x17, 0x1D, 0.94f);
    private static readonly Color ColBtnHover = Hex(0x1F, 0x24, 0x2D, 1f);
    private static readonly Color ColBtnPress = Hex(0x0B, 0x0D, 0x10, 1f);

    private class AssetBundle
    {
        public TMP_FontAsset requiemFont;
        public TMP_FontAsset semiboldFont;
        public TMP_FontAsset regularFont;
        public Material requiemMat;
        public Material semiboldMat;
        public Material bodyMat;

        public Sprite iconPulse;
        public Sprite iconSprint;
        public Sprite iconBiohazard;
        public Sprite iconRadioBar;
        public Sprite gradRightVignette;
        public Sprite gradTopBanner;
        public Sprite gradBottomCaption;
        public Sprite frameDossier1px;
        public Sprite frameBracketSelected;
        public Sprite crosshairReticle;
        public Sprite menuLeftGradient;
        public Sprite tacticalPlayerArrow;
        public Sprite barFillSprite;
        public Sprite mainMenuKeyArt;
    }

    [MenuItem("Tools/Overhaul All UI v2")]
    public static void Run()
    {
        EnsureDirectories();

        AssetBundle assets = new AssetBundle();
        BakeFontsAndMaterials(assets);
        GenerateAllSprites(assets);

        // Capture atmospheric key art from HorrorScene before overhauling HorrorScene
        assets.mainMenuKeyArt = CaptureMainMenuKeyArt();

        OverhaulMainMenu(assets);
        OverhaulEndScreen(assets);
        OverhaulHorrorScene(assets);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HorrorUIOverhaulV2] Completed full Milestone B UI overhaul across all 3 scenes.");
    }

    private static void EnsureDirectories()
    {
        EnsureFolder("Assets", "UI");
        EnsureFolder("Assets/UI", "Fonts");
        EnsureFolder("Assets/UI", "Materials");
        EnsureFolder("Assets/UI", "Sprites");
        EnsureFolder("Assets/UI/Sprites", "Icons");
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string combined = parent + "/" + folderName;
        if (!AssetDatabase.IsValidFolder(combined))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    // -------------------------------------------------------------------------
    // 1. SDF FONT BAKING + UNDERLAY MATERIALS
    // -------------------------------------------------------------------------
    private static void BakeFontsAndMaterials(AssetBundle assets)
    {
        Font reqTtf = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/HorrorSurvivalKit/Ui/usedfonts/Requiem.ttf");
        Font semiTtf = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/HorrorSurvivalKit/Standard Assets/Fonts/OpenSans/OpenSansSemibold.ttf");
        Font regTtf = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/HorrorSurvivalKit/Standard Assets/Fonts/OpenSans/OpenSansRegular.ttf");

        if (reqTtf == null) throw new Exception("[HorrorUIOverhaulV2] Missing Requiem.ttf");
        if (semiTtf == null) throw new Exception("[HorrorUIOverhaulV2] Missing OpenSansSemibold.ttf");
        if (regTtf == null) throw new Exception("[HorrorUIOverhaulV2] Missing OpenSansRegular.ttf");

        assets.regularFont = CreateOrReplaceSDFFont(regTtf, FontsDir + "/OpenSansRegular_SDF.asset", "OpenSansRegular_SDF");
        assets.semiboldFont = CreateOrReplaceSDFFont(semiTtf, FontsDir + "/OpenSansSemibold_SDF.asset", "OpenSansSemibold_SDF");
        assets.requiemFont = CreateOrReplaceSDFFont(reqTtf, FontsDir + "/Requiem_SDF.asset", "Requiem_SDF");

        // Fallback so punctuation / middle-dots render cleanly even on Requiem
        assets.requiemFont.fallbackFontAssetTable = new List<TMP_FontAsset> { assets.semiboldFont, assets.regularFont };
        assets.semiboldFont.fallbackFontAssetTable = new List<TMP_FontAsset> { assets.regularFont };
        EditorUtility.SetDirty(assets.requiemFont);
        EditorUtility.SetDirty(assets.semiboldFont);

        assets.requiemMat = CreateOrUpdateUnderlayMaterial(assets.requiemFont, MatsDir + "/UI_Requiem_TMP.mat", 0.55f, -0.55f, 0.45f, 0.92f);
        assets.semiboldMat = CreateOrUpdateUnderlayMaterial(assets.semiboldFont, MatsDir + "/UI_Semibold_TMP.mat", 0.40f, -0.40f, 0.32f, 0.88f);
        assets.bodyMat = CreateOrUpdateUnderlayMaterial(assets.regularFont, MatsDir + "/UI_Body_TMP.mat", 0.35f, -0.35f, 0.30f, 0.86f);
    }

    private static TMP_FontAsset CreateOrReplaceSDFFont(Font sourceFont, string assetPath, string assetName)
    {
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null)
        {
            AssetDatabase.DeleteAsset(assetPath);
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
        if (fontAsset == null)
        {
            throw new Exception("[HorrorUIOverhaulV2] TMP_FontAsset.CreateFontAsset failed for " + sourceFont.name);
        }

        fontAsset.name = assetName;
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;

        const string preloadChars =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~\u00b7\u2013\u2014\u2026";
        string missing;
        fontAsset.TryAddCharacters(preloadChars, out missing);

        if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
        {
            fontAsset.atlasTextures[0].name = assetName + " Atlas";
        }
        if (fontAsset.material != null)
        {
            fontAsset.material.name = assetName + " Material";
        }

        AssetDatabase.CreateAsset(fontAsset, assetPath);
        if (fontAsset.atlasTextures != null)
        {
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                if (fontAsset.atlasTextures[i] != null)
                {
                    AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[i], fontAsset);
                }
            }
        }
        if (fontAsset.material != null)
        {
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
    }

    private static Material CreateOrUpdateUnderlayMaterial(
        TMP_FontAsset fontAsset, string matPath,
        float offsetX, float offsetY, float softness, float alpha)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(fontAsset.material);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.shader = fontAsset.material.shader;
            mat.CopyPropertiesFromMaterial(fontAsset.material);
        }

        mat.SetTexture("_MainTex", fontAsset.atlasTexture);
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, alpha));
        mat.SetFloat("_UnderlayOffsetX", offsetX);
        mat.SetFloat("_UnderlayOffsetY", offsetY);
        mat.SetFloat("_UnderlaySoftness", softness);
        mat.SetFloat("_UnderlayDilate", 0.05f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // -------------------------------------------------------------------------
    // 2. 4x SUPERSAMPLED BESPOKE SPRITES
    // -------------------------------------------------------------------------
    private static void GenerateAllSprites(AssetBundle assets)
    {
        assets.iconPulse = GenerateIconPulse(IconsDir + "/Icon_Pulse.png");
        assets.iconSprint = GenerateIconSprint(IconsDir + "/Icon_Sprint.png");
        assets.iconBiohazard = GenerateIconBiohazard(IconsDir + "/Icon_Biohazard.png");
        assets.iconRadioBar = GenerateIconRadioBar(IconsDir + "/Icon_RadioBar.png");
        assets.gradRightVignette = GenerateGradRightVignette(IconsDir + "/Gradient_RightVignette.png");
        assets.gradTopBanner = GenerateGradTopBanner(IconsDir + "/Gradient_TopBanner.png");
        assets.gradBottomCaption = GenerateGradBottomCaption(IconsDir + "/Gradient_BottomCaption.png");
        assets.frameDossier1px = GenerateFrameDossier1px(IconsDir + "/Frame_Dossier1px.png");
        assets.frameBracketSelected = GenerateFrameBracketSelected(IconsDir + "/Frame_BracketSelected.png");
        assets.crosshairReticle = GenerateCrosshairReticle(IconsDir + "/Crosshair_Reticle.png");

        assets.menuLeftGradient = GenerateMenuLeftGradient(SpritesDir + "/MenuLeftGradient.png");
        assets.tacticalPlayerArrow = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesDir + "/TacticalPlayerArrow.png");
        assets.barFillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesDir + "/RE_Bar_Fill.png");
    }

    private static Sprite GenerateMenuLeftGradient(string path)
    {
        const int w = 256;
        const int h = 4;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[w * h];
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1);
            byte a;
            if (u <= 0.28f)
            {
                a = 248;
            }
            else if (u >= 0.72f)
            {
                a = 0;
            }
            else
            {
                float t = (u - 0.28f) / 0.44f;
                float eased = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI);
                a = (byte)Mathf.RoundToInt(Mathf.Lerp(248f, 0f, eased));
            }
            Color32 col = new Color32(7, 8, 10, a);
            for (int y = 0; y < h; y++) pixels[y * w + x] = col;
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return SaveAndImportSprite(path, tex);
    }

    private static Sprite SaveAndImportSprite(string assetPath, Texture2D tex, Vector4? border = null, TextureWrapMode wrapMode = TextureWrapMode.Clamp)
    {
        string fullPath = Path.Combine(ProjectRoot, assetPath);
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = wrapMode;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            if (border.HasValue)
            {
                importer.spriteBorder = border.Value;
            }
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite GenerateIconPulse(string path)
    {
        const int sz = 64;
        Vector2[] pts =
        {
            new Vector2(4f, 32f),
            new Vector2(16f, 32f),
            new Vector2(20f, 37f),
            new Vector2(24f, 32f),
            new Vector2(28f, 32f),
            new Vector2(31f, 21f),
            new Vector2(35f, 52f),
            new Vector2(39f, 13f),
            new Vector2(43f, 32f),
            new Vector2(48f, 32f),
            new Vector2(52f, 39f),
            new Vector2(56f, 32f),
            new Vector2(60f, 32f)
        };

        return RenderSupersampled(path, sz, sz, delegate(Vector2 p)
        {
            float minD = 999f;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                float d = DistToSegment(p, pts[i], pts[i + 1]);
                if (d < minD) minD = d;
            }
            return minD <= 2.15f;
        }, new Color32(255, 255, 255, 255));
    }

    private static Sprite GenerateIconSprint(string path)
    {
        const int sz = 64;
        return RenderSupersampled(path, sz, sz, delegate(Vector2 p)
        {
            // Two crisp angled chevrons pointing right
            float d1 = Mathf.Min(
                DistToSegment(p, new Vector2(14f, 48f), new Vector2(29f, 32f)),
                DistToSegment(p, new Vector2(29f, 32f), new Vector2(14f, 16f)));
            float d2 = Mathf.Min(
                DistToSegment(p, new Vector2(32f, 48f), new Vector2(47f, 32f)),
                DistToSegment(p, new Vector2(47f, 32f), new Vector2(32f, 16f)));
            return Mathf.Min(d1, d2) <= 2.35f;
        }, new Color32(255, 255, 255, 255));
    }

    private static Sprite GenerateIconBiohazard(string path)
    {
        const int sz = 64;
        Vector2 c = new Vector2(32f, 32f);
        return RenderSupersampled(path, sz, sz, delegate(Vector2 p)
        {
            Vector2 v = p - c;
            float r = v.magnitude;

            // Inner containment ring
            if (r >= 5.2f && r <= 7.8f) return true;

            // 3 outer segmented containment arcs with crisp gaps at 90, 210, 330 degrees
            float ang = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            if (ang < 0f) ang += 360f;
            bool inGap = (Mathf.Abs(Mathf.DeltaAngle(ang, 90f)) < 11f)
                      || (Mathf.Abs(Mathf.DeltaAngle(ang, 210f)) < 11f)
                      || (Mathf.Abs(Mathf.DeltaAngle(ang, 330f)) < 11f);

            if (r >= 20.5f && r <= 23.6f && !inGap) return true;

            // 3 radial stabilizer ticks between inner ring and outer ring
            float[] tickAngles = { 90f, 210f, 330f };
            for (int i = 0; i < 3; i++)
            {
                float rad = tickAngles[i] * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                if (DistToSegment(p, c + dir * 10.5f, c + dir * 24.5f) <= 1.75f)
                {
                    return true;
                }
            }
            return false;
        }, new Color32(255, 255, 255, 255));
    }

    private static Sprite GenerateIconRadioBar(string path)
    {
        const int w = 16;
        const int h = 32;
        return RenderSupersampled(path, w, h, delegate(Vector2 p)
        {
            return DistToSegment(p, new Vector2(8f, 4f), new Vector2(8f, 28f)) <= 4.2f;
        }, new Color32(255, 255, 255, 255));
    }

    private static Sprite GenerateGradRightVignette(string path)
    {
        const int w = 128;
        const int h = 4;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[w * h];
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1);
            float eased = u < 0.12f ? 0f : Mathf.Pow((u - 0.12f) / 0.88f, 1.25f);
            byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(eased) * 228f); // #07080AE4
            Color32 col = new Color32(7, 8, 10, a);
            for (int y = 0; y < h; y++) pixels[y * w + x] = col;
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return SaveAndImportSprite(path, tex);
    }

    private static Sprite GenerateGradTopBanner(string path)
    {
        const int w = 256;
        const int h = 4;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[w * h];
        for (int x = 0; x < w; x++)
        {
            float distFromCenter = Mathf.Abs((x / (float)(w - 1)) - 0.5f) * 2f; // 0 at center, 1 at edge
            float falloff = distFromCenter <= 0.40f ? 1f : 0.5f + 0.5f * Mathf.Cos(((distFromCenter - 0.40f) / 0.60f) * Mathf.PI);
            byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(falloff) * 212f); // #07080AD4
            Color32 col = new Color32(7, 8, 10, a);
            for (int y = 0; y < h; y++) pixels[y * w + x] = col;
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return SaveAndImportSprite(path, tex);
    }

    private static Sprite GenerateGradBottomCaption(string path)
    {
        const int w = 4;
        const int h = 128;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            // y=0 is bottom in Texture2D; keep solid backing through caption body & header row, feather smoothly at top edge
            float v = y / (float)(h - 1);
            float falloff = v <= 0.78f ? 1f - 0.12f * (v / 0.78f) : Mathf.Lerp(0.88f, 0f, Mathf.Pow((v - 0.78f) / 0.22f, 1.35f));
            byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(falloff) * 228f); // #07080AE4
            Color32 col = new Color32(7, 8, 10, a);
            for (int x = 0; x < w; x++) pixels[y * w + x] = col;
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return SaveAndImportSprite(path, tex);
    }

    private static Sprite GenerateFrameDossier1px(string path)
    {
        const int sz = 32;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[sz * sz];
        Color32 border = new Color32(230, 225, 214, 46);  // #E6E1D62E
        Color32 fill = new Color32(13, 15, 19, 240);      // #0D0F13F0
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                bool isBorder = (x == 0 || x == sz - 1 || y == 0 || y == sz - 1);
                pixels[y * sz + x] = isBorder ? border : fill;
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return SaveAndImportSprite(path, tex, new Vector4(2f, 2f, 2f, 2f));
    }

    private static Sprite GenerateFrameBracketSelected(string path)
    {
        const int sz = 64;
        const int arm = 12;
        const int thick = 2;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[sz * sz];
        Color32 bracket = new Color32(230, 225, 214, 255); // #E6E1D6
        Color32 clear = new Color32(0, 0, 0, 0);

        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                bool leftEdge = x < thick;
                bool rightEdge = x >= sz - thick;
                bool bottomEdge = y < thick;
                bool topEdge = y >= sz - thick;
                bool xArm = x < arm || x >= sz - arm;
                bool yArm = y < arm || y >= sz - arm;

                bool hit = ((leftEdge || rightEdge) && yArm) || ((bottomEdge || topEdge) && xArm);
                pixels[y * sz + x] = hit ? bracket : clear;
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return SaveAndImportSprite(path, tex, new Vector4(14f, 14f, 14f, 14f));
    }

    private static Sprite GenerateCrosshairReticle(string path)
    {
        const int sz = 32;
        return RenderSupersampled(path, sz, sz, delegate(Vector2 p)
        {
            float dN = DistToSegment(p, new Vector2(16f, 21f), new Vector2(16f, 27f));
            float dS = DistToSegment(p, new Vector2(16f, 5f), new Vector2(16f, 11f));
            float dE = DistToSegment(p, new Vector2(21f, 16f), new Vector2(27f, 16f));
            float dW = DistToSegment(p, new Vector2(5f, 16f), new Vector2(11f, 16f));
            float d = Mathf.Min(Mathf.Min(dN, dS), Mathf.Min(dE, dW));
            return d <= 0.95f;
        }, new Color32(230, 225, 214, 255));
    }

    private static Sprite RenderSupersampled(string path, int w, int h, Func<Vector2, bool> hitTest, Color32 rgb, Vector4? border = null)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                {
                    for (int sx = 0; sx < 4; sx++)
                    {
                        Vector2 sample = new Vector2(x + (sx + 0.5f) * 0.25f, y + (sy + 0.5f) * 0.25f);
                        if (hitTest(sample)) hits++;
                    }
                }
                byte a = (byte)Mathf.RoundToInt((hits / 16f) * 255f);
                pixels[y * w + x] = new Color32(rgb.r, rgb.g, rgb.b, a);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return SaveAndImportSprite(path, tex, border);
    }

    private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + t * ab);
    }

    // -------------------------------------------------------------------------
    // 3. GENUINE ATMOSPHERIC MAIN MENU KEY ART FROM HORRORSCENE
    // -------------------------------------------------------------------------
    private static Sprite CaptureMainMenuKeyArt()
    {
        string assetPath = SpritesDir + "/MainMenuKeyArt.png";
        string fullPath = Path.Combine(ProjectRoot, assetPath);

        EditorSceneManager.OpenScene("Assets/Scenes/HorrorScene.unity", OpenSceneMode.Single);

        GameObject canvasGo = FindInScene("Canvas");
        GameObject resumeGo = FindInScene("Resumemenu");
        bool prevCanvas = canvasGo != null && canvasGo.activeSelf;
        bool prevResume = resumeGo != null && resumeGo.activeSelf;
        if (canvasGo != null) canvasGo.SetActive(false);
        if (resumeGo != null) resumeGo.SetActive(false);

        Camera refCam = Camera.main;
        GameObject tempCamGo = new GameObject("__TempMenuKeyArtCam");
        Camera cam = tempCamGo.AddComponent<Camera>();
        cam.clearFlags = refCam != null ? refCam.clearFlags : CameraClearFlags.Skybox;
        cam.backgroundColor = refCam != null ? refCam.backgroundColor : new Color(0.05f, 0.06f, 0.08f, 1f);
        cam.fieldOfView = 54f;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 600f;
        cam.allowHDR = true;

        // Position overlooking Quarantine Bridge & warm Checkpoint Lantern on right 60%
        tempCamGo.transform.position = new Vector3(454.8f, 29.0f, 149.8f);
        tempCamGo.transform.LookAt(new Vector3(457.5f, 28.8f, 168.0f));

        PostProcessLayer refPpl = refCam != null ? refCam.GetComponent<PostProcessLayer>() : null;
        if (refPpl != null)
        {
            PostProcessLayer ppl = tempCamGo.AddComponent<PostProcessLayer>();
            ppl.volumeTrigger = tempCamGo.transform;
            ppl.volumeLayer = refPpl.volumeLayer;
            ppl.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
        }

        const int w = 1920;
        const int h = 1080;
        RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        RenderTexture prevActive = RenderTexture.active;
        Texture2D tex = null;

        try
        {
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Debug.Log("[HorrorUIOverhaulV2] Captured MainMenuKeyArt.png from HorrorScene.");
        }
        finally
        {
            RenderTexture.active = prevActive;
            cam.targetTexture = null;
            if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tempCamGo);

            if (canvasGo != null) canvasGo.SetActive(prevCanvas);
            if (resumeGo != null) resumeGo.SetActive(prevResume);
        }

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    // -------------------------------------------------------------------------
    // 4A. MAIN MENU SCENE OVERHAUL
    // -------------------------------------------------------------------------
    private static void OverhaulMainMenu(AssetBundle assets)
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject canvasGo = FindInScene("Canvas");
        ConfigureCanvasScaler(canvasGo, 1920f, 1080f, 0.5f);

        // Background wired to MainMenuKeyArt with cold tint behind LeftScrim
        GameObject bgGo = FindChild(canvasGo.transform, "Background");
        if (bgGo != null)
        {
            StripDecorators(bgGo);
            Image bgImg = bgGo.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.sprite = assets.mainMenuKeyArt;
                bgImg.type = Image.Type.Simple;
                bgImg.preserveAspect = false;
                bgImg.color = Color.white;
            }

            GameObject scrim = EnsureChildUI(bgGo.transform, "LeftScrim");
            StretchFull(scrim);
            Image scrimImg = EnsureComponent<Image>(scrim);
            scrimImg.sprite = assets.menuLeftGradient;
            scrimImg.type = Image.Type.Simple;
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = false;
        }

        GameObject gameNameGo = FindChild(canvasGo.transform, "game name");
        if (gameNameGo != null) gameNameGo.SetActive(false);

        // Title block
        var titleGo = EnsureChildUI(canvasGo.transform, "TitleText");
        SetTopLeftRect(titleGo, 110f, -130f, 760f, 84f);
        var titleTmp = EnsureComponent<TextMeshProUGUI>(titleGo);
        StyleTMP(titleTmp, assets.requiemFont, assets.requiemMat, "OUTBREAK", 68f, ColBone, TextAlignmentOptions.Left, FontStyles.Normal, 10f);

        var hairGo = EnsureChildUI(canvasGo.transform, "TitleHairline");
        SetTopLeftRect(hairGo, 110f, -218f, 340f, 1f);
        var hairImg = EnsureComponent<Image>(hairGo);
        hairImg.sprite = null;
        hairImg.color = ColHairline;
        hairImg.raycastTarget = false;

        var subGo = EnsureChildUI(canvasGo.transform, "SubtitleText");
        SetTopLeftRect(subGo, 110f, -234f, 640f, 28f);
        var subTmp = EnsureComponent<TextMeshProUGUI>(subGo);
        StyleTMP(subTmp, assets.semiboldFont, assets.semiboldMat, "QUARANTINE SECTOR  \u00b7  DAYS 1\u20134", 13f, ColAsh, TextAlignmentOptions.Left, FontStyles.Normal, 4f);

        LoadScene loadSceneComp = UnityEngine.Object.FindAnyObjectByType<LoadScene>(FindObjectsInactive.Include);

        // 3 frameless left-aligned buttons with UIButtonFeedback (20px, 3.5 charSpacing, 56px vertical spacing)
        var playGo = FindChild(canvasGo.transform, "Play");
        if (playGo != null)
        {
            playGo.SetActive(true);
            SetTopLeftRect(playGo, 110f, -330f, 360f, 48f);
            StyleFramelessMenuButton(playGo, "NEW GAME", assets.semiboldFont, assets.semiboldMat, 20f, 3.5f, TextAlignmentOptions.MidlineLeft, true);
            if (loadSceneComp != null) BindPersistentAction(playGo.GetComponent<Button>(), loadSceneComp.LoadLevel);
        }

        var settingsGo = FindChild(canvasGo.transform, "Settings");
        if (settingsGo != null)
        {
            settingsGo.SetActive(true);
            SetTopLeftRect(settingsGo, 110f, -386f, 360f, 48f);
            StyleFramelessMenuButton(settingsGo, "SETTINGS", assets.semiboldFont, assets.semiboldMat, 20f, 3.5f, TextAlignmentOptions.MidlineLeft, true);
            if (loadSceneComp != null) BindPersistentAction(settingsGo.GetComponent<Button>(), loadSceneComp.OpenSettings);
        }

        var exitGo = FindChild(canvasGo.transform, "Exit");
        if (exitGo != null)
        {
            exitGo.SetActive(true);
            SetTopLeftRect(exitGo, 110f, -442f, 360f, 48f);
            StyleFramelessMenuButton(exitGo, "QUIT TO DESKTOP", assets.semiboldFont, assets.semiboldMat, 20f, 3.5f, TextAlignmentOptions.MidlineLeft, true);
            if (loadSceneComp != null) BindPersistentAction(exitGo.GetComponent<Button>(), loadSceneComp.ExitGame);
        }

        // Bottom-left BestRecordText
        var bestGo = EnsureChildUI(canvasGo.transform, "BestRecordText");
        var bestRt = bestGo.GetComponent<RectTransform>();
        bestRt.anchorMin = Vector2.zero;
        bestRt.anchorMax = Vector2.zero;
        bestRt.pivot = Vector2.zero;
        bestRt.anchoredPosition = new Vector2(110f, 60f);
        bestRt.sizeDelta = new Vector2(680f, 26f);
        var bestTmp = EnsureComponent<TextMeshProUGUI>(bestGo);
        StyleTMP(bestTmp, assets.regularFont, assets.bodyMat, "BEST SURVIVAL  \u00b7  0/4 DAYS  \u00b7  HIGH SCORE  00000", 13f, ColMuted, TextAlignmentOptions.Left, FontStyles.Normal, 1.5f);

        // Build SettingsModalPanel
        GameSettingsPanel settingsPanel = BuildSettingsModal(canvasGo.transform, "SettingsModalPanel", assets);

        // LoadingScreen
        var loadingGo = FindChild(canvasGo.transform, "LoadingScreen");
        TextMeshProUGUI loadingTmpRef = null;
        TextMeshProUGUI loadPercentTmpRef = null;
        if (loadingGo != null)
        {
            loadingGo.SetActive(false);
            StretchFull(loadingGo);
            Image lImg = loadingGo.GetComponent<Image>();
            if (lImg != null) { lImg.sprite = null; lImg.color = ColVoid; }

            var sliderGo = FindChild(loadingGo.transform, "Slider");
            if (sliderGo != null)
            {
                SetCenterRect(sliderGo, 0f, -34f, 460f, 3f);
                var slBg = FindChild(sliderGo.transform, "Background");
                if (slBg != null)
                {
                    StretchFull(slBg);
                    var img = slBg.GetComponent<Image>();
                    if (img != null) { img.sprite = null; img.color = Hex(0xE6, 0xE1, 0xD6, 0.12f); }
                }
                var fillArea = FindChild(sliderGo.transform, "Fill Area");
                if (fillArea != null)
                {
                    StretchFull(fillArea);
                    var fillGo = FindChild(fillArea.transform, "Fill");
                    if (fillGo != null)
                    {
                        StretchFull(fillGo);
                        var fImg = fillGo.GetComponent<Image>();
                        if (fImg != null) { fImg.sprite = null; fImg.color = ColBone; }
                    }
                }
            }

            var loadTxtGo = FindChild(loadingGo.transform, "Loading Text");
            if (loadTxtGo != null)
            {
                var legacyTxt = loadTxtGo.GetComponent<Text>();
                if (legacyTxt != null) { legacyTxt.enabled = false; legacyTxt.color = Color.clear; }
            }
            var loadTmpGo = EnsureChildUI(loadingGo.transform, "LoadingTMP");
            SetCenterRect(loadTmpGo, 0f, 12f, 460f, 34f);
            loadingTmpRef = EnsureComponent<TextMeshProUGUI>(loadTmpGo);
            StyleTMP(loadingTmpRef, assets.semiboldFont, assets.semiboldMat, "LOADING", 19f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 4f);

            var pctGo = FindChild(loadingGo.transform, "Loadpercentage");
            if (pctGo != null)
            {
                var legacyPct = pctGo.GetComponent<Text>();
                if (legacyPct != null) { legacyPct.enabled = false; legacyPct.color = Color.clear; }
            }
            var pctTmpGo = EnsureChildUI(loadingGo.transform, "LoadPercentTMP");
            SetCenterRect(pctTmpGo, 0f, -68f, 200f, 26f);
            loadPercentTmpRef = EnsureComponent<TextMeshProUGUI>(pctTmpGo);
            StyleTMP(loadPercentTmpRef, assets.regularFont, assets.bodyMat, "0%", 14f, ColAsh, TextAlignmentOptions.Center, FontStyles.Normal, 1f);

            loadingGo.transform.SetAsLastSibling();
        }

        if (loadSceneComp != null)
        {
            loadSceneComp.bestRecordText = bestTmp;
            loadSceneComp.settingsPanel = settingsPanel;
            loadSceneComp.loadingTmp = loadingTmpRef;
            loadSceneComp.loadPercentTmp = loadPercentTmpRef;
            EditorUtility.SetDirty(loadSceneComp);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // -------------------------------------------------------------------------
    // 4B. END SCREEN SCENE OVERHAUL
    // -------------------------------------------------------------------------
    private static void OverhaulEndScreen(AssetBundle assets)
    {
        string scenePath = "Assets/Scenes/EndScreen.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject canvasGo = FindInScene("Canvas");
        ConfigureCanvasScaler(canvasGo, 1920f, 1080f, 0.5f);

        var panelGo = FindChild(canvasGo.transform, "Panel");
        if (panelGo != null)
        {
            Image img = panelGo.GetComponent<Image>();
            if (img != null) { img.sprite = null; img.color = ColVoid; }
        }

        // Disable old full-screen invisible button
        var oldBtnGo = FindChild(canvasGo.transform, "Button");
        if (oldBtnGo != null) oldBtnGo.SetActive(false);

        var pressEscGo = FindChild(canvasGo.transform, "Press esc");
        if (pressEscGo != null) pressEscGo.SetActive(false);

        var endHeaderGo = EnsureChildUI(canvasGo.transform, "EndHeader");
        SetCenterRect(endHeaderGo, 0f, 210f, 720f, 68f);
        var ehTmp = EnsureComponent<TextMeshProUGUI>(endHeaderGo);
        StyleTMP(ehTmp, assets.requiemFont, assets.requiemMat, "SIGNAL LOST", 54f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 8f);

        var endHairGo = EnsureChildUI(canvasGo.transform, "EndHairline");
        SetCenterRect(endHairGo, 0f, 164f, 420f, 1f);
        var ehImg = EnsureComponent<Image>(endHairGo);
        ehImg.sprite = null;
        ehImg.color = ColHairline;
        ehImg.raycastTarget = false;

        var statsGo = FindChild(canvasGo.transform, "StatsSummaryText");
        if (statsGo != null)
        {
            SetCenterRect(statsGo, 0f, -10f, 560f, 300f);
            var stTmp = statsGo.GetComponent<TextMeshProUGUI>();
            if (stTmp != null)
            {
                string preview = ScoreManager.BuildSummaryText(false);
                StyleTMP(stTmp, assets.regularFont, assets.bodyMat, preview, 19f, ColBone, TextAlignmentOptions.Top, FontStyles.Normal, 0f);
                stTmp.lineSpacing = 12f;
                stTmp.raycastTarget = false;
            }
        }

        EndScreenLoad endScreenComp = UnityEngine.Object.FindAnyObjectByType<EndScreenLoad>(FindObjectsInactive.Include);

        // Crisp two-button action bar below dossier
        var retryBtnGo = CreateDossierButton(canvasGo.transform, "RetryButton", new Vector2(-110f, -210f), new Vector2(180f, 44f), "RETRY", assets);
        if (endScreenComp != null) BindPersistentAction(retryBtnGo.GetComponent<Button>(), endScreenComp.RetryOperation);

        var menuBtnGo = CreateDossierButton(canvasGo.transform, "MainMenuButton", new Vector2(110f, -210f), new Vector2(180f, 44f), "MAIN MENU", assets);
        if (endScreenComp != null) BindPersistentAction(menuBtnGo.GetComponent<Button>(), endScreenComp.LoadStartScene);

        var hintGo = EnsureChildUI(canvasGo.transform, "RetryHintText");
        SetCenterRect(hintGo, 0f, -264f, 420f, 24f);
        var hintTmp = EnsureComponent<TextMeshProUGUI>(hintGo);
        StyleTMP(hintTmp, assets.regularFont, assets.bodyMat, "[ENTER] RETRY", 12f, ColMuted, TextAlignmentOptions.Center, FontStyles.Normal, 2f);
        hintTmp.raycastTarget = false;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // -------------------------------------------------------------------------
    // 4C. HORROR SCENE OVERHAUL
    // -------------------------------------------------------------------------
    private static void OverhaulHorrorScene(AssetBundle assets)
    {
        string scenePath = "Assets/Scenes/HorrorScene.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject canvasGo = FindInScene("Canvas");
        GameObject resumeGo = FindInScene("Resumemenu");

        ConfigureCanvasScaler(canvasGo, 1920f, 1080f, 0.5f);
        ConfigureCanvasScaler(resumeGo, 1920f, 1080f, 0.5f);

        // Hide legacy hint if present
        var guiHint = FindChild(canvasGo.transform, "_GUI");
        if (guiHint != null) guiHint.SetActive(false);

        // --- MinimapPanel & Top-Left DaySurvivalHUD ---
        OverhaulMinimapAndDayHud(canvasGo, assets);

        // --- Top-Right PlayerStatusHUD ---
        OverhaulPlayerStatusHud(canvasGo, assets);

        // --- Bottom-Right RE_WeaponHUD ---
        OverhaulWeaponHud(canvasGo, assets);

        // --- Top-Center Banners ---
        OverhaulTopBanners(canvasGo, assets);

        // --- Bottom-Center CaptionPanel ---
        OverhaulCaptionPanel(canvasGo, assets);

        // --- PickupPannel & DoorMessage & PickupScript ---
        OverhaulPickupAndDoorPrompts(canvasGo, assets);

        // --- InventoryMenu ---
        OverhaulInventoryMenu(canvasGo, assets);

        // --- MissionOverlayPanel ([TAB] Field Log) ---
        OverhaulFieldLog(canvasGo, assets);

        // --- ScreenPointer ---
        var pointerGo = FindChild(canvasGo.transform, "ScreenPointer");
        if (pointerGo != null)
        {
            SetCenterRect(pointerGo, 0f, 0f, 10f, 10f);
            Image pImg = pointerGo.GetComponent<Image>();
            if (pImg != null)
            {
                pImg.sprite = assets.crosshairReticle;
                pImg.type = Image.Type.Simple;
                pImg.color = new Color(ColBone.r, ColBone.g, ColBone.b, 0.72f);
                pImg.raycastTarget = false;
            }
        }

        // --- Resumemenu (Pause) + PauseSettingsModalPanel ---
        OverhaulPauseMenu(resumeGo, assets);

        // --- YouWon ---
        OverhaulYouWon(canvasGo, assets);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void OverhaulMinimapAndDayHud(GameObject canvasGo, AssetBundle assets)
    {
        var minimapGo = FindChild(canvasGo.transform, "MinimapPanel");
        if (minimapGo != null)
        {
            SetTopLeftRect(minimapGo, 24f, -24f, 180f, 180f);
            var pMarker = FindChild(minimapGo.transform, "PlayerMarker");
            if (pMarker != null)
            {
                var img = pMarker.GetComponent<Image>();
                if (img != null && assets.tacticalPlayerArrow != null)
                {
                    img.sprite = assets.tacticalPlayerArrow;
                    img.color = ColBone;
                }
            }
            var compassRim = FindChild(minimapGo.transform, "CompassRim");
            if (compassRim != null)
            {
                var northGo = FindChild(compassRim.transform, "NorthMarker");
                if (northGo != null)
                {
                    var nTxt = northGo.GetComponent<Text>();
                    if (nTxt != null) nTxt.color = new Color(ColBone.r, ColBone.g, ColBone.b, 0.80f);
                }
            }
        }

        var dayHudGo = FindChild(canvasGo.transform, "DaySurvivalHUD");
        if (dayHudGo != null)
        {
            SetTopLeftRect(dayHudGo, 24f, -220f, 240f, 72f);
            DisableBackgroundAndDecorators(dayHudGo);

            var dTxt = FindChild(dayHudGo.transform, "DayText");
            if (dTxt != null)
            {
                SetTopLeftStretchRect(dTxt, 0f, 0f, 0f, 22f);
                var tmp = dTxt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "DAY 1 / 4", 17f, ColBone, TextAlignmentOptions.Left, FontStyles.Normal, 2f);
            }
            var tTxt = FindChild(dayHudGo.transform, "TimerText");
            if (tTxt != null)
            {
                SetTopLeftStretchRect(tTxt, 0f, -24f, 0f, 20f);
                var tmp = tTxt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "NEXT BORDER: 01:35", 13f, ColAsh, TextAlignmentOptions.Left, FontStyles.Normal, 1.5f);
            }
            var sTxt = FindChild(dayHudGo.transform, "ScoreHudText");
            if (sTxt != null)
            {
                SetTopLeftStretchRect(sTxt, 0f, -46f, 0f, 20f);
                var tmp = sTxt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, assets.regularFont, assets.bodyMat, "SCORE  00000   \u00b7   KILLS  0", 12.5f, ColMuted, TextAlignmentOptions.Left, FontStyles.Normal, 1f);
            }
        }

        var scoreToastGo = FindChild(canvasGo.transform, "ScorePopupToast");
        if (scoreToastGo != null)
        {
            SetTopLeftRect(scoreToastGo, 24f, -304f, 380f, 26f);
            var tmp = scoreToastGo.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "", 13.5f, ColBone, TextAlignmentOptions.Left, FontStyles.Normal, 1f);
        }

        var stealthGo = FindChild(canvasGo.transform, "HiddenStatusBadge");
        if (stealthGo != null)
        {
            SetTopLeftRect(stealthGo, 24f, -332f, 340f, 26f);
            var tmp = stealthGo.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "STEALTH  \u00b7  HIDDEN", 13f, ColAsh, TextAlignmentOptions.TopLeft, FontStyles.Normal, 1.5f);
        }
    }

    private static void OverhaulPlayerStatusHud(GameObject canvasGo, AssetBundle assets)
    {
        var statusHudGo = FindChild(canvasGo.transform, "PlayerStatusHUD");
        if (statusHudGo == null) return;

        StripDecorators(statusHudGo);
        var rt = statusHudGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -24f);
        rt.sizeDelta = new Vector2(284f, 174f);

        Image bgImg = EnsureComponent<Image>(statusHudGo);
        bgImg.enabled = true;
        bgImg.sprite = assets.gradRightVignette;
        bgImg.type = Image.Type.Simple;
        bgImg.color = Color.white;
        bgImg.raycastTarget = false;

        var condGo = FindChild(statusHudGo.transform, "ConditionText");
        if (condGo != null)
        {
            var crt = condGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = new Vector2(0f, -8f);
            crt.sizeDelta = new Vector2(-24f, 24f);
            var tmp = condGo.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "FINE", 17f, ColBone, TextAlignmentOptions.Right, FontStyles.Normal, 3f);
        }

        Image healthFill = StyleTelemetryRow(FindChild(statusHudGo.transform, "HealthRow"), -38f, "HEALTH", "100",
            HorrorUITheme.HealthFine, assets.iconPulse, assets, false, false);

        Image staminaTrackFrame;
        TextMeshProUGUI staminaBadge;
        Image staminaFill = StyleTelemetryRow(FindChild(statusHudGo.transform, "StaminaRow"), -82f, "STAMINA", "100",
            HorrorUITheme.StaminaReady, assets.iconSprint, assets, true, false, out staminaTrackFrame, out staminaBadge);

        Image infectionFill = StyleTelemetryRow(FindChild(statusHudGo.transform, "InfectionRow"), -126f, "INFECTION", "0%",
            new Color(ColMuted.r, ColMuted.g, ColMuted.b, 0.45f), assets.iconBiohazard, assets, false, true);

        MainGui mainGui = canvasGo.GetComponent<MainGui>();
        if (mainGui != null)
        {
            mainGui.healthBarFill = healthFill;
            mainGui.staminaBarFill = staminaFill;
            mainGui.infectionBarFill = infectionFill;
            mainGui.staminaTrackFrame = staminaTrackFrame;
            mainGui.staminaStateBadge = staminaBadge;
            EditorUtility.SetDirty(mainGui);
        }
    }

    private static Image StyleTelemetryRow(
        GameObject rowGo, float yOffset, string label, string valText, Color fillColor,
        Sprite iconSprite, AssetBundle assets, bool isStamina, bool isInfection)
    {
        Image dummyFrame;
        TextMeshProUGUI dummyBadge;
        return StyleTelemetryRow(rowGo, yOffset, label, valText, fillColor, iconSprite, assets, isStamina, isInfection, out dummyFrame, out dummyBadge);
    }

    private static Image StyleTelemetryRow(
        GameObject rowGo, float yOffset, string label, string valText, Color fillColor,
        Sprite iconSprite, AssetBundle assets, bool isStamina, bool isInfection,
        out Image trackFrameOut, out TextMeshProUGUI badgeOut)
    {
        trackFrameOut = null;
        badgeOut = null;
        if (rowGo == null) return null;

        var rowRt = rowGo.GetComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0f, 1f);
        rowRt.anchorMax = new Vector2(1f, 1f);
        rowRt.pivot = new Vector2(0.5f, 1f);
        rowRt.anchoredPosition = new Vector2(0f, yOffset);
        rowRt.sizeDelta = new Vector2(-24f, 36f);

        // 14x14 crisp icon
        var iconGo = EnsureChildUI(rowGo.transform, "Icon");
        var iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 1f);
        iconRt.anchorMax = new Vector2(0f, 1f);
        iconRt.pivot = new Vector2(0f, 1f);
        iconRt.anchoredPosition = new Vector2(0f, -2f);
        iconRt.sizeDelta = new Vector2(14f, 14f);
        var iconImg = EnsureComponent<Image>(iconGo);
        iconImg.sprite = iconSprite;
        iconImg.type = Image.Type.Simple;
        iconImg.preserveAspect = true;
        iconImg.color = ColAsh;
        iconImg.raycastTarget = false;

        var lbl = FindChild(rowGo.transform, "Label");
        if (lbl != null)
        {
            var rt = lbl.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(20f, 0f);
            rt.sizeDelta = new Vector2(105f, 18f);
            var tmp = lbl.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, label, 12f, ColAsh, TextAlignmentOptions.TopLeft, FontStyles.Normal, 2f);
        }

        if (isStamina)
        {
            var badgeGo = EnsureChildUI(rowGo.transform, "StaminaExhaustedBadge");
            var brt = badgeGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(114f, -1f);
            brt.sizeDelta = new Vector2(92f, 16f);
            badgeOut = EnsureComponent<TextMeshProUGUI>(badgeGo);
            StyleTMP(badgeOut, assets.semiboldFont, assets.semiboldMat, "EXHAUSTED", 10.5f, HorrorUITheme.StaminaExhausted, TextAlignmentOptions.TopLeft, FontStyles.Normal, 1.5f);
            badgeOut.raycastTarget = false;
            badgeGo.SetActive(false);
        }

        var val = FindChild(rowGo.transform, "Value");
        if (val != null)
        {
            var rt = val.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(0f, 0f);
            rt.sizeDelta = new Vector2(72f, 18f);
            var tmp = val.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, valText, 14f, ColBone, TextAlignmentOptions.Right, FontStyles.Normal, 0f);
        }

        Image fillImg = null;
        var track = FindChild(rowGo.transform, "Track");
        if (track != null)
        {
            SetTopStretchRect(track, 0f, -22f, 0f, 6f);
            var tImg = track.GetComponent<Image>();
            if (tImg != null)
            {
                tImg.sprite = null;
                tImg.type = Image.Type.Simple;
                tImg.color = new Color(ColVoid.r, ColVoid.g, ColVoid.b, 0.627f); // #07080AA0
                tImg.raycastTarget = false;
            }

            // 1px track border frame
            var frameGo = EnsureChildUI(track.transform, "TrackFrame");
            StretchFull(frameGo);
            frameGo.GetComponent<RectTransform>().offsetMin = new Vector2(-1f, -1f);
            frameGo.GetComponent<RectTransform>().offsetMax = new Vector2(1f, 1f);
            var frameImg = EnsureComponent<Image>(frameGo);
            frameImg.sprite = assets.frameDossier1px;
            frameImg.type = Image.Type.Sliced;
            frameImg.fillCenter = false;
            frameImg.color = new Color(ColBone.r, ColBone.g, ColBone.b, 0.14f);
            frameImg.raycastTarget = false;
            trackFrameOut = frameImg;

            var fill = FindChild(track.transform, "Fill");
            if (fill != null)
            {
                StretchFull(fill);
                fillImg = fill.GetComponent<Image>();
                if (fillImg != null)
                {
                    if (assets.barFillSprite != null) fillImg.sprite = assets.barFillSprite;
                    fillImg.type = Image.Type.Filled;
                    fillImg.fillMethod = Image.FillMethod.Horizontal;
                    fillImg.color = fillColor;
                    fillImg.fillAmount = valText == "0%" ? 0f : 1f;
                    fillImg.raycastTarget = false;
                }
            }

            if (isStamina)
            {
                CreateTrackNotch(track.transform, "StaminaThresholdNotch", 0.20f);
            }
            if (isInfection)
            {
                CreateTrackNotch(track.transform, "InfectionNotch50", 0.50f);
                CreateTrackNotch(track.transform, "InfectionNotch90", 0.90f);
            }
        }

        return fillImg;
    }

    private static void CreateTrackNotch(Transform trackTransform, string name, float normalizedX)
    {
        var notchGo = EnsureChildUI(trackTransform, name);
        var rt = notchGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(normalizedX, 0.5f);
        rt.anchorMax = new Vector2(normalizedX, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(2f, 10f);
        var img = EnsureComponent<Image>(notchGo);
        img.sprite = null;
        img.color = new Color(ColBone.r, ColBone.g, ColBone.b, 0.42f);
        img.raycastTarget = false;
        notchGo.transform.SetAsLastSibling();
    }

    private static void OverhaulWeaponHud(GameObject canvasGo, AssetBundle assets)
    {
        var weaponHudGo = FindChild(canvasGo.transform, "RE_WeaponHUD");
        if (weaponHudGo == null) return;

        var rt = weaponHudGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-24f, 24f);
        rt.sizeDelta = new Vector2(310f, 66f);
        DisableBackgroundAndDecorators(weaponHudGo);

        var wName = FindChild(weaponHudGo.transform, "WeaponName");
        if (wName != null)
        {
            SetTopStretchRect(wName, 0f, -4f, 0f, 22f);
            var tmp = wName.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "COMBAT KNIFE", 13.5f, Hex(0xC8, 0xC3, 0xB8, 1f), TextAlignmentOptions.Right, FontStyles.Normal, 2.5f);
        }
        var wAmmo = FindChild(weaponHudGo.transform, "WeaponAmmo");
        if (wAmmo != null)
        {
            var rtA = wAmmo.GetComponent<RectTransform>();
            rtA.anchorMin = new Vector2(0f, 0f);
            rtA.anchorMax = new Vector2(1f, 0f);
            rtA.pivot = new Vector2(0.5f, 0f);
            rtA.anchoredPosition = new Vector2(0f, 4f);
            rtA.sizeDelta = new Vector2(0f, 34f);
            var tmp = wAmmo.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "MELEE", 21f, ColBone, TextAlignmentOptions.Right, FontStyles.Normal, 1f);
        }
    }

    private static void OverhaulTopBanners(GameObject canvasGo, AssetBundle assets)
    {
        var morningBanner = FindChild(canvasGo.transform, "MorningWarningBanner");
        if (morningBanner != null)
        {
            morningBanner.SetActive(false);
            SetTopCenterRect(morningBanner, 0f, -24f, 820f, 88f);
            StripDecorators(morningBanner);
            var bg = EnsureComponent<Image>(morningBanner);
            bg.enabled = true;
            bg.sprite = assets.gradTopBanner;
            bg.type = Image.Type.Simple;
            bg.color = Color.white;
            bg.raycastTarget = false;

            var wt = FindChild(morningBanner.transform, "WarningTitle");
            if (wt != null)
            {
                SetTopStretchRect(wt, 0f, -6f, -32f, 26f);
                var tmp = wt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "DAY 1  \u00b7  CONTAINMENT BREACH", 19f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 4f);
            }
            var div = EnsureChildUI(morningBanner.transform, "Hairline");
            SetTopCenterRect(div, 0f, -36f, 380f, 1f);
            var divImg = EnsureComponent<Image>(div);
            divImg.sprite = null;
            divImg.color = ColHairline;
            divImg.raycastTarget = false;

            var ws = FindChild(morningBanner.transform, "WarningSubtitle");
            if (ws != null)
            {
                SetTopStretchRect(ws, 0f, -42f, -48f, 38f);
                var tmp = ws.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, assets.regularFont, assets.bodyMat, "Walkers approaching. Search Police Armory & The Rusty Club for Molotov supplies.", 14.5f, ColAsh, TextAlignmentOptions.Center, FontStyles.Normal, 0f);
            }
        }

        var missionBanner = FindChild(canvasGo.transform, "MissionBanner");
        if (missionBanner != null)
        {
            missionBanner.SetActive(false);
            SetTopCenterRect(missionBanner, 0f, -24f, 820f, 88f);
            StripDecorators(missionBanner);
            var bg = EnsureComponent<Image>(missionBanner);
            bg.enabled = true;
            bg.sprite = assets.gradTopBanner;
            bg.type = Image.Type.Simple;
            bg.color = Color.white;
            bg.raycastTarget = false;

            var mt = FindChild(missionBanner.transform, "Title");
            if (mt != null)
            {
                SetTopStretchRect(mt, 0f, -6f, -32f, 24f);
                var tmp = mt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "OBJECTIVE", 18f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 4f);
            }
            var div = EnsureChildUI(missionBanner.transform, "Hairline");
            SetTopCenterRect(div, 0f, -34f, 380f, 1f);
            var divImg = EnsureComponent<Image>(div);
            divImg.sprite = null;
            divImg.color = ColHairline;
            divImg.raycastTarget = false;

            var ms = FindChild(missionBanner.transform, "Subtitle");
            if (ms != null)
            {
                SetTopStretchRect(ms, 0f, -40f, -48f, 42f);
                var tmp = ms.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, assets.regularFont, assets.bodyMat, "Find Safe Spot, Craft Molotov & Survive Night 1\n<size=12><color=#9A968D>[TAB] FIELD LOG</color></size>", 14.5f, ColAsh, TextAlignmentOptions.Center, FontStyles.Normal, 0f);
            }
        }

        var dayTrans = FindChild(canvasGo.transform, "DayTransitionBanner");
        if (dayTrans != null)
        {
            dayTrans.SetActive(false);
            SetCenterRect(dayTrans, 0f, 0f, 1920f, 128f);
            StripDecorators(dayTrans);
            var img = dayTrans.GetComponent<Image>();
            if (img != null) { img.sprite = null; img.color = new Color(ColVoid.r, ColVoid.g, ColVoid.b, 0.80f); }
            var tt = FindChild(dayTrans.transform, "TransitionText");
            if (tt != null)
            {
                var tmp = tt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "DAY 1 SURVIVED\nSECTOR BORDER UNLOCKED", 21f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 3f);
            }
        }
    }

    private static void OverhaulCaptionPanel(GameObject canvasGo, AssetBundle assets)
    {
        var captionPanel = FindChild(canvasGo.transform, "CaptionPanel");
        if (captionPanel == null) return;

        captionPanel.SetActive(false);
        var cRt = captionPanel.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0.5f, 0f);
        cRt.anchorMax = new Vector2(0.5f, 0f);
        cRt.pivot = new Vector2(0.5f, 0f);
        cRt.anchoredPosition = new Vector2(0f, 24f);
        cRt.sizeDelta = new Vector2(800f, 106f);
        StripDecorators(captionPanel);

        var cImg = EnsureComponent<Image>(captionPanel);
        cImg.enabled = true;
        cImg.sprite = assets.gradBottomCaption;
        cImg.type = Image.Type.Simple;
        cImg.color = Color.white;
        cImg.raycastTarget = false;

        CanvasGroup cg = EnsureComponent<CanvasGroup>(captionPanel);
        cg.alpha = 1f;
        cg.interactable = false;
        cg.blocksRaycasts = false;

        // 1px top hairline
        var topLine = EnsureChildUI(captionPanel.transform, "CaptionTopHairline");
        SetTopStretchRect(topLine, 0f, 0f, 0f, 1f);
        var tlImg = EnsureComponent<Image>(topLine);
        tlImg.sprite = null;
        tlImg.color = ColHairline;
        tlImg.raycastTarget = false;

        // RadioIndicator container with 3 Icon_RadioBar bars
        var radInd = EnsureChildUI(captionPanel.transform, "RadioIndicator");
        var rRt = radInd.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0f, 1f);
        rRt.anchorMax = new Vector2(0f, 1f);
        rRt.pivot = new Vector2(0f, 0.5f);
        rRt.anchoredPosition = new Vector2(24f, -18f);
        rRt.sizeDelta = new Vector2(18f, 14f);
        var oldRadImg = radInd.GetComponent<Image>();
        if (oldRadImg != null) oldRadImg.enabled = false;

        float[] barHeights = { 9f, 14f, 11f };
        Image[] signalBars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var barGo = EnsureChildUI(radInd.transform, "RadioBar_" + i);
            var brt = barGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(0f, 0f);
            brt.pivot = new Vector2(0f, 0f);
            brt.anchoredPosition = new Vector2(i * 6f, 0f);
            brt.sizeDelta = new Vector2(4f, barHeights[i]);
            var bImg = EnsureComponent<Image>(barGo);
            bImg.sprite = assets.iconRadioBar;
            bImg.type = Image.Type.Simple;
            bImg.color = ColBone;
            bImg.raycastTarget = false;
            signalBars[i] = bImg;
        }
        radInd.SetActive(false);

        var spkGo = FindChild(captionPanel.transform, "SpeakerText");
        if (spkGo != null)
        {
            var sRt = spkGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(0.70f, 1f);
            sRt.pivot = new Vector2(0f, 1f);
            sRt.anchoredPosition = new Vector2(48f, -10f);
            sRt.sizeDelta = new Vector2(-48f, 18f);
            var tmp = spkGo.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "CAPTAIN  \u00b7  RADIO", 12.5f, ColAsh, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, 2.5f);
        }

        var tipGo = FindChild(captionPanel.transform, "CaptionTip");
        TextMeshProUGUI tipTmp = null;
        if (tipGo != null)
        {
            var tRt = tipGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(1f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(1f, 1f);
            tRt.anchoredPosition = new Vector2(-24f, -10f);
            tRt.sizeDelta = new Vector2(180f, 18f);
            tipTmp = tipGo.GetComponent<TextMeshProUGUI>();
            if (tipTmp != null) StyleTMP(tipTmp, assets.regularFont, assets.bodyMat, "[C] CAPTIONS ON", 11.5f, ColAsh, TextAlignmentOptions.MidlineRight, FontStyles.Normal, 1f);
        }

        var bodyGo = FindChild(captionPanel.transform, "CaptionBodyText");
        if (bodyGo != null)
        {
            var bRt = bodyGo.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.offsetMin = new Vector2(24f, 12f);
            bRt.offsetMax = new Vector2(-24f, -36f);
            var tmp = bodyGo.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                StyleTMP(tmp, assets.regularFont, assets.bodyMat, "", 18f, ColBone, TextAlignmentOptions.TopLeft, FontStyles.Normal, 0f);
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 16f;
                tmp.fontSizeMax = 19f;
                tmp.lineSpacing = 4f;
                tmp.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        var dsm = UnityEngine.Object.FindAnyObjectByType<DaySurvivalManager>(FindObjectsInactive.Include);
        if (dsm != null)
        {
            dsm.radioIndicatorObject = radInd;
            dsm.captionCanvasGroup = cg;
            dsm.captionToggleStatusText = tipTmp;
            dsm.radioSignalBars = signalBars;
            EditorUtility.SetDirty(dsm);
        }
    }

    private static void OverhaulPickupAndDoorPrompts(GameObject canvasGo, AssetBundle assets)
    {
        PickupScript pickupScript = UnityEngine.Object.FindAnyObjectByType<PickupScript>(FindObjectsInactive.Include);
        if (pickupScript != null)
        {
            pickupScript.weaponSprite = new Sprite[]
            {
                LoadBigIcon("KnifeB.png"),
                LoadBigIcon("CleaverB.png"),
                LoadBigIcon("BatB.png"),
                LoadBigIcon("AxeB.png"),
                LoadBigIcon("PistolB.png"),
                LoadBigIcon("ShotgunB.png"),
                LoadBigIcon("SprayCanB.png"),
                LoadBigIcon("BottleB.png"),
                LoadBigIcon("BottleB.png")
            };

            pickupScript.itemSprite = new Sprite[]
            {
                LoadBigIcon("FlashlightB.png"),
                LoadBigIcon("NightVisionB.png"),
                LoadBigIcon("LighterB.png"),
                LoadBigIcon("RagsB.png"),
                LoadBigIcon("HealthPackB.png"),
                LoadBigIcon("PillsB.png"),
                LoadBigIcon("AppleB.png"),
                LoadBigIcon("WaterB.png"),
                LoadBigIcon("FlashLightBatteryB.png"),
                LoadBigIcon("NightVisionBatteryB.png"),
                LoadBigIcon("HouseKeyB.png"),
                LoadBigIcon("CabinKeyB.png"),
                LoadBigIcon("JerryCanB.png")
            };

            pickupScript.ammoSprite = new Sprite[]
            {
                LoadAmmoIcon("GunBulletsB.png"),
                LoadAmmoIcon("ShotgunAmmoB.png")
            };
        }

        // Compact bottom-center Interact Strip for PickupPannel
        var pickupGo = FindChild(canvasGo.transform, "PickupPannel");
        TextMeshProUGUI mainTitleTmp = null;
        TextMeshProUGUI actionTmp = null;
        if (pickupGo != null)
        {
            pickupGo.SetActive(false);
            var oldBtn = pickupGo.GetComponent<Button>();
            if (oldBtn != null) UnityEngine.Object.DestroyImmediate(oldBtn);

            var rt = pickupGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 144f);
            rt.sizeDelta = new Vector2(360f, 56f);

            var bgImg = EnsureComponent<Image>(pickupGo);
            bgImg.sprite = assets.frameDossier1px;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;

            var mainIconGo = FindChild(pickupGo.transform, "Mainicon");
            if (mainIconGo != null)
            {
                var irt = mainIconGo.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 0.5f);
                irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(12f, 0f);
                irt.sizeDelta = new Vector2(42f, 42f);
                var iImg = mainIconGo.GetComponent<Image>();
                if (iImg != null)
                {
                    iImg.sprite = LoadBigIcon("CleaverB.png");
                    iImg.preserveAspect = true;
                    iImg.raycastTarget = false;
                }
            }

            var oldTitleGo = FindChild(pickupGo.transform, "MAinTitle");
            if (oldTitleGo != null) oldTitleGo.SetActive(false);

            var oldActGo = FindChild(pickupGo.transform, "Action");
            if (oldActGo != null) oldActGo.SetActive(false);

            var titleTmpGo = EnsureChildUI(pickupGo.transform, "MainTitleTMP");
            var trt = titleTmpGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.5f);
            trt.anchorMax = new Vector2(1f, 0.5f);
            trt.pivot = new Vector2(0f, 0.5f);
            trt.anchoredPosition = new Vector2(64f, 8f);
            trt.sizeDelta = new Vector2(-78f, 22f);
            mainTitleTmp = EnsureComponent<TextMeshProUGUI>(titleTmpGo);
            StyleTMP(mainTitleTmp, assets.semiboldFont, assets.semiboldMat, "Combat Cleaver", 15f, ColBone, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, 0.5f);
            mainTitleTmp.raycastTarget = false;

            var actTmpGo = EnsureChildUI(pickupGo.transform, "ActionTMP");
            var art = actTmpGo.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0f, 0.5f);
            art.anchorMax = new Vector2(1f, 0.5f);
            art.pivot = new Vector2(0f, 0.5f);
            art.anchoredPosition = new Vector2(64f, -11f);
            art.sizeDelta = new Vector2(-78f, 18f);
            actionTmp = EnsureComponent<TextMeshProUGUI>(actTmpGo);
            StyleTMP(actionTmp, assets.regularFont, assets.bodyMat, "[E] PICK UP", 12f, ColAsh, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, 1.5f);
            actionTmp.raycastTarget = false;
        }

        // DoorMessage at same (0, 144) slot with Frame_Dossier1px + TMP child
        var doorMsgGo = FindChild(canvasGo.transform, "DoorMessage");
        TextMeshProUGUI doorTmp = null;
        if (doorMsgGo != null)
        {
            doorMsgGo.SetActive(false);
            var oldTxt = doorMsgGo.GetComponent<Text>();
            if (oldTxt != null) UnityEngine.Object.DestroyImmediate(oldTxt);

            var drt = doorMsgGo.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.5f, 0f);
            drt.anchorMax = new Vector2(0.5f, 0f);
            drt.pivot = new Vector2(0.5f, 0f);
            drt.anchoredPosition = new Vector2(0f, 144f);
            drt.sizeDelta = new Vector2(420f, 44f);

            var dBg = EnsureComponent<Image>(doorMsgGo);
            dBg.sprite = assets.frameDossier1px;
            dBg.type = Image.Type.Sliced;
            dBg.color = Color.white;
            dBg.raycastTarget = false;

            var doorTmpGo = EnsureChildUI(doorMsgGo.transform, "DoorMessageTMP");
            StretchFull(doorTmpGo);
            doorTmp = EnsureComponent<TextMeshProUGUI>(doorTmpGo);
            StyleTMP(doorTmp, assets.semiboldFont, assets.semiboldMat, "[E] Open Door", 15f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 1f);
            doorTmp.raycastTarget = false;
        }

        if (pickupScript != null)
        {
            pickupScript.mainTitleTmp = mainTitleTmp;
            pickupScript.actionTmp = actionTmp;
            pickupScript.doorMessage = null;
            pickupScript.doorMessageTmp = doorTmp;
            EditorUtility.SetDirty(pickupScript);
        }
    }

    private static void OverhaulInventoryMenu(GameObject canvasGo, AssetBundle assets)
    {
        var invGo = FindChild(canvasGo.transform, "InventoryMenu");
        if (invGo == null) return;

        ResetScalesRecursive(invGo.transform);
        invGo.SetActive(false);
        StretchFull(invGo);

        var invImg = invGo.GetComponent<Image>();
        if (invImg != null)
        {
            invImg.enabled = true;
            invImg.sprite = null;
            invImg.color = new Color(ColVoid.r, ColVoid.g, ColVoid.b, 0.72f);
            invImg.raycastTarget = true;
        }

        var caseFrame = EnsureChildUI(invGo.transform, "InventoryCaseFrame");
        caseFrame.transform.SetAsFirstSibling();
        SetCenterRect(caseFrame, 0f, 0f, 1180f, 640f);
        var cfImg = EnsureComponent<Image>(caseFrame);
        cfImg.sprite = assets.frameDossier1px;
        cfImg.type = Image.Type.Sliced;
        cfImg.color = Color.white;
        cfImg.raycastTarget = false;

        var vDiv = EnsureChildUI(caseFrame.transform, "CaseVerticalDivider");
        SetCenterRect(vDiv, 0f, -12f, 1f, 520f);
        var vdImg = EnsureComponent<Image>(vDiv);
        vdImg.sprite = null;
        vdImg.color = ColHairline;
        vdImg.raycastTarget = false;

        var hDiv = EnsureChildUI(caseFrame.transform, "CaseHeaderDivider");
        SetCenterRect(hDiv, 0f, 240f, 1100f, 1f);
        var hdImg = EnsureComponent<Image>(hDiv);
        hdImg.sprite = null;
        hdImg.color = ColHairline;
        hdImg.raycastTarget = false;

        var invHeader = EnsureChildUI(caseFrame.transform, "InventoryHeaderTitle");
        SetCenterRect(invHeader, 410f, 272f, 260f, 34f);
        var ihTmp = EnsureComponent<TextMeshProUGUI>(invHeader);
        StyleTMP(ihTmp, assets.semiboldFont, assets.semiboldMat, "INVENTORY", 14f, ColAsh, TextAlignmentOptions.Right, FontStyles.Normal, 5f);

        var footerHintGo = EnsureChildUI(caseFrame.transform, "InventoryFooterHint");
        SetCenterRect(footerHintGo, 0f, -296f, 1080f, 22f);
        var footerTmp = EnsureComponent<TextMeshProUGUI>(footerHintGo);
        StyleTMP(footerTmp, assets.regularFont, assets.bodyMat, "[1-8] EQUIP  \u00b7  [M] CRAFT MOLOTOV  \u00b7  [I / ESC] CLOSE", 12f, ColMuted, TextAlignmentOptions.Center, FontStyles.Normal, 1.5f);
        footerTmp.raycastTarget = false;

        var useWepTab = FindChild(invGo.transform, "Use Weapon");
        if (useWepTab != null)
        {
            SetCenterRect(useWepTab, -475f, 272f, 130f, 38f);
            StyleMatteActionButton(useWepTab, "WEAPONS", assets, 13.5f);
        }
        var itemsTab = FindChild(invGo.transform, "Items Button");
        if (itemsTab != null)
        {
            SetCenterRect(itemsTab, -335f, 272f, 130f, 38f);
            StyleMatteActionButton(itemsTab, "ITEMS", assets, 13.5f);
        }

        // weaponMenu
        var wepMenu = FindChild(invGo.transform, "weaponMenu");
        if (wepMenu != null)
        {
            wepMenu.SetActive(true);
            SetCenterRect(wepMenu, 0f, 0f, 1180f, 640f);

            string[] wepNames =
            {
                "knife(Button)", "Cleaver(Button)", "bat(button)",
                "Axe(button)", "Pistol(Button)", "ShotGun(Button)",
                "Spray(Button0", "Molotov(Button)"
            };
            Sprite[] wepSprites =
            {
                LoadBigIcon("KnifeB.png"),
                LoadBigIcon("CleaverB.png"),
                LoadBigIcon("BatB.png"),
                LoadBigIcon("AxeB.png"),
                LoadBigIcon("PistolB.png"),
                LoadBigIcon("ShotgunB.png"),
                LoadBigIcon("SprayCanB.png"),
                LoadBigIcon("BottleB.png")
            };
            Vector2[] wepPos =
            {
                new Vector2(-465f, 165f), new Vector2(-335f, 165f), new Vector2(-205f, 165f),
                new Vector2(-465f, 35f),  new Vector2(-335f, 35f),  new Vector2(-205f, 35f),
                new Vector2(-335f, -95f), new Vector2(-465f, -95f)
            };

            for (int i = 0; i < wepNames.Length; i++)
            {
                var bgSlot = EnsureChildUI(wepMenu.transform, "WeaponSlotBG_" + i);
                bgSlot.transform.SetAsFirstSibling();
                SetCenterRect(bgSlot, wepPos[i].x, wepPos[i].y, 112f, 112f);
                var bgImg = EnsureComponent<Image>(bgSlot);
                bgImg.sprite = assets.frameDossier1px;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
                bgImg.raycastTarget = false;

                var bGo = FindChild(wepMenu.transform, wepNames[i]);
                if (bGo != null)
                {
                    SetCenterRect(bGo, wepPos[i].x, wepPos[i].y, 92f, 92f);
                    StyleInventorySlotButton(bGo, wepSprites[i]);
                }
            }

            var wepSelGo = EnsureChildUI(wepMenu.transform, "WeaponSelectionFrame");
            SetCenterRect(wepSelGo, wepPos[0].x, wepPos[0].y, 112f, 112f);
            var wsImg = EnsureComponent<Image>(wepSelGo);
            wsImg.sprite = assets.frameBracketSelected;
            wsImg.type = Image.Type.Sliced;
            wsImg.color = ColBone;
            wsImg.raycastTarget = false;

            TextMeshProUGUI wepTitleTmp, wepDescTmp, wepAmtTmp, wepEqTmp;
            StyleInventoryDetailPane(
                wepMenu.transform,
                "KnifeOverveiw", "BArr", "Title", "Discription", "amount text",
                assets, "Combat Knife", "Standard survival knife. Reliable close-quarters melee.", "QTY: 1", "EQUIPPED",
                out wepTitleTmp, out wepDescTmp, out wepAmtTmp, out wepEqTmp
            );

            var wi = wepMenu.GetComponent<WeaponInventory>();
            if (wi != null)
            {
                wi.titleTmp = wepTitleTmp;
                wi.discriptionTmp = wepDescTmp;
                wi.amtTmp = wepAmtTmp;
                wi.selectionFrame = wepSelGo.GetComponent<RectTransform>();
                wi.equippedBadgeTmp = wepEqTmp;
                if (wi.bigIcon != null) wi.bigIcon.sprite = wepSprites[0];
                EditorUtility.SetDirty(wi);
            }

            var useBtn = FindChild(wepMenu.transform, "use button");
            if (useBtn != null)
            {
                SetCenterRect(useBtn, 135f, -168f, 150f, 38f);
                StyleMatteActionButton(useBtn, "EQUIP", assets, 13.5f);
            }
            var combBtn = FindChild(wepMenu.transform, "Combine Button");
            if (combBtn != null)
            {
                SetCenterRect(combBtn, 305f, -168f, 150f, 38f);
                StyleMatteActionButton(combBtn, "COMBINE", assets, 13.5f);
            }
        }

        // ItemMenu
        var itemMenu = FindChild(invGo.transform, "ItemMenu");
        if (itemMenu != null)
        {
            itemMenu.SetActive(false);
            SetCenterRect(itemMenu, 0f, 0f, 1180f, 640f);

            string[] itemNames =
            {
                "FlashLight(Button)", "NightVision(button)", "lighter(Button)",
                "ragButton", "HealthPackButton", "pillsButton",
                "Apple(Button)", "Water(Button)", "FlBattery(Button)",
                "NVBatteryButton", "HouseKeyButton", "CabinkeyButton"
            };
            Sprite[] itemSprites =
            {
                LoadBigIcon("FlashlightB.png"),
                LoadBigIcon("NightVisionB.png"),
                LoadBigIcon("LighterB.png"),
                LoadBigIcon("RagsB.png"),
                LoadBigIcon("HealthPackB.png"),
                LoadBigIcon("PillsB.png"),
                LoadBigIcon("AppleB.png"),
                LoadBigIcon("WaterB.png"),
                LoadBigIcon("FlashLightBatteryB.png"),
                LoadBigIcon("NightVisionBatteryB.png"),
                LoadBigIcon("HouseKeyB.png"),
                LoadBigIcon("CabinKeyB.png")
            };
            Vector2[] itemPos =
            {
                new Vector2(-465f, 175f), new Vector2(-335f, 175f), new Vector2(-205f, 175f),
                new Vector2(-465f, 45f),  new Vector2(-335f, 45f),  new Vector2(-205f, 45f),
                new Vector2(-465f, -85f), new Vector2(-335f, -85f), new Vector2(-205f, -85f),
                new Vector2(-465f, -215f),new Vector2(-335f, -215f),new Vector2(-205f, -215f)
            };

            for (int i = 0; i < itemNames.Length; i++)
            {
                var bgSlot = EnsureChildUI(itemMenu.transform, "ItemSlotBG_" + i);
                bgSlot.transform.SetAsFirstSibling();
                SetCenterRect(bgSlot, itemPos[i].x, itemPos[i].y, 112f, 112f);
                var bgImg = EnsureComponent<Image>(bgSlot);
                bgImg.sprite = assets.frameDossier1px;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
                bgImg.raycastTarget = false;

                var bGo = FindChild(itemMenu.transform, itemNames[i]);
                if (bGo != null)
                {
                    SetCenterRect(bGo, itemPos[i].x, itemPos[i].y, 92f, 92f);
                    StyleInventorySlotButton(bGo, itemSprites[i]);
                }
            }

            var itemSelGo = EnsureChildUI(itemMenu.transform, "ItemSelectionFrame");
            SetCenterRect(itemSelGo, itemPos[0].x, itemPos[0].y, 112f, 112f);
            var isImg = EnsureComponent<Image>(itemSelGo);
            isImg.sprite = assets.frameBracketSelected;
            isImg.type = Image.Type.Sliced;
            isImg.color = ColBone;
            isImg.raycastTarget = false;

            TextMeshProUGUI itemTitleTmp, itemDescTmp, itemAmtTmp, itemEqTmp;
            StyleInventoryDetailPane(
                itemMenu.transform,
                "KnifeOverveiwBigIcon", "BArr", "Title", "Discription", "amount text",
                assets, "Flashlight", "High-lumen tactical flashlight.", "QTY: 1", "EQUIPPED",
                out itemTitleTmp, out itemDescTmp, out itemAmtTmp, out itemEqTmp
            );

            var ii = itemMenu.GetComponent<ItemsInventory>();
            if (ii != null)
            {
                if (ii.titles != null && ii.titles.Length > 0 && ii.titles[0] != null && ii.titles[0].Trim().Equals("Flight", StringComparison.OrdinalIgnoreCase))
                {
                    ii.titles[0] = "Flashlight";
                }
                ii.titleTmp = itemTitleTmp;
                ii.discriptionTmp = itemDescTmp;
                ii.amtTmp = itemAmtTmp;
                ii.selectionFrame = itemSelGo.GetComponent<RectTransform>();
                ii.equippedBadgeTmp = itemEqTmp;
                if (ii.bigIcon != null) ii.bigIcon.sprite = itemSprites[0];
                EditorUtility.SetDirty(ii);
            }

            var useBtn = FindChild(itemMenu.transform, "use button");
            if (useBtn != null)
            {
                SetCenterRect(useBtn, 135f, -168f, 150f, 38f);
                StyleMatteActionButton(useBtn, "USE", assets, 13.5f);
            }
        }

        // Combine Pannel
        var combPanel = FindChild(invGo.transform, "Combine Pannel");
        if (combPanel != null)
        {
            combPanel.SetActive(false);
            SetCenterRect(combPanel, 280f, -240f, 440f, 82f);
            var cpImg = combPanel.GetComponent<Image>();
            if (cpImg != null)
            {
                cpImg.sprite = assets.frameDossier1px;
                cpImg.type = Image.Type.Sliced;
                cpImg.color = Color.white;
            }

            var lc = FindChild(combPanel.transform, "LighterCombine");
            if (lc != null)
            {
                SetCenterRect(lc, -150f, 0f, 58f, 58f);
                var lcImg = lc.GetComponent<Image>();
                if (lcImg != null) { lcImg.sprite = LoadBigIcon("LighterB.png"); lcImg.color = Color.white; lcImg.preserveAspect = true; }
            }
            var rc = FindChild(combPanel.transform, "RagsCombine");
            if (rc != null)
            {
                SetCenterRect(rc, -60f, 0f, 58f, 58f);
                var rcImg = rc.GetComponent<Image>();
                if (rcImg != null) { rcImg.sprite = LoadBigIcon("RagsB.png"); rcImg.color = Color.white; rcImg.preserveAspect = true; }
            }
            var cub = FindChild(combPanel.transform, "Combine Use button");
            if (cub != null)
            {
                SetCenterRect(cub, 115f, 0f, 150f, 38f);
                StyleMatteActionButton(cub, "CRAFT & EQUIP", assets, 13f);
            }
        }
    }

    private static void StyleInventoryDetailPane(
        Transform root,
        string iconName, string barName, string titleName, string descName, string amtName,
        AssetBundle assets, string defaultTitle, string defaultDesc, string defaultAmt, string defaultEquipped,
        out TextMeshProUGUI titleTmp, out TextMeshProUGUI descTmp, out TextMeshProUGUI amtTmp, out TextMeshProUGUI eqTmp)
    {
        var iconGo = FindChild(root, iconName);
        if (iconGo != null)
        {
            SetCenterRect(iconGo, 280f, 125f, 320f, 220f);
            var img = iconGo.GetComponent<Image>();
            if (img != null) img.preserveAspect = true;
        }

        var barGo = FindChild(root, barName);
        if (barGo != null)
        {
            SetCenterRect(barGo, 280f, -8f, 440f, 1f);
            var img = barGo.GetComponent<Image>();
            if (img != null) { img.sprite = null; img.color = ColHairline; }
        }

        var titleGo = FindChild(root, titleName);
        if (titleGo != null)
        {
            var txt = titleGo.GetComponent<Text>();
            if (txt != null) { txt.enabled = false; txt.color = Color.clear; }
        }
        var titleTmpGo = EnsureChildUI(root, "TitleTMP");
        SetCenterRect(titleTmpGo, 200f, -34f, 280f, 34f);
        titleTmp = EnsureComponent<TextMeshProUGUI>(titleTmpGo);
        StyleTMP(titleTmp, assets.semiboldFont, assets.semiboldMat, defaultTitle, 22f, ColBone, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, 0f);

        var eqTmpGo = EnsureChildUI(root, "EquippedBadgeTMP");
        SetCenterRect(eqTmpGo, 280f, 204f, 440f, 22f);
        eqTmp = EnsureComponent<TextMeshProUGUI>(eqTmpGo);
        StyleTMP(eqTmp, assets.semiboldFont, assets.semiboldMat, defaultEquipped, 12f, HorrorUITheme.StaminaReady, TextAlignmentOptions.Right, FontStyles.Normal, 2f);

        var amtGo = FindChild(root, amtName);
        if (amtGo != null)
        {
            var txt = amtGo.GetComponent<Text>();
            if (txt != null) { txt.enabled = false; txt.color = Color.clear; }
        }
        var amtTmpGo = EnsureChildUI(root, "AmountTMP");
        SetCenterRect(amtTmpGo, 430f, -34f, 140f, 34f);
        amtTmp = EnsureComponent<TextMeshProUGUI>(amtTmpGo);
        StyleTMP(amtTmp, assets.regularFont, assets.bodyMat, defaultAmt, 14f, ColAsh, TextAlignmentOptions.MidlineRight, FontStyles.Normal, 0f);

        var descGo = FindChild(root, descName);
        if (descGo != null)
        {
            var txt = descGo.GetComponent<Text>();
            if (txt != null) { txt.enabled = false; txt.color = Color.clear; }
        }
        var descTmpGo = EnsureChildUI(root, "DescriptionTMP");
        SetCenterRect(descTmpGo, 280f, -96f, 440f, 74f);
        descTmp = EnsureComponent<TextMeshProUGUI>(descTmpGo);
        StyleTMP(descTmp, assets.regularFont, assets.bodyMat, defaultDesc, 15f, ColAsh, TextAlignmentOptions.TopLeft, FontStyles.Normal, 0f);
    }

    private static void StyleInventorySlotButton(GameObject btnGo, Sprite cleanBigSprite)
    {
        var btn = btnGo.GetComponent<Button>();
        if (btn != null)
        {
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = ColBone;
            cb.pressedColor = ColAsh;
            cb.selectedColor = ColBone;
            btn.colors = cb;
        }
        var img = btnGo.GetComponent<Image>();
        if (img != null)
        {
            if (cleanBigSprite != null) img.sprite = cleanBigSprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
        }
    }

    private static void StyleMatteActionButton(GameObject btnGo, string label, AssetBundle assets, float fontSize)
    {
        StripDecorators(btnGo);
        var img = btnGo.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = assets.frameDossier1px;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;
        }
        var btn = btnGo.GetComponent<Button>();
        if (btn != null)
        {
            var cb = btn.colors;
            cb.normalColor = ColBtnNormal;
            cb.highlightedColor = ColBtnHover;
            cb.pressedColor = ColBtnPress;
            cb.selectedColor = ColBtnHover;
            btn.colors = cb;
        }

        var legacyTxt = btnGo.GetComponentInChildren<Text>(true);
        TextMeshProUGUI tmp;
        if (legacyTxt != null)
        {
            var lblGo = legacyTxt.gameObject;
            StripDecorators(lblGo);
            UnityEngine.Object.DestroyImmediate(legacyTxt);
            tmp = lblGo.AddComponent<TextMeshProUGUI>();
        }
        else
        {
            tmp = btnGo.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp == null)
            {
                var lblGo = EnsureChildUI(btnGo.transform, "Text (TMP)");
                StretchFull(lblGo);
                tmp = EnsureComponent<TextMeshProUGUI>(lblGo);
            }
        }
        StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, label, fontSize, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 2f);

        var fb = EnsureComponent<UIButtonFeedback>(btnGo);
        fb.targetText = tmp;
        fb.slideTarget = null;
        fb.accentBar = null;
        fb.normalColor = ColAsh;
        fb.hoverColor = ColBone;
        fb.pressedColor = HorrorUITheme.HealthFine;
        fb.slideAmount = 0f;
    }

    private static void OverhaulFieldLog(GameObject canvasGo, AssetBundle assets)
    {
        var missionOverlay = FindChild(canvasGo.transform, "MissionOverlayPanel");
        if (missionOverlay == null) return;

        missionOverlay.SetActive(false);
        SetCenterRect(missionOverlay, 0f, 0f, 880f, 540f);
        StripDecorators(missionOverlay);
        var mImg = missionOverlay.GetComponent<Image>();
        if (mImg != null)
        {
            mImg.sprite = assets.frameDossier1px;
            mImg.type = Image.Type.Sliced;
            mImg.color = Color.white;
        }

        var hdr = FindChild(missionOverlay.transform, "Header");
        if (hdr != null)
        {
            SetTopStretchRect(hdr, 0f, -20f, -56f, 30f);
            var tmp = hdr.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, "FIELD LOG  \u00b7  OBJECTIVES", 20f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 5f);
        }
        var div = FindChild(missionOverlay.transform, "Divider");
        if (div != null)
        {
            SetTopStretchRect(div, 0f, -58f, -56f, 1f);
            var dImg = div.GetComponent<Image>();
            if (dImg != null) { dImg.sprite = null; dImg.color = ColHairline; }
        }
        var mBody = FindChild(missionOverlay.transform, "MissionBody");
        if (mBody != null)
        {
            var rt = mBody.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -16f);
            rt.sizeDelta = new Vector2(-72f, -120f);
            var tmp = mBody.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                StyleTMP(tmp, assets.regularFont, assets.bodyMat, "", 16f, ColBone, TextAlignmentOptions.TopLeft, FontStyles.Normal, 0f);
                tmp.lineSpacing = 4f;
            }
        }
        var foot = FindChild(missionOverlay.transform, "FooterPrompt");
        if (foot != null)
        {
            var rt = foot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 16f);
            rt.sizeDelta = new Vector2(-56f, 22f);
            var tmp = foot.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.regularFont, assets.bodyMat, "[TAB / ESC] CLOSE", 12.5f, ColMuted, TextAlignmentOptions.Center, FontStyles.Normal, 2f);
        }
    }

    private static void OverhaulPauseMenu(GameObject resumeGo, AssetBundle assets)
    {
        if (resumeGo == null) return;

        resumeGo.SetActive(false);
        var bg = FindChild(resumeGo.transform, "Background");
        if (bg != null)
        {
            var bImg = bg.GetComponent<Image>();
            if (bImg != null) { bImg.sprite = null; bImg.color = Hex(0x05, 0x06, 0x09, 0.949f); } // #050609F2
        }

        // Container hidden while PauseSettingsModalPanel is open so PAUSED/buttons never ghost behind Settings
        var pauseGroup = EnsureChildUI(resumeGo.transform, "PauseButtonsGroup");
        StretchFull(pauseGroup);
        pauseGroup.SetActive(true);

        var pTitle = FindChild(pauseGroup.transform, "PauseTitle") ?? FindChild(resumeGo.transform, "PauseTitle") ?? EnsureChildUI(pauseGroup.transform, "PauseTitle");
        if (pTitle.transform.parent != pauseGroup.transform) pTitle.transform.SetParent(pauseGroup.transform, false);
        SetCenterRect(pTitle, 0f, 185f, 440f, 60f);
        var ptTmp = EnsureComponent<TextMeshProUGUI>(pTitle);
        StyleTMP(ptTmp, assets.requiemFont, assets.requiemMat, "PAUSED", 48f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 10f);

        var pHair = FindChild(pauseGroup.transform, "PauseHairline") ?? FindChild(resumeGo.transform, "PauseHairline") ?? EnsureChildUI(pauseGroup.transform, "PauseHairline");
        if (pHair.transform.parent != pauseGroup.transform) pHair.transform.SetParent(pauseGroup.transform, false);
        SetCenterRect(pHair, 0f, 142f, 320f, 1f);
        var phImg = EnsureComponent<Image>(pHair);
        phImg.sprite = null;
        phImg.color = ColHairline;
        phImg.raycastTarget = false;

        ResumeMenu resumeComp = UnityEngine.Object.FindAnyObjectByType<ResumeMenu>(FindObjectsInactive.Include);

        var resBtn = FindChild(pauseGroup.transform, "resume") ?? FindChild(resumeGo.transform, "resume");
        if (resBtn != null)
        {
            if (resBtn.transform.parent != pauseGroup.transform) resBtn.transform.SetParent(pauseGroup.transform, false);
            resBtn.SetActive(true);
            SetCenterRect(resBtn, 0f, 80f, 320f, 44f);
            StyleFramelessMenuButton(resBtn, "RESUME", assets.semiboldFont, assets.semiboldMat, 22f, 3f, TextAlignmentOptions.Center, true);
            if (resumeComp != null) BindPersistentAction(resBtn.GetComponent<Button>(), resumeComp.resumeByButton);
        }
        var playBtn = FindChild(pauseGroup.transform, "Play") ?? FindChild(resumeGo.transform, "Play");
        if (playBtn != null)
        {
            if (playBtn.transform.parent != pauseGroup.transform) playBtn.transform.SetParent(pauseGroup.transform, false);
            playBtn.SetActive(true);
            SetCenterRect(playBtn, 0f, 22f, 320f, 44f);
            StyleFramelessMenuButton(playBtn, "RESTART", assets.semiboldFont, assets.semiboldMat, 22f, 3f, TextAlignmentOptions.Center, true);
            if (resumeComp != null) BindPersistentAction(playBtn.GetComponent<Button>(), resumeComp.playNew);
        }
        var setBtn = FindChild(pauseGroup.transform, "Settings") ?? FindChild(resumeGo.transform, "Settings");
        if (setBtn != null)
        {
            if (setBtn.transform.parent != pauseGroup.transform) setBtn.transform.SetParent(pauseGroup.transform, false);
            setBtn.SetActive(true);
            SetCenterRect(setBtn, 0f, -36f, 320f, 44f);
            StyleFramelessMenuButton(setBtn, "SETTINGS", assets.semiboldFont, assets.semiboldMat, 22f, 3f, TextAlignmentOptions.Center, true);
            if (resumeComp != null) BindPersistentAction(setBtn.GetComponent<Button>(), resumeComp.OpenSettings);
        }
        var exitBtn = FindChild(pauseGroup.transform, "Exit") ?? FindChild(resumeGo.transform, "Exit");
        if (exitBtn != null)
        {
            if (exitBtn.transform.parent != pauseGroup.transform) exitBtn.transform.SetParent(pauseGroup.transform, false);
            exitBtn.SetActive(true);
            SetCenterRect(exitBtn, 0f, -94f, 320f, 44f);
            StyleFramelessMenuButton(exitBtn, "QUIT TO MENU", assets.semiboldFont, assets.semiboldMat, 22f, 3f, TextAlignmentOptions.Center, true);
            if (resumeComp != null) BindPersistentAction(exitBtn.GetComponent<Button>(), resumeComp.ReturnToMainMenu);
        }

        GameSettingsPanel pauseSettings = BuildSettingsModal(resumeGo.transform, "PauseSettingsModalPanel", assets, pauseGroup);
        if (resumeComp != null)
        {
            resumeComp.settingsPanel = pauseSettings;
            EditorUtility.SetDirty(resumeComp);
        }
    }

    private static void OverhaulYouWon(GameObject canvasGo, AssetBundle assets)
    {
        var youWonGo = FindChild(canvasGo.transform, "YouWon");
        if (youWonGo == null) return;

        youWonGo.SetActive(false);
        var yImg = youWonGo.GetComponent<Image>();
        if (yImg != null) { yImg.sprite = null; yImg.color = new Color(ColVoid.r, ColVoid.g, ColVoid.b, 0.95f); }

        var yTitle = FindChild(youWonGo.transform, "Text (TMP)");
        if (yTitle != null)
        {
            SetCenterRect(yTitle, 0f, 200f, 920f, 64f);
            var tmp = yTitle.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, assets.requiemFont, assets.requiemMat, "EXTRACTION COMPLETE", 46f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 6f);
        }

        var yHair = EnsureChildUI(youWonGo.transform, "YouWonHairline");
        SetCenterRect(yHair, 0f, 152f, 440f, 1f);
        var yhImg = EnsureComponent<Image>(yHair);
        yhImg.sprite = null;
        yhImg.color = ColHairline;
        yhImg.raycastTarget = false;

        var sumGo = FindChild(youWonGo.transform, "SummaryStatsText");
        if (sumGo != null)
        {
            SetCenterRect(sumGo, 0f, -20f, 560f, 300f);
            var tmp = sumGo.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                StyleTMP(tmp, assets.regularFont, assets.bodyMat, ScoreManager.BuildSummaryText(true), 19f, ColBone, TextAlignmentOptions.Top, FontStyles.Normal, 0f);
                tmp.lineSpacing = 12f;
            }
        }

        var hintGo = EnsureChildUI(youWonGo.transform, "YouWonHint");
        SetCenterRect(hintGo, 0f, -225f, 520f, 26f);
        var hintTmp = EnsureComponent<TextMeshProUGUI>(hintGo);
        StyleTMP(hintTmp, assets.regularFont, assets.bodyMat, "[PRESS ANY KEY]", 13f, ColAsh, TextAlignmentOptions.Center, FontStyles.Normal, 3f);
        hintTmp.raycastTarget = false;
    }

    // -------------------------------------------------------------------------
    // SHARED MODAL & BUTTON BUILDERS
    // -------------------------------------------------------------------------
    private static GameSettingsPanel BuildSettingsModal(Transform canvasTransform, string modalName, AssetBundle assets, GameObject hideWhileOpen = null)
    {
        GameObject root = EnsureChildUI(canvasTransform, modalName);
        StretchFull(root);
        root.SetActive(false);

        Image dimmer = EnsureComponent<Image>(root);
        dimmer.sprite = null;
        dimmer.color = Hex(0x06, 0x07, 0x0A, 0.941f); // #06070AF0
        dimmer.raycastTarget = true;

        GameObject box = EnsureChildUI(root.transform, "SettingsDossierBox");
        SetCenterRect(box, 0f, 0f, 540f, 420f);
        Image boxImg = EnsureComponent<Image>(box);
        boxImg.sprite = null;
        boxImg.type = Image.Type.Simple;
        boxImg.color = Hex(0x0B, 0x0D, 0x11, 0.988f); // #0B0D11FC opaque card
        boxImg.raycastTarget = true;

        GameObject boxBorder = EnsureChildUI(box.transform, "SettingsBoxBorder");
        boxBorder.transform.SetAsFirstSibling();
        StretchFull(boxBorder);
        Image borderImg = EnsureComponent<Image>(boxBorder);
        borderImg.sprite = assets.frameDossier1px;
        borderImg.type = Image.Type.Sliced;
        borderImg.fillCenter = false;
        borderImg.color = Color.white;
        borderImg.raycastTarget = false;

        GameObject hdrGo = EnsureChildUI(box.transform, "SettingsHeader");
        SetTopStretchRect(hdrGo, 0f, -24f, -64f, 32f);
        var hdrTmp = EnsureComponent<TextMeshProUGUI>(hdrGo);
        StyleTMP(hdrTmp, assets.semiboldFont, assets.semiboldMat, "SETTINGS", 21f, ColBone, TextAlignmentOptions.Left, FontStyles.Normal, 4f);

        GameObject lineGo = EnsureChildUI(box.transform, "SettingsHairline");
        SetTopStretchRect(lineGo, 0f, -64f, -64f, 1f);
        var lineImg = EnsureComponent<Image>(lineGo);
        lineImg.sprite = null;
        lineImg.color = ColHairline;
        lineImg.raycastTarget = false;

        // Row 1: MASTER VOLUME
        TextMeshProUGUI volValTmp;
        Slider volSlider = BuildSettingsSliderRow(box.transform, "VolumeRow", -98f, "MASTER VOLUME", "85%", 0f, 1f, 0.85f, assets, out volValTmp);

        // Row 2: MOUSE SENSITIVITY
        TextMeshProUGUI sensValTmp;
        Slider sensSlider = BuildSettingsSliderRow(box.transform, "SensitivityRow", -174f, "MOUSE SENSITIVITY", "1.00x", 0.2f, 3.0f, 1.0f, assets, out sensValTmp);

        // Row 3: CAPTIONS TOGGLE
        GameObject capRow = EnsureChildUI(box.transform, "CaptionsRow");
        SetTopStretchRect(capRow, 0f, -252f, -64f, 44f);
        GameObject capLblGo = EnsureChildUI(capRow.transform, "Label");
        SetTopLeftRect(capLblGo, 0f, -10f, 240f, 24f);
        var capLblTmp = EnsureComponent<TextMeshProUGUI>(capLblGo);
        StyleTMP(capLblTmp, assets.semiboldFont, assets.semiboldMat, "CAPTIONS", 13.5f, ColAsh, TextAlignmentOptions.Left, FontStyles.Normal, 2f);

        GameObject capBtnGo = EnsureChildUI(capRow.transform, "CaptionsToggleButton");
        var cbrt = capBtnGo.GetComponent<RectTransform>();
        cbrt.anchorMin = new Vector2(1f, 0.5f);
        cbrt.anchorMax = new Vector2(1f, 0.5f);
        cbrt.pivot = new Vector2(1f, 0.5f);
        cbrt.anchoredPosition = new Vector2(0f, 0f);
        cbrt.sizeDelta = new Vector2(120f, 34f);
        Image cbImg = EnsureComponent<Image>(capBtnGo);
        cbImg.sprite = assets.frameDossier1px;
        cbImg.type = Image.Type.Sliced;
        cbImg.color = Color.white;
        Button capBtn = EnsureComponent<Button>(capBtnGo);
        var cbColors = capBtn.colors;
        cbColors.normalColor = ColBtnNormal;
        cbColors.highlightedColor = ColBtnHover;
        cbColors.pressedColor = ColBtnPress;
        capBtn.colors = cbColors;

        GameObject capValGo = EnsureChildUI(capBtnGo.transform, "ValueText");
        StretchFull(capValGo);
        var capValTmp = EnsureComponent<TextMeshProUGUI>(capValGo);
        StyleTMP(capValTmp, assets.regularFont, assets.bodyMat, "ON", 13.5f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 2f);

        var capFb = EnsureComponent<UIButtonFeedback>(capBtnGo);
        capFb.targetText = capValTmp;
        capFb.normalColor = ColAsh;
        capFb.hoverColor = ColBone;
        capFb.pressedColor = HorrorUITheme.HealthFine;
        capFb.slideAmount = 0f;

        // Back Button
        GameObject backBtnGo = CreateDossierButton(box.transform, "BackButton", new Vector2(0f, -156f), new Vector2(160f, 40f), "BACK", assets);
        Button backBtn = backBtnGo.GetComponent<Button>();

        GameSettingsPanel panel = EnsureComponent<GameSettingsPanel>(root);
        panel.panelRoot = root;
        panel.hideWhileOpen = hideWhileOpen;
        panel.volumeSlider = volSlider;
        panel.volumeValueText = volValTmp;
        panel.sensitivitySlider = sensSlider;
        panel.sensitivityValueText = sensValTmp;
        panel.captionsToggleButton = capBtn;
        panel.captionsValueText = capValTmp;
        panel.backButton = backBtn;
        EditorUtility.SetDirty(panel);

        root.transform.SetAsLastSibling();
        return panel;
    }

    private static Slider BuildSettingsSliderRow(
        Transform parent, string rowName, float yOffset, string labelText, string defaultVal,
        float minVal, float maxVal, float val, AssetBundle assets, out TextMeshProUGUI valTmp)
    {
        GameObject row = EnsureChildUI(parent, rowName);
        SetTopStretchRect(row, 0f, yOffset, -64f, 58f);

        GameObject lblGo = EnsureChildUI(row.transform, "Label");
        SetTopLeftRect(lblGo, 0f, 0f, 260f, 22f);
        var lblTmp = EnsureComponent<TextMeshProUGUI>(lblGo);
        StyleTMP(lblTmp, assets.semiboldFont, assets.semiboldMat, labelText, 13.5f, ColAsh, TextAlignmentOptions.Left, FontStyles.Normal, 2f);

        GameObject valGo = EnsureChildUI(row.transform, "Value");
        var vrt = valGo.GetComponent<RectTransform>();
        vrt.anchorMin = new Vector2(1f, 1f);
        vrt.anchorMax = new Vector2(1f, 1f);
        vrt.pivot = new Vector2(1f, 1f);
        vrt.anchoredPosition = Vector2.zero;
        vrt.sizeDelta = new Vector2(100f, 22f);
        valTmp = EnsureComponent<TextMeshProUGUI>(valGo);
        StyleTMP(valTmp, assets.regularFont, assets.bodyMat, defaultVal, 14f, ColBone, TextAlignmentOptions.Right, FontStyles.Normal, 0.5f);

        GameObject sliderGo = EnsureChildUI(row.transform, "Slider");
        SetTopStretchRect(sliderGo, 0f, -30f, 0f, 20f);
        Slider slider = EnsureComponent<Slider>(sliderGo);
        slider.minValue = minVal;
        slider.maxValue = maxVal;
        slider.value = val;
        slider.direction = Slider.Direction.LeftToRight;

        GameObject bgGo = EnsureChildUI(sliderGo.transform, "Background");
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.5f);
        bgRt.anchorMax = new Vector2(1f, 0.5f);
        bgRt.pivot = new Vector2(0.5f, 0.5f);
        bgRt.anchoredPosition = Vector2.zero;
        bgRt.sizeDelta = new Vector2(0f, 4f);
        var bgImg = EnsureComponent<Image>(bgGo);
        bgImg.sprite = null;
        bgImg.color = Hex(0xE6, 0xE1, 0xD6, 0.14f);

        GameObject fillArea = EnsureChildUI(sliderGo.transform, "Fill Area");
        var faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.5f);
        faRt.anchorMax = new Vector2(1f, 0.5f);
        faRt.pivot = new Vector2(0.5f, 0.5f);
        faRt.anchoredPosition = Vector2.zero;
        faRt.sizeDelta = new Vector2(0f, 4f);

        GameObject fillGo = EnsureChildUI(fillArea.transform, "Fill");
        StretchFull(fillGo);
        var fillImg = EnsureComponent<Image>(fillGo);
        fillImg.sprite = null;
        fillImg.color = ColBone;

        GameObject handleArea = EnsureChildUI(sliderGo.transform, "Handle Slide Area");
        StretchFull(handleArea);
        GameObject handleGo = EnsureChildUI(handleArea.transform, "Handle");
        var hRt = handleGo.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(12f, 16f);
        var hImg = EnsureComponent<Image>(handleGo);
        hImg.sprite = null;
        hImg.color = ColBone;

        slider.fillRect = fillGo.GetComponent<RectTransform>();
        slider.handleRect = hRt;
        slider.targetGraphic = hImg;

        return slider;
    }

    private static GameObject CreateDossierButton(Transform parent, string name, Vector2 anchoredPos, Vector2 size, string label, AssetBundle assets)
    {
        GameObject go = EnsureChildUI(parent, name);
        SetCenterRect(go, anchoredPos.x, anchoredPos.y, size.x, size.y);

        Image img = EnsureComponent<Image>(go);
        img.sprite = assets.frameDossier1px;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        img.raycastTarget = true;

        Button btn = EnsureComponent<Button>(go);
        var cb = btn.colors;
        cb.normalColor = ColBtnNormal;
        cb.highlightedColor = ColBtnHover;
        cb.pressedColor = ColBtnPress;
        cb.selectedColor = ColBtnHover;
        btn.colors = cb;

        GameObject txtGo = EnsureChildUI(go.transform, "Text (TMP)");
        StretchFull(txtGo);
        var tmp = EnsureComponent<TextMeshProUGUI>(txtGo);
        StyleTMP(tmp, assets.semiboldFont, assets.semiboldMat, label, 14.5f, ColBone, TextAlignmentOptions.Center, FontStyles.Normal, 2.5f);

        var fb = EnsureComponent<UIButtonFeedback>(go);
        fb.targetText = tmp;
        fb.slideTarget = null;
        fb.accentBar = null;
        fb.normalColor = ColAsh;
        fb.hoverColor = ColBone;
        fb.pressedColor = HorrorUITheme.HealthFine;
        fb.slideAmount = 0f;

        return go;
    }

    private static void StyleFramelessMenuButton(
        GameObject btnGo, string text, TMP_FontAsset tmpFont, Material mat,
        float fontSize, float charSpacing, TextAlignmentOptions align, bool useAccentBar)
    {
        StripDecorators(btnGo);
        var img = btnGo.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = null;
            img.color = new Color(1f, 1f, 1f, 0.004f);
            img.raycastTarget = true;
        }

        var childTmp = btnGo.GetComponentInChildren<TextMeshProUGUI>(true);
        if (childTmp == null)
        {
            var txtGo = EnsureChildUI(btnGo.transform, "Text (TMP)");
            childTmp = EnsureComponent<TextMeshProUGUI>(txtGo);
        }
        StripDecorators(childTmp.gameObject);
        StretchFull(childTmp.gameObject);
        StyleTMP(childTmp, tmpFont, mat, text, fontSize, ColAsh, align, FontStyles.Normal, charSpacing);

        Image accentImg = null;
        if (useAccentBar)
        {
            var barGo = EnsureChildUI(btnGo.transform, "AccentBar");
            var brt = barGo.GetComponent<RectTransform>();
            if (align == TextAlignmentOptions.Center)
            {
                brt.anchorMin = new Vector2(0f, 0.5f);
                brt.anchorMax = new Vector2(0f, 0.5f);
                brt.pivot = new Vector2(0f, 0.5f);
                brt.anchoredPosition = new Vector2(18f, 0f);
            }
            else
            {
                brt.anchorMin = new Vector2(0f, 0.5f);
                brt.anchorMax = new Vector2(0f, 0.5f);
                brt.pivot = new Vector2(0f, 0.5f);
                brt.anchoredPosition = new Vector2(-12f, 0f);
            }
            brt.sizeDelta = new Vector2(2f, 24f);
            accentImg = EnsureComponent<Image>(barGo);
            accentImg.sprite = null;
            accentImg.color = new Color(ColBone.r, ColBone.g, ColBone.b, 0f);
            accentImg.raycastTarget = false;
        }

        var btn = btnGo.GetComponent<Button>();
        if (btn != null)
        {
            btn.targetGraphic = childTmp;
            // Let UIButtonFeedback own text color transitions without Selectable double-multiplying normalColor
            btn.transition = Selectable.Transition.None;
        }

        var fb = EnsureComponent<UIButtonFeedback>(btnGo);
        fb.targetText = childTmp;
        fb.slideTarget = childTmp.GetComponent<RectTransform>();
        fb.accentBar = accentImg;
        fb.normalColor = ColAsh;
        fb.hoverColor = ColBone;
        fb.pressedColor = HorrorUITheme.HealthFine;
        fb.slideAmount = 8f;
    }

    private static void BindPersistentAction(Button btn, UnityAction action)
    {
        if (btn == null || action == null) return;
        while (btn.onClick.GetPersistentEventCount() > 0)
        {
            UnityEventTools.RemovePersistentListener(btn.onClick, 0);
        }
        UnityEventTools.AddPersistentListener(btn.onClick, action);
        EditorUtility.SetDirty(btn);
    }

    // -------------------------------------------------------------------------
    // HELPERS
    // -------------------------------------------------------------------------
    private static Sprite LoadBigIcon(string fileName)
    {
        string p = BigIconsRoot + "/" + fileName;
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
        if (s == null) Debug.LogWarning("[HorrorUIOverhaulV2] Missing BigIcon: " + p);
        return s;
    }

    private static Sprite LoadAmmoIcon(string fileName)
    {
        string p = AmmoIconsRoot + "/" + fileName;
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
        if (s == null) Debug.LogWarning("[HorrorUIOverhaulV2] Missing AmmoIcon: " + p);
        return s;
    }

    private static Color Hex(byte r, byte g, byte b, float a)
    {
        return new Color(r / 255f, g / 255f, b / 255f, a);
    }

    private static void StyleTMP(TextMeshProUGUI tmp, TMP_FontAsset font, Material mat, string text, float fontSize, Color color, TextAlignmentOptions align, FontStyles style, float charSpacing)
    {
        tmp.font = font;
        if (mat != null) tmp.fontSharedMaterial = mat;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.enableAutoSizing = false;
        tmp.color = color;
        tmp.alignment = align;
        tmp.fontStyle = style;
        tmp.characterSpacing = charSpacing;
    }

    private static void ConfigureCanvasScaler(GameObject canvasGo, float w, float h, float match)
    {
        if (canvasGo == null) return;
        var cs = canvasGo.GetComponent<CanvasScaler>();
        if (cs != null)
        {
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(w, h);
            cs.matchWidthOrHeight = match;
            EditorUtility.SetDirty(cs);
        }
    }

    private static void DisableBackgroundAndDecorators(GameObject go)
    {
        var img = go.GetComponent<Image>();
        if (img != null) img.enabled = false;
        StripDecorators(go);
    }

    private static void StripDecorators(GameObject go)
    {
        var shadows = go.GetComponents<Shadow>();
        for (int i = 0; i < shadows.Length; i++) UnityEngine.Object.DestroyImmediate(shadows[i]);
        var outlines = go.GetComponents<Outline>();
        for (int i = 0; i < outlines.Length; i++) UnityEngine.Object.DestroyImmediate(outlines[i]);
    }

    private static GameObject EnsureChildUI(Transform parent, string name)
    {
        var existing = FindChild(parent, name);
        if (existing != null) return existing;
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go;
    }

    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        if (c == null) c = go.AddComponent<T>();
        return c;
    }

    private static void StretchFull(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
    }

    private static void SetTopLeftRect(GameObject go, float x, float y, float w, float h)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void SetTopCenterRect(GameObject go, float x, float y, float w, float h)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void SetCenterRect(GameObject go, float x, float y, float w, float h)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void SetTopStretchRect(GameObject go, float x, float y, float widthDelta, float height)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(widthDelta, height);
    }

    private static void SetTopLeftStretchRect(GameObject go, float x, float y, float widthDelta, float height)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(widthDelta, height);
    }

    private static void ResetScalesRecursive(Transform root)
    {
        if (root == null) return;
        root.localScale = Vector3.one;
        for (int i = 0; i < root.childCount; i++)
        {
            ResetScalesRecursive(root.GetChild(i));
        }
    }

    private static GameObject FindInScene(string name)
    {
        var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == name) return all[i].gameObject;
        }
        return null;
    }

    private static GameObject FindChild(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            var c = parent.GetChild(i);
            if (c.name == name) return c.gameObject;
        }
        return null;
    }
}
