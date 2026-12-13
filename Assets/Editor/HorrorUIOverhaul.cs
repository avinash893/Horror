using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class HorrorUIOverhaul
{
    private static readonly Color BoneWhite = new Color(0.925f, 0.918f, 0.894f, 1f);       // #ECEAE4
    private static readonly Color SoftBone = new Color(0.831f, 0.820f, 0.784f, 1f);        // #D4D1C8
    private static readonly Color BodyBone = new Color(0.949f, 0.941f, 0.922f, 1f);        // #F2F0EB
    private static readonly Color Ash = new Color(0.612f, 0.604f, 0.580f, 1f);             // #9C9A94
    private static readonly Color SubAsh = new Color(0.769f, 0.757f, 0.725f, 1f);          // #C4C1B9
    private static readonly Color MutedHint = new Color(0.471f, 0.463f, 0.439f, 1f);       // #787670
    private static readonly Color DimLabel = new Color(0.561f, 0.553f, 0.529f, 1f);        // #8F8D87
    private static readonly Color HairlineCol = new Color(0.925f, 0.918f, 0.894f, 0.16f);  // #ECEAE428
    private static readonly Color MatteModal = new Color(0.039f, 0.043f, 0.051f, 0.90f);   // #0A0B0DE6
    private static readonly Color BtnMatte = new Color(0.102f, 0.114f, 0.133f, 0.96f);     // #1A1D22
    private static readonly Color BtnHover = new Color(0.180f, 0.196f, 0.227f, 1f);        // #2E323A
    private static readonly Color BtnPress = new Color(0.067f, 0.075f, 0.086f, 1f);        // #111316

    [MenuItem("Tools/Overhaul All UI")]
    public static void Run()
    {
        TMP_FontAsset libTmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (libTmpFont == null)
        {
            throw new Exception("[HorrorUIOverhaul] Could not load LiberationSans SDF.asset");
        }

        Font libLegacyFont = AssetDatabase.LoadAssetAtPath<Font>(
            "Assets/ThirdParty/HorrorSurvivalKit/Standard Assets/Fonts/OpenSans/OpenSansRegular.ttf");
        Font boldLegacyFont = AssetDatabase.LoadAssetAtPath<Font>(
            "Assets/ThirdParty/HorrorSurvivalKit/Standard Assets/Fonts/OpenSans/OpenSansSemibold.ttf");
        if (libLegacyFont == null)
        {
            libLegacyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (libLegacyFont == null) libLegacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        if (boldLegacyFont == null) boldLegacyFont = libLegacyFont;

        Material cleanShadowMat = EnsureCleanTmpShadowMaterial(libTmpFont);
        Sprite playerArrowSprite = EnsureTacticalPlayerArrowSprite();
        Sprite menuGradientSprite = EnsureMenuLeftGradientSprite();

        OverhaulMainMenu(libTmpFont, libLegacyFont, boldLegacyFont, cleanShadowMat, menuGradientSprite);
        OverhaulEndScreen(libTmpFont);
        OverhaulHorrorScene(libTmpFont, libLegacyFont, boldLegacyFont, cleanShadowMat, playerArrowSprite);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HorrorUIOverhaul] Completed UI overhaul across MainMenu, EndScreen, and HorrorScene.");
    }

    private static Material EnsureCleanTmpShadowMaterial(TMP_FontAsset fontAsset)
    {
        if (!AssetDatabase.IsValidFolder("Assets/UI"))
            AssetDatabase.CreateFolder("Assets", "UI");
        if (!AssetDatabase.IsValidFolder("Assets/UI/Materials"))
            AssetDatabase.CreateFolder("Assets/UI", "Materials");

        string matPath = "Assets/UI/Materials/UI_Clean_TMP.mat";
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

        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.90f));
        mat.SetFloat("_UnderlayOffsetX", 0.45f);
        mat.SetFloat("_UnderlayOffsetY", -0.45f);
        mat.SetFloat("_UnderlaySoftness", 0.35f);
        mat.SetFloat("_UnderlayDilate", 0.05f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Sprite EnsureTacticalPlayerArrowSprite()
    {
        if (!AssetDatabase.IsValidFolder("Assets/UI"))
            AssetDatabase.CreateFolder("Assets", "UI");
        if (!AssetDatabase.IsValidFolder("Assets/UI/Sprites"))
            AssetDatabase.CreateFolder("Assets/UI", "Sprites");

        string assetPath = "Assets/UI/Sprites/TacticalPlayerArrow.png";
        string fullPath = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), assetPath);

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];

        Vector2 tip = new Vector2(32f, 56f);
        Vector2 left = new Vector2(14f, 12f);
        Vector2 notch = new Vector2(32f, 22f);
        Vector2 right = new Vector2(50f, 12f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 4x4 supersampling for crisp edges
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                {
                    for (int sx = 0; sx < 4; sx++)
                    {
                        Vector2 p = new Vector2(x + (sx + 0.5f) * 0.25f, y + (sy + 0.5f) * 0.25f);
                        if (PointInTri(p, tip, left, notch) || PointInTri(p, tip, notch, right))
                        {
                            hits++;
                        }
                    }
                }
                byte a = (byte)Mathf.RoundToInt((hits / 16f) * 255f);
                pixels[y * size + x] = new Color32(236, 234, 228, a);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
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
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite EnsureMenuLeftGradientSprite()
    {
        if (!AssetDatabase.IsValidFolder("Assets/UI"))
            AssetDatabase.CreateFolder("Assets", "UI");
        if (!AssetDatabase.IsValidFolder("Assets/UI/Sprites"))
            AssetDatabase.CreateFolder("Assets/UI", "Sprites");

        string assetPath = "Assets/UI/Sprites/MenuLeftGradient.png";
        string fullPath = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), assetPath);

        const int w = 256;
        const int h = 4;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[w * h];

        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1);
            byte a;
            if (u <= 0.30f)
            {
                a = 246;
            }
            else
            {
                float t = (u - 0.30f) / 0.70f;
                float eased = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI);
                a = (byte)Mathf.RoundToInt(Mathf.Lerp(246f, 135f, eased));
            }
            Color32 col = new Color32(7, 8, 11, a);
            for (int y = 0; y < h; y++)
            {
                pixels[y * w + x] = col;
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
        float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
        float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
        bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
        bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);
        return !(hasNeg && hasPos);
    }

    // -------------------------------------------------------------------------
    // 1. MAIN MENU
    // -------------------------------------------------------------------------
    private static void OverhaulMainMenu(TMP_FontAsset tmpFont, Font legacyFont, Font boldLegacyFont, Material cleanShadowMat, Sprite menuGradientSprite)
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject canvasGo = FindInScene("Canvas");
        ConfigureCanvasScaler(canvasGo, 1920f, 1080f, 0.5f);

        // Background neutral cold charcoal + seamless full-width gradient scrim
        GameObject bgGo = FindChild(canvasGo.transform, "Background");
        if (bgGo != null)
        {
            var bgImg = bgGo.GetComponent<Image>();
            if (bgImg != null) bgImg.color = new Color(0.28f, 0.30f, 0.34f, 1f); // subtle cold atmospheric house silhouette on right
            StripDecorators(bgGo);

            GameObject scrim = EnsureChildUI(bgGo.transform, "LeftScrim");
            var scrimRt = scrim.GetComponent<RectTransform>();
            scrimRt.anchorMin = Vector2.zero;
            scrimRt.anchorMax = Vector2.one;
            scrimRt.pivot = new Vector2(0.5f, 0.5f);
            scrimRt.anchoredPosition = Vector2.zero;
            scrimRt.sizeDelta = Vector2.zero;
            var scrimImg = EnsureComponent<Image>(scrim);
            scrimImg.sprite = menuGradientSprite;
            scrimImg.type = Image.Type.Simple;
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = false;
        }

        // Disable cartoon title sprite
        GameObject gameNameGo = FindChild(canvasGo.transform, "game name");
        if (gameNameGo != null) gameNameGo.SetActive(false);

        // Clean Top-Left Title Elements
        var titleGo = EnsureChildUI(canvasGo.transform, "TitleText");
        SetTopLeftRect(titleGo, 110f, -140f, 720f, 72f);
        var titleTmp = EnsureComponent<TextMeshProUGUI>(titleGo);
        StyleTMP(titleTmp, tmpFont, cleanShadowMat, "OUTBREAK", 48f, BoneWhite, TextAlignmentOptions.Left, FontStyles.Bold, 12f);

        var hairGo = EnsureChildUI(canvasGo.transform, "TitleHairline");
        SetTopLeftRect(hairGo, 110f, -214f, 380f, 1.5f);
        var hairImg = EnsureComponent<Image>(hairGo);
        hairImg.sprite = null;
        hairImg.color = new Color(0.925f, 0.918f, 0.894f, 0.188f); // #ECEAE430
        hairImg.raycastTarget = false;

        var subGo = EnsureChildUI(canvasGo.transform, "SubtitleText");
        SetTopLeftRect(subGo, 110f, -230f, 600f, 32f);
        var subTmp = EnsureComponent<TextMeshProUGUI>(subGo);
        StyleTMP(subTmp, tmpFont, cleanShadowMat, "FOUR DAYS TO EXTRACTION", 15f, Ash, TextAlignmentOptions.Left, FontStyles.Normal, 6f);

        // Play & Exit Buttons (zero overlap, clean borderless text-button style)
        var playGo = FindChild(canvasGo.transform, "Play");
        if (playGo != null)
        {
            playGo.SetActive(true);
            SetTopLeftRect(playGo, 110f, -330f, 360f, 52f);
            StyleFramelessMenuButton(playGo, "NEW OPERATION", tmpFont, cleanShadowMat, 26f, 4f, TextAlignmentOptions.MidlineLeft);
        }

        var settingsGo = FindChild(canvasGo.transform, "Settings");
        if (settingsGo != null) settingsGo.SetActive(false);

        var exitGo = FindChild(canvasGo.transform, "Exit");
        if (exitGo != null)
        {
            exitGo.SetActive(true);
            SetTopLeftRect(exitGo, 110f, -396f, 360f, 52f);
            StyleFramelessMenuButton(exitGo, "QUIT", tmpFont, cleanShadowMat, 26f, 4f, TextAlignmentOptions.MidlineLeft);
        }

        // BestRecordText Bottom-Left
        var bestGo = EnsureChildUI(canvasGo.transform, "BestRecordText");
        var bestRt = bestGo.GetComponent<RectTransform>();
        bestRt.anchorMin = new Vector2(0f, 0f);
        bestRt.anchorMax = new Vector2(0f, 0f);
        bestRt.pivot = new Vector2(0f, 0f);
        bestRt.anchoredPosition = new Vector2(110f, 62f);
        bestRt.sizeDelta = new Vector2(640f, 28f);
        var bestTmp = EnsureComponent<TextMeshProUGUI>(bestGo);
        StyleTMP(bestTmp, tmpFont, cleanShadowMat, "BEST SURVIVAL  \u00b7  0/4 DAYS  \u00b7  HIGH SCORE  00000", 14f, MutedHint, TextAlignmentOptions.Left, FontStyles.Normal, 2f);

        var loadSceneComp = UnityEngine.Object.FindAnyObjectByType<LoadScene>(FindObjectsInactive.Include);
        if (loadSceneComp != null)
        {
            loadSceneComp.bestRecordText = bestTmp;
            EditorUtility.SetDirty(loadSceneComp);
        }

        // LoadingScreen
        var loadingGo = FindChild(canvasGo.transform, "LoadingScreen");
        if (loadingGo != null)
        {
            loadingGo.SetActive(false);
            var lRt = loadingGo.GetComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.anchoredPosition = Vector2.zero;
            lRt.sizeDelta = Vector2.zero;

            var lImg = loadingGo.GetComponent<Image>();
            if (lImg != null)
            {
                lImg.sprite = null;
                lImg.color = new Color(0.027f, 0.031f, 0.043f, 1f); // #07080BFF
            }

            var sliderGo = FindChild(loadingGo.transform, "Slider");
            if (sliderGo != null)
            {
                SetCenterRect(sliderGo, 0f, -40f, 460f, 4f);
                var slBg = FindChild(sliderGo.transform, "Background");
                if (slBg != null)
                {
                    var sbgRt = slBg.GetComponent<RectTransform>();
                    sbgRt.anchorMin = Vector2.zero;
                    sbgRt.anchorMax = Vector2.one;
                    sbgRt.anchoredPosition = Vector2.zero;
                    sbgRt.sizeDelta = Vector2.zero;
                    var img = slBg.GetComponent<Image>();
                    if (img != null) { img.sprite = null; img.color = new Color(0.925f, 0.918f, 0.894f, 0.102f); } // #ECEAE41A
                }
                var fillArea = FindChild(sliderGo.transform, "Fill Area");
                if (fillArea != null)
                {
                    var faRt = fillArea.GetComponent<RectTransform>();
                    faRt.anchorMin = Vector2.zero;
                    faRt.anchorMax = Vector2.one;
                    faRt.anchoredPosition = Vector2.zero;
                    faRt.sizeDelta = Vector2.zero;
                    var fillGo = FindChild(fillArea.transform, "Fill");
                    if (fillGo != null)
                    {
                        var fRt = fillGo.GetComponent<RectTransform>();
                        fRt.anchorMin = Vector2.zero;
                        fRt.anchorMax = Vector2.one;
                        fRt.anchoredPosition = Vector2.zero;
                        fRt.sizeDelta = Vector2.zero;
                        var fImg = fillGo.GetComponent<Image>();
                        if (fImg != null) { fImg.sprite = null; fImg.color = BoneWhite; }
                    }
                }
            }

            var loadTxtGo = FindChild(loadingGo.transform, "Loading Text");
            if (loadTxtGo != null)
            {
                SetCenterRect(loadTxtGo, 0f, 12f, 460f, 36f);
                var txt = loadTxtGo.GetComponent<Text>();
                if (txt != null)
                {
                    StripDecorators(loadTxtGo);
                    txt.material = null;
                    txt.font = boldLegacyFont;
                    txt.fontStyle = FontStyle.Normal;
                    txt.fontSize = 20;
                    txt.color = BoneWhite;
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.text = "LOADING...";
                }
            }

            var pctGo = FindChild(loadingGo.transform, "Loadpercentage");
            if (pctGo != null)
            {
                SetCenterRect(pctGo, 0f, -76f, 200f, 28f);
                var txt = pctGo.GetComponent<Text>();
                if (txt != null)
                {
                    StripDecorators(pctGo);
                    txt.material = null;
                    txt.font = legacyFont;
                    txt.fontStyle = FontStyle.Normal;
                    txt.fontSize = 15;
                    txt.color = Ash;
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.text = "0%";
                }
            }

            loadingGo.transform.SetAsLastSibling();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // -------------------------------------------------------------------------
    // 2. END SCREEN
    // -------------------------------------------------------------------------
    private static void OverhaulEndScreen(TMP_FontAsset tmpFont)
    {
        string scenePath = "Assets/Scenes/EndScreen.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject canvasGo = FindInScene("Canvas");
        ConfigureCanvasScaler(canvasGo, 1920f, 1080f, 0.5f);

        var panelGo = FindChild(canvasGo.transform, "Panel");
        if (panelGo != null)
        {
            var img = panelGo.GetComponent<Image>();
            if (img != null) { img.sprite = null; img.color = new Color(0.031f, 0.035f, 0.043f, 1f); } // #08090BFF
        }

        var btnGo = FindChild(canvasGo.transform, "Button");
        if (btnGo != null)
        {
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;

            var img = btnGo.GetComponent<Image>();
            if (img != null) { img.sprite = null; img.color = new Color(0f, 0f, 0f, 0f); }

            var btn = btnGo.GetComponent<Button>();
            if (btn != null)
            {
                var cb = btn.colors;
                cb.normalColor = Color.clear;
                cb.highlightedColor = Color.clear;
                cb.pressedColor = Color.clear;
                cb.selectedColor = Color.clear;
                btn.colors = cb;
            }

            var btnTxt = FindChild(btnGo.transform, "Text (TMP)");
            if (btnTxt != null) btnTxt.SetActive(false);
        }

        var endHeaderGo = EnsureChildUI(canvasGo.transform, "EndHeader");
        SetCenterRect(endHeaderGo, 0f, 180f, 720f, 54f);
        var ehTmp = EnsureComponent<TextMeshProUGUI>(endHeaderGo);
        StyleTMP(ehTmp, tmpFont, tmpFont.material, "SIGNAL LOST", 38f, BoneWhite, TextAlignmentOptions.Center, FontStyles.Bold, 10f);

        var endHairGo = EnsureChildUI(canvasGo.transform, "EndHairline");
        SetCenterRect(endHairGo, 0f, 138f, 420f, 1.5f);
        var ehImg = EnsureComponent<Image>(endHairGo);
        ehImg.sprite = null;
        ehImg.color = HairlineCol;
        ehImg.raycastTarget = false;

        var statsGo = FindChild(canvasGo.transform, "StatsSummaryText");
        if (statsGo != null)
        {
            SetCenterRect(statsGo, 0f, -35f, 880f, 320f);
            var stTmp = statsGo.GetComponent<TextMeshProUGUI>();
            if (stTmp != null)
            {
                StyleTMP(stTmp, tmpFont, tmpFont.material, stTmp.text, 20f, SoftBone, TextAlignmentOptions.Center, FontStyles.Normal, 0f);
                stTmp.lineSpacing = 14f;
                stTmp.raycastTarget = false;
            }
        }

        var pressEscGo = FindChild(canvasGo.transform, "Press esc");
        if (pressEscGo != null) pressEscGo.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // -------------------------------------------------------------------------
    // 3. HORROR SCENE
    // -------------------------------------------------------------------------
    private static void OverhaulHorrorScene(TMP_FontAsset tmpFont, Font legacyFont, Font boldLegacyFont, Material cleanShadowMat, Sprite playerArrowSprite)
    {
        string scenePath = "Assets/Scenes/HorrorScene.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject canvasGo = FindInScene("Canvas");
        GameObject resumeGo = FindInScene("Resumemenu");

        ConfigureCanvasScaler(canvasGo, 1920f, 1080f, 0.5f);
        ConfigureCanvasScaler(resumeGo, 1920f, 1080f, 0.5f);

        // --- Wire ALL 12 Voice Clips + 4 SFX Clips ---
        WireHorrorAudioClips(canvasGo);

        // --- Layer 10 Minimap World Markers + PlayerMarker ---
        RecolorLayer10Markers();

        // --- Minimap & Top-Left DaySurvivalHUD ---
        var minimapGo = FindChild(canvasGo.transform, "MinimapPanel");
        if (minimapGo != null)
        {
            SetTopLeftRect(minimapGo, 24f, -24f, 180f, 180f);
            var mmBg = FindChild(minimapGo.transform, "MinimapBG");
            if (mmBg != null)
            {
                SetCenterRect(mmBg, 0f, 0f, 174f, 174f);
                var img = mmBg.GetComponent<Image>();
                if (img != null) img.color = new Color(0.031f, 0.035f, 0.043f, 0.722f); // #08090BB8
            }
            var mmMask = FindChild(minimapGo.transform, "MinimapMask");
            if (mmMask != null)
            {
                SetCenterRect(mmMask, 0f, 0f, 168f, 168f);
                var mmRender = FindChild(mmMask.transform, "MinimapRender");
                if (mmRender != null) SetCenterRect(mmRender, 0f, 0f, 168f, 168f);
            }
            var mmBorder = FindChild(minimapGo.transform, "MinimapBorder");
            if (mmBorder != null)
            {
                SetCenterRect(mmBorder, 0f, 0f, 178f, 178f);
                var img = mmBorder.GetComponent<Image>();
                if (img != null) img.color = new Color(0.925f, 0.918f, 0.894f, 0.22f); // #ECEAE438
            }
            var pMarker = FindChild(minimapGo.transform, "PlayerMarker");
            if (pMarker != null)
            {
                SetCenterRect(pMarker, 0f, 0f, 20f, 20f);
                var img = pMarker.GetComponent<Image>();
                if (img != null)
                {
                    if (playerArrowSprite != null) img.sprite = playerArrowSprite;
                    img.color = BoneWhite;
                    img.raycastTarget = false;
                }
            }
            var compassRim = FindChild(minimapGo.transform, "CompassRim");
            if (compassRim != null)
            {
                SetCenterRect(compassRim, 0f, 0f, 172f, 172f);
                var northGo = FindChild(compassRim.transform, "NorthMarker");
                if (northGo != null)
                {
                    var nRt = northGo.GetComponent<RectTransform>();
                    nRt.anchorMin = new Vector2(0.5f, 1f);
                    nRt.anchorMax = new Vector2(0.5f, 1f);
                    nRt.pivot = new Vector2(0.5f, 0.5f);
                    nRt.anchoredPosition = new Vector2(0f, -10f);
                    nRt.sizeDelta = new Vector2(20f, 20f);
                    var nTxt = northGo.GetComponent<Text>();
                    if (nTxt != null)
                    {
                        nTxt.font = legacyFont;
                        nTxt.fontSize = 13;
                        nTxt.fontStyle = FontStyle.Bold;
                        nTxt.color = new Color(0.925f, 0.918f, 0.894f, 0.80f); // #ECEAE4CC
                    }
                }
            }
        }

        // DaySurvivalHUD (frameless Top-Left)
        var dayHudGo = FindChild(canvasGo.transform, "DaySurvivalHUD");
        if (dayHudGo != null)
        {
            SetTopLeftRect(dayHudGo, 24f, -220f, 220f, 72f);
            DisableBackgroundAndDecorators(dayHudGo);

            var dTxt = FindChild(dayHudGo.transform, "DayText");
            if (dTxt != null)
            {
                SetTopLeftStretchRect(dTxt, 0f, 0f, 0f, 22f);
                var tmp = dTxt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "DAY 1 / 4", 17f, BoneWhite, TextAlignmentOptions.Left, FontStyles.Bold, 2f);
            }
            var tTxt = FindChild(dayHudGo.transform, "TimerText");
            if (tTxt != null)
            {
                SetTopLeftStretchRect(tTxt, 0f, -24f, 0f, 20f);
                var tmp = tTxt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "01:35", 13.5f, new Color(0.659f, 0.647f, 0.620f, 1f), TextAlignmentOptions.Left, FontStyles.Normal, 1.5f);
            }
            var sTxt = FindChild(dayHudGo.transform, "ScoreHudText");
            if (sTxt != null)
            {
                SetTopLeftStretchRect(sTxt, 0f, -46f, 0f, 20f);
                var tmp = sTxt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "SCORE  00000   \u00b7   KILLS  0", 12.5f, DimLabel, TextAlignmentOptions.Left, FontStyles.Normal, 1f);
            }
        }

        var scoreToastGo = FindChild(canvasGo.transform, "ScorePopupToast");
        if (scoreToastGo != null)
        {
            SetTopLeftRect(scoreToastGo, 24f, -304f, 360f, 26f);
            var tmp = scoreToastGo.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "", 14f, SoftBone, TextAlignmentOptions.Left, FontStyles.Normal, 1f);
        }

        var stealthGo = FindChild(canvasGo.transform, "HiddenStatusBadge");
        if (stealthGo != null)
        {
            SetTopLeftRect(stealthGo, 24f, -332f, 340f, 26f);
            var tmp = stealthGo.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "STEALTH  \u00b7  HIDDEN", 13f, new Color(0.784f, 0.773f, 0.741f, 1f), TextAlignmentOptions.TopLeft, FontStyles.Normal, 1.5f);
        }

        // --- Top-Right PlayerStatusHUD (Frameless Monochrome Bars) ---
        var statusHudGo = FindChild(canvasGo.transform, "PlayerStatusHUD");
        if (statusHudGo != null)
        {
            var rt = statusHudGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-28f, -24f);
            rt.sizeDelta = new Vector2(256f, 152f);
            DisableBackgroundAndDecorators(statusHudGo);

            var condGo = FindChild(statusHudGo.transform, "ConditionText");
            if (condGo != null)
            {
                SetTopStretchRect(condGo, 0f, -2f, 0f, 24f);
                var tmp = condGo.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "FINE", 16f, BoneWhite, TextAlignmentOptions.Right, FontStyles.Bold, 3f);
            }

            StyleStatusRow(FindChild(statusHudGo.transform, "HealthRow"), -32f, "HEALTH", "100",
                new Color(0.894f, 0.882f, 0.855f, 1f), tmpFont, cleanShadowMat);
            StyleStatusRow(FindChild(statusHudGo.transform, "StaminaRow"), -74f, "STAMINA", "100",
                Ash, tmpFont, cleanShadowMat);
            StyleStatusRow(FindChild(statusHudGo.transform, "InfectionRow"), -116f, "INFECTION", "0%",
                new Color(0.471f, 0.459f, 0.431f, 1f), tmpFont, cleanShadowMat);
        }

        // --- Bottom-Right RE_WeaponHUD (Frameless) ---
        var weaponHudGo = FindChild(canvasGo.transform, "RE_WeaponHUD");
        if (weaponHudGo != null)
        {
            var rt = weaponHudGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-28f, 26f);
            rt.sizeDelta = new Vector2(310f, 68f);
            DisableBackgroundAndDecorators(weaponHudGo);

            var wName = FindChild(weaponHudGo.transform, "WeaponName");
            if (wName != null)
            {
                SetTopStretchRect(wName, 0f, -4f, 0f, 22f);
                var tmp = wName.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "COMBAT KNIFE", 13f, Ash, TextAlignmentOptions.Right, FontStyles.Normal, 3f);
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
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "MELEE", 22f, BoneWhite, TextAlignmentOptions.Right, FontStyles.Bold, 1f);
            }
        }

        // --- Top-Center Frameless Banners (Unstacked) ---
        var morningBanner = FindChild(canvasGo.transform, "MorningWarningBanner");
        if (morningBanner != null)
        {
            morningBanner.SetActive(false);
            SetTopCenterRect(morningBanner, 0f, -32f, 760f, 84f);
            DisableBackgroundAndDecorators(morningBanner);

            var wt = FindChild(morningBanner.transform, "WarningTitle");
            if (wt != null)
            {
                SetTopStretchRect(wt, 0f, -2f, 0f, 28f);
                var tmp = wt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "DAY 1  \u00b7  CONTAINMENT BREACH", 21f, BoneWhite, TextAlignmentOptions.Center, FontStyles.Bold, 4f);
            }
            var div = EnsureChildUI(morningBanner.transform, "Hairline");
            SetTopCenterRect(div, 0f, -34f, 360f, 1f);
            var divImg = EnsureComponent<Image>(div);
            divImg.sprite = null;
            divImg.color = HairlineCol;
            divImg.raycastTarget = false;

            var ws = FindChild(morningBanner.transform, "WarningSubtitle");
            if (ws != null)
            {
                SetTopStretchRect(ws, 0f, -40f, 0f, 40f);
                var tmp = ws.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "Walkers approaching. Search Police Armory & The Rusty Club for Molotov supplies.", 15f, SubAsh, TextAlignmentOptions.Center, FontStyles.Normal, 0f);
            }
        }

        var missionBanner = FindChild(canvasGo.transform, "MissionBanner");
        if (missionBanner != null)
        {
            missionBanner.SetActive(false);
            SetTopCenterRect(missionBanner, 0f, -32f, 760f, 84f);
            DisableBackgroundAndDecorators(missionBanner);

            var mt = FindChild(missionBanner.transform, "Title");
            if (mt != null)
            {
                SetTopStretchRect(mt, 0f, -2f, 0f, 26f);
                var tmp = mt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "OBJECTIVE", 19f, BoneWhite, TextAlignmentOptions.Center, FontStyles.Bold, 4f);
            }
            var div = EnsureChildUI(missionBanner.transform, "Hairline");
            SetTopCenterRect(div, 0f, -32f, 360f, 1f);
            var divImg = EnsureComponent<Image>(div);
            divImg.sprite = null;
            divImg.color = HairlineCol;
            divImg.raycastTarget = false;

            var ms = FindChild(missionBanner.transform, "Subtitle");
            if (ms != null)
            {
                SetTopStretchRect(ms, 0f, -38f, 0f, 44f);
                var tmp = ms.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "Find Safe Spot, Craft Molotov & Survive Night 1\n<size=12><color=#8F8D87>[TAB] FIELD LOG</color></size>", 15f, SubAsh, TextAlignmentOptions.Center, FontStyles.Normal, 0f);
            }
        }

        var dayTrans = FindChild(canvasGo.transform, "DayTransitionBanner");
        if (dayTrans != null)
        {
            dayTrans.SetActive(false);
            SetCenterRect(dayTrans, 0f, 0f, 1920f, 128f);
            StripDecorators(dayTrans);
            var img = dayTrans.GetComponent<Image>();
            if (img != null) { img.sprite = null; img.color = new Color(0.027f, 0.031f, 0.043f, 0.784f); }
            var tt = FindChild(dayTrans.transform, "TransitionText");
            if (tt != null)
            {
                var tmp = tt.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "DAY 1 SURVIVED\nSECTOR BORDER UNLOCKED", 22f, BoneWhite, TextAlignmentOptions.Center, FontStyles.Bold, 3f);
            }
        }

        // --- Bottom-Center CaptionPanel + RadioIndicator ---
        var captionPanel = FindChild(canvasGo.transform, "CaptionPanel");
        if (captionPanel != null)
        {
            captionPanel.SetActive(false);
            var cRt = captionPanel.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 32f);
            cRt.sizeDelta = new Vector2(880f, 92f);
            StripDecorators(captionPanel);
            var cImg = captionPanel.GetComponent<Image>();
            if (cImg != null)
            {
                cImg.enabled = true;
                cImg.sprite = null;
                cImg.color = new Color(0.031f, 0.035f, 0.043f, 0.522f); // #08090B85
                cImg.raycastTarget = false;
            }

            var radInd = EnsureChildUI(captionPanel.transform, "RadioIndicator");
            var rRt = radInd.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 1f);
            rRt.anchorMax = new Vector2(0f, 1f);
            rRt.pivot = new Vector2(0.5f, 0.5f);
            rRt.anchoredPosition = new Vector2(18f, -17f);
            rRt.sizeDelta = new Vector2(8f, 8f);
            var rImg = EnsureComponent<Image>(radInd);
            rImg.sprite = null;
            rImg.color = new Color(0.925f, 0.918f, 0.894f, 0.80f);
            rImg.raycastTarget = false;
            radInd.SetActive(false);

            var spkGo = FindChild(captionPanel.transform, "SpeakerText");
            if (spkGo != null)
            {
                var sRt = spkGo.GetComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0f, 1f);
                sRt.anchorMax = new Vector2(1f, 1f);
                sRt.pivot = new Vector2(0f, 1f);
                sRt.anchoredPosition = new Vector2(34f, -8f);
                sRt.sizeDelta = new Vector2(-68f, 20f);
                var tmp = spkGo.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "CAPTAIN  \u00b7  RADIO", 13f, new Color(0.659f, 0.647f, 0.620f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 3f);
            }

            var bodyGo = FindChild(captionPanel.transform, "CaptionBodyText");
            if (bodyGo != null)
            {
                var bRt = bodyGo.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0f, 0f);
                bRt.anchorMax = new Vector2(1f, 1f);
                bRt.pivot = new Vector2(0.5f, 0.5f);
                bRt.anchoredPosition = new Vector2(0f, -10f);
                bRt.sizeDelta = new Vector2(-68f, -34f);
                var tmp = bodyGo.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "", 20f, BodyBone, TextAlignmentOptions.TopLeft, FontStyles.Normal, 0f);
            }

            var tipGo = FindChild(captionPanel.transform, "CaptionTip");
            if (tipGo != null)
            {
                var tRt = tipGo.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(1f, 0f);
                tRt.anchorMax = new Vector2(1f, 0f);
                tRt.pivot = new Vector2(1f, 0f);
                tRt.anchoredPosition = new Vector2(-16f, 6f);
                tRt.sizeDelta = new Vector2(160f, 18f);
                var tmp = tipGo.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, cleanShadowMat, "[C] SUBTITLES", 11f, new Color(1f, 1f, 1f, 0.302f), TextAlignmentOptions.BottomRight, FontStyles.Normal, 1f);
            }

            var dsm = UnityEngine.Object.FindAnyObjectByType<DaySurvivalManager>(FindObjectsInactive.Include);
            if (dsm != null)
            {
                dsm.radioIndicatorObject = radInd;
                EditorUtility.SetDirty(dsm);
            }
        }

        // --- InventoryMenu ---
        OverhaulInventoryMenu(canvasGo, tmpFont, legacyFont, boldLegacyFont);

        // --- MissionOverlayPanel ([TAB] Field Log) ---
        var missionOverlay = FindChild(canvasGo.transform, "MissionOverlayPanel");
        if (missionOverlay != null)
        {
            missionOverlay.SetActive(false);
            SetCenterRect(missionOverlay, 0f, 0f, 880f, 540f);
            StripDecorators(missionOverlay);
            var mImg = missionOverlay.GetComponent<Image>();
            if (mImg != null) { mImg.sprite = null; mImg.color = new Color(0.039f, 0.043f, 0.051f, 0.937f); } // #0A0B0DEF

            var hdr = FindChild(missionOverlay.transform, "Header");
            if (hdr != null)
            {
                SetTopStretchRect(hdr, 0f, -20f, -56f, 30f);
                var tmp = hdr.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, tmpFont.material, "FIELD LOG  \u00b7  OBJECTIVES", 21f, BoneWhite, TextAlignmentOptions.Center, FontStyles.Bold, 5f);
            }
            var div = FindChild(missionOverlay.transform, "Divider");
            if (div != null)
            {
                SetTopStretchRect(div, 0f, -58f, -56f, 1f);
                var dImg = div.GetComponent<Image>();
                if (dImg != null) { dImg.sprite = null; dImg.color = new Color(0.925f, 0.918f, 0.894f, 0.125f); }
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
                if (tmp != null) StyleTMP(tmp, tmpFont, tmpFont.material, "", 16.5f, SoftBone, TextAlignmentOptions.TopLeft, FontStyles.Normal, 0f);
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
                if (tmp != null) StyleTMP(tmp, tmpFont, tmpFont.material, "[TAB / ESC] CLOSE", 13f, MutedHint, TextAlignmentOptions.Center, FontStyles.Normal, 2f);
            }
        }

        // --- Resumemenu (Pause) ---
        if (resumeGo != null)
        {
            resumeGo.SetActive(false);
            var bg = FindChild(resumeGo.transform, "Background");
            if (bg != null)
            {
                var bImg = bg.GetComponent<Image>();
                if (bImg != null) { bImg.sprite = null; bImg.color = new Color(0.027f, 0.031f, 0.039f, 0.847f); } // #07080AD8
            }

            var pTitle = EnsureChildUI(resumeGo.transform, "PauseTitle");
            SetCenterRect(pTitle, 0f, 165f, 440f, 48f);
            var ptTmp = EnsureComponent<TextMeshProUGUI>(pTitle);
            StyleTMP(ptTmp, tmpFont, tmpFont.material, "PAUSED", 34f, BoneWhite, TextAlignmentOptions.Center, FontStyles.Bold, 10f);

            var pHair = EnsureChildUI(resumeGo.transform, "PauseHairline");
            SetCenterRect(pHair, 0f, 128f, 320f, 1f);
            var phImg = EnsureComponent<Image>(pHair);
            phImg.sprite = null;
            phImg.color = HairlineCol;
            phImg.raycastTarget = false;

            var resBtn = FindChild(resumeGo.transform, "resume");
            if (resBtn != null)
            {
                resBtn.SetActive(true);
                SetCenterRect(resBtn, 0f, 62f, 340f, 48f);
                StyleFramelessMenuButton(resBtn, "RESUME", tmpFont, tmpFont.material, 24f, 4f, TextAlignmentOptions.Center);
            }
            var playBtn = FindChild(resumeGo.transform, "Play");
            if (playBtn != null)
            {
                playBtn.SetActive(true);
                SetCenterRect(playBtn, 0f, 4f, 340f, 48f);
                StyleFramelessMenuButton(playBtn, "RESTART OPERATION", tmpFont, tmpFont.material, 24f, 4f, TextAlignmentOptions.Center);
            }
            var setBtn = FindChild(resumeGo.transform, "Settings");
            if (setBtn != null) setBtn.SetActive(false);
            var exitBtn = FindChild(resumeGo.transform, "Exit");
            if (exitBtn != null)
            {
                exitBtn.SetActive(true);
                SetCenterRect(exitBtn, 0f, -54f, 340f, 48f);
                StyleFramelessMenuButton(exitBtn, "QUIT TO MENU", tmpFont, tmpFont.material, 24f, 4f, TextAlignmentOptions.Center);
            }
        }

        // --- YouWon ---
        var youWonGo = FindChild(canvasGo.transform, "YouWon");
        if (youWonGo != null)
        {
            youWonGo.SetActive(false);
            var yImg = youWonGo.GetComponent<Image>();
            if (yImg != null) { yImg.sprite = null; yImg.color = new Color(0.027f, 0.031f, 0.039f, 0.949f); } // #07080AF2

            var yTitle = FindChild(youWonGo.transform, "Text (TMP)");
            if (yTitle != null)
            {
                SetCenterRect(yTitle, 0f, 180f, 840f, 54f);
                var tmp = yTitle.GetComponent<TextMeshProUGUI>();
                if (tmp != null) StyleTMP(tmp, tmpFont, tmpFont.material, "EXTRACTION COMPLETE", 34f, BoneWhite, TextAlignmentOptions.Center, FontStyles.Bold, 8f);
            }

            var yHair = EnsureChildUI(youWonGo.transform, "YouWonHairline");
            SetCenterRect(yHair, 0f, 140f, 420f, 1f);
            var yhImg = EnsureComponent<Image>(yHair);
            yhImg.sprite = null;
            yhImg.color = HairlineCol;
            yhImg.raycastTarget = false;

            var sumGo = FindChild(youWonGo.transform, "SummaryStatsText");
            if (sumGo != null)
            {
                SetCenterRect(sumGo, 0f, -30f, 840f, 300f);
                var tmp = sumGo.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    StyleTMP(tmp, tmpFont, tmpFont.material, tmp.text, 20f, SoftBone, TextAlignmentOptions.Center, FontStyles.Normal, 0f);
                    tmp.lineSpacing = 14f;
                }
            }
        }

        // --- PickupPannel, DoorMessage, _GUI ---
        var pickupGo = FindChild(canvasGo.transform, "PickupPannel");
        if (pickupGo != null)
        {
            var mainTitle = FindChild(pickupGo.transform, "MAinTitle");
            if (mainTitle != null)
            {
                var txt = mainTitle.GetComponent<Text>();
                if (txt != null) { txt.font = legacyFont; txt.color = BoneWhite; }
            }
            var act = FindChild(pickupGo.transform, "Action");
            if (act != null)
            {
                var txt = act.GetComponent<Text>();
                if (txt != null) { txt.font = legacyFont; txt.color = Ash; }
            }
        }

        var doorMsgGo = FindChild(canvasGo.transform, "DoorMessage");
        if (doorMsgGo != null)
        {
            var rt = doorMsgGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 145f);
            rt.sizeDelta = new Vector2(720f, 40f);
            var txt = doorMsgGo.GetComponent<Text>();
            if (txt != null)
            {
                txt.font = legacyFont;
                txt.fontSize = 18;
                txt.color = BoneWhite;
                txt.alignment = TextAnchor.MiddleCenter;
            }
        }

        var guiHint = FindChild(canvasGo.transform, "_GUI");
        if (guiHint != null) guiHint.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void OverhaulInventoryMenu(GameObject canvasGo, TMP_FontAsset tmpFont, Font legacyFont, Font boldLegacyFont)
    {
        var invGo = FindChild(canvasGo.transform, "InventoryMenu");
        if (invGo == null) return;

        ResetScalesRecursive(invGo.transform);

        invGo.SetActive(false);
        var invRt = invGo.GetComponent<RectTransform>();
        invRt.anchorMin = Vector2.zero;
        invRt.anchorMax = Vector2.one;
        invRt.pivot = new Vector2(0.5f, 0.5f);
        invRt.anchoredPosition = Vector2.zero;
        invRt.sizeDelta = Vector2.zero;

        var invImg = invGo.GetComponent<Image>();
        if (invImg != null)
        {
            invImg.enabled = true;
            invImg.sprite = null;
            invImg.color = new Color(0.020f, 0.024f, 0.031f, 0.565f); // #05060890
            invImg.raycastTarget = true;
        }

        // Matte Dark Tactical Case Frame behind everything inside InventoryMenu
        var caseFrame = EnsureChildUI(invGo.transform, "InventoryCaseFrame");
        caseFrame.transform.SetAsFirstSibling();
        SetCenterRect(caseFrame, 0f, 0f, 1180f, 640f);
        var cfImg = EnsureComponent<Image>(caseFrame);
        cfImg.sprite = null;
        cfImg.color = new Color(0.043f, 0.047f, 0.059f, 0.941f); // #0B0C0FF0
        cfImg.raycastTarget = false;

        var vDiv = EnsureChildUI(caseFrame.transform, "CaseVerticalDivider");
        SetCenterRect(vDiv, 0f, -16f, 1f, 548f);
        var vdImg = EnsureComponent<Image>(vDiv);
        vdImg.sprite = null;
        vdImg.color = new Color(0.925f, 0.918f, 0.894f, 0.110f); // #ECEAE41C
        vdImg.raycastTarget = false;

        var hDiv = EnsureChildUI(caseFrame.transform, "CaseHeaderDivider");
        SetCenterRect(hDiv, 0f, 240f, 1100f, 1f);
        var hdImg = EnsureComponent<Image>(hDiv);
        hdImg.sprite = null;
        hdImg.color = new Color(0.925f, 0.918f, 0.894f, 0.110f);
        hdImg.raycastTarget = false;

        var invHeader = EnsureChildUI(caseFrame.transform, "InventoryHeaderTitle");
        SetCenterRect(invHeader, 410f, 272f, 260f, 34f);
        var ihTmp = EnsureComponent<TextMeshProUGUI>(invHeader);
        StyleTMP(ihTmp, tmpFont, tmpFont.material, "INVENTORY", 14f, Ash, TextAlignmentOptions.Right, FontStyles.Bold, 5f);

        // Tabs IN-BOUNDS
        var useWepTab = FindChild(invGo.transform, "Use Weapon");
        if (useWepTab != null)
        {
            SetCenterRect(useWepTab, -475f, 272f, 130f, 38f);
            StyleMatteActionButton(useWepTab, "WEAPONS", tmpFont, 14f);
        }
        var itemsTab = FindChild(invGo.transform, "Items Button");
        if (itemsTab != null)
        {
            SetCenterRect(itemsTab, -335f, 272f, 130f, 38f);
            StyleMatteActionButton(itemsTab, "ITEMS", tmpFont, 14f);
        }

        // weaponMenu
        var wepMenu = FindChild(invGo.transform, "weaponMenu");
        if (wepMenu != null)
        {
            wepMenu.SetActive(true);
            SetCenterRect(wepMenu, 0f, 0f, 1180f, 640f);

            string[] wepNames = {
                "knife(Button)", "Cleaver(Button)", "bat(button)",
                "Axe(button)", "Pistol(Button)", "ShotGun(Button)",
                "Molotov(Button)", "Spray(Button0"
            };
            Vector2[] wepPos = {
                new Vector2(-465f, 165f), new Vector2(-335f, 165f), new Vector2(-205f, 165f),
                new Vector2(-465f, 35f),  new Vector2(-335f, 35f),  new Vector2(-205f, 35f),
                new Vector2(-465f, -95f), new Vector2(-335f, -95f)
            };
            for (int i = 0; i < wepNames.Length; i++)
            {
                var bgSlot = EnsureChildUI(wepMenu.transform, "WeaponSlotBG_" + i);
                bgSlot.transform.SetAsFirstSibling();
                SetCenterRect(bgSlot, wepPos[i].x, wepPos[i].y, 112f, 112f);
                var bgImg = EnsureComponent<Image>(bgSlot);
                bgImg.sprite = null;
                bgImg.color = new Color(0.078f, 0.086f, 0.102f, 0.88f);
                bgImg.raycastTarget = false;

                var bGo = FindChild(wepMenu.transform, wepNames[i]);
                if (bGo != null)
                {
                    SetCenterRect(bGo, wepPos[i].x, wepPos[i].y, 100f, 100f);
                    StyleInventorySlotButton(bGo);
                }
            }

            TextMeshProUGUI wepTitleTmp, wepDescTmp, wepAmtTmp;
            StyleInventoryDetailPane(
                wepMenu.transform,
                "KnifeOverveiw", "BArr", "Title", "Discription", "amount text",
                tmpFont, "Combat Knife", "Standard survival knife. Reliable close-quarters melee.", "QTY: 1",
                out wepTitleTmp, out wepDescTmp, out wepAmtTmp
            );
            var wi = wepMenu.GetComponent<WeaponInventory>();
            if (wi != null)
            {
                wi.titleTmp = wepTitleTmp;
                wi.discriptionTmp = wepDescTmp;
                wi.amtTmp = wepAmtTmp;
                EditorUtility.SetDirty(wi);
            }

            var useBtn = FindChild(wepMenu.transform, "use button");
            if (useBtn != null)
            {
                SetCenterRect(useBtn, 135f, -168f, 150f, 38f);
                StyleMatteActionButton(useBtn, "EQUIP", tmpFont, 14f);
            }
            var combBtn = FindChild(wepMenu.transform, "Combine Button");
            if (combBtn != null)
            {
                SetCenterRect(combBtn, 305f, -168f, 150f, 38f);
                StyleMatteActionButton(combBtn, "COMBINE", tmpFont, 14f);
            }
        }

        // ItemMenu
        var itemMenu = FindChild(invGo.transform, "ItemMenu");
        if (itemMenu != null)
        {
            itemMenu.SetActive(false);
            SetCenterRect(itemMenu, 0f, 0f, 1180f, 640f);

            string[] itemNames = {
                "FlashLight(Button)", "NightVision(button)", "lighter(Button)",
                "ragButton", "HealthPackButton", "pillsButton",
                "Apple(Button)", "Water(Button)", "FlBattery(Button)",
                "NVBatteryButton", "HouseKeyButton", "CabinkeyButton"
            };
            Vector2[] itemPos = {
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
                bgImg.sprite = null;
                bgImg.color = new Color(0.078f, 0.086f, 0.102f, 0.88f);
                bgImg.raycastTarget = false;

                var bGo = FindChild(itemMenu.transform, itemNames[i]);
                if (bGo != null)
                {
                    SetCenterRect(bGo, itemPos[i].x, itemPos[i].y, 100f, 100f);
                    StyleInventorySlotButton(bGo);
                }
            }

            TextMeshProUGUI itemTitleTmp, itemDescTmp, itemAmtTmp;
            StyleInventoryDetailPane(
                itemMenu.transform,
                "KnifeOverveiwBigIcon", "BArr", "Title", "Discription", "amount text",
                tmpFont, "Flashlight", "High-lumen tactical flashlight.", "QTY: 1",
                out itemTitleTmp, out itemDescTmp, out itemAmtTmp
            );

            // Clean up any typo in ItemsInventory.titles[0] ("Flight") if present and wire TMP fields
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
                EditorUtility.SetDirty(ii);
            }

            var useBtn = FindChild(itemMenu.transform, "use button");
            if (useBtn != null)
            {
                SetCenterRect(useBtn, 135f, -168f, 150f, 38f);
                StyleMatteActionButton(useBtn, "USE", tmpFont, 14f);
            }
        }

        // Combine Pannel
        var combPanel = FindChild(invGo.transform, "Combine Pannel");
        if (combPanel != null)
        {
            combPanel.SetActive(false);
            SetCenterRect(combPanel, 280f, -248f, 440f, 88f);
            var cpImg = combPanel.GetComponent<Image>();
            if (cpImg != null) { cpImg.sprite = null; cpImg.color = new Color(0.067f, 0.075f, 0.090f, 0.941f); }

            var lc = FindChild(combPanel.transform, "LighterCombine");
            if (lc != null)
            {
                SetCenterRect(lc, -150f, 0f, 64f, 64f);
                var lcImg = lc.GetComponent<Image>();
                if (lcImg != null) { lcImg.color = Color.white; lcImg.preserveAspect = true; }
            }
            var rc = FindChild(combPanel.transform, "RagsCombine");
            if (rc != null)
            {
                SetCenterRect(rc, -60f, 0f, 64f, 64f);
                var rcImg = rc.GetComponent<Image>();
                if (rcImg != null) { rcImg.color = Color.white; rcImg.preserveAspect = true; }
            }
            var cub = FindChild(combPanel.transform, "Combine Use button");
            if (cub != null)
            {
                SetCenterRect(cub, 115f, 0f, 150f, 38f);
                StyleMatteActionButton(cub, "CRAFT & EQUIP", tmpFont, 13f);
            }
        }
    }

    private static void StyleInventoryDetailPane(
        Transform root,
        string iconName, string barName, string titleName, string descName, string amtName,
        TMP_FontAsset tmpFont, string defaultTitle, string defaultDesc, string defaultAmt,
        out TextMeshProUGUI titleTmp, out TextMeshProUGUI descTmp, out TextMeshProUGUI amtTmp)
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
            if (img != null) { img.sprite = null; img.color = new Color(0.925f, 0.918f, 0.894f, 0.145f); }
        }

        var titleGo = FindChild(root, titleName);
        if (titleGo != null)
        {
            SetCenterRect(titleGo, 215f, -34f, 310f, 36f);
            var txt = titleGo.GetComponent<Text>();
            if (txt != null) { txt.enabled = false; txt.color = Color.clear; }
        }
        var titleTmpGo = EnsureChildUI(root, "TitleTMP");
        SetCenterRect(titleTmpGo, 215f, -34f, 310f, 36f);
        titleTmp = EnsureComponent<TextMeshProUGUI>(titleTmpGo);
        StyleTMP(titleTmp, tmpFont, tmpFont.material, defaultTitle, 24f, BoneWhite, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 0f);

        var amtGo = FindChild(root, amtName);
        if (amtGo != null)
        {
            SetCenterRect(amtGo, 430f, -34f, 140f, 36f);
            var txt = amtGo.GetComponent<Text>();
            if (txt != null) { txt.enabled = false; txt.color = Color.clear; }
        }
        var amtTmpGo = EnsureChildUI(root, "AmountTMP");
        SetCenterRect(amtTmpGo, 430f, -34f, 140f, 36f);
        amtTmp = EnsureComponent<TextMeshProUGUI>(amtTmpGo);
        StyleTMP(amtTmp, tmpFont, tmpFont.material, defaultAmt, 14f, Ash, TextAlignmentOptions.MidlineRight, FontStyles.Normal, 0f);

        var descGo = FindChild(root, descName);
        if (descGo != null)
        {
            SetCenterRect(descGo, 280f, -96f, 440f, 74f);
            var txt = descGo.GetComponent<Text>();
            if (txt != null) { txt.enabled = false; txt.color = Color.clear; }
        }
        var descTmpGo = EnsureChildUI(root, "DescriptionTMP");
        SetCenterRect(descTmpGo, 280f, -96f, 440f, 74f);
        descTmp = EnsureComponent<TextMeshProUGUI>(descTmpGo);
        StyleTMP(descTmp, tmpFont, tmpFont.material, defaultDesc, 15.5f, Ash, TextAlignmentOptions.TopLeft, FontStyles.Normal, 0f);
    }

    private static void StyleInventorySlotButton(GameObject btnGo)
    {
        var btn = btnGo.GetComponent<Button>();
        if (btn != null)
        {
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = BoneWhite;
            cb.pressedColor = new Color(0.549f, 0.541f, 0.518f, 1f);
            cb.selectedColor = BoneWhite;
            btn.colors = cb;
        }
        var img = btnGo.GetComponent<Image>();
        if (img != null) img.preserveAspect = true;
    }

    private static void StyleMatteActionButton(GameObject btnGo, string label, TMP_FontAsset tmpFont, float fontSize)
    {
        StripDecorators(btnGo);
        var img = btnGo.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = null;
            img.color = Color.white;
            img.raycastTarget = true;
        }
        var btn = btnGo.GetComponent<Button>();
        if (btn != null)
        {
            var cb = btn.colors;
            cb.normalColor = BtnMatte;
            cb.highlightedColor = BtnHover;
            cb.pressedColor = BtnPress;
            cb.selectedColor = BtnHover;
            btn.colors = cb;
        }

        var legacyTxt = btnGo.GetComponentInChildren<Text>(true);
        if (legacyTxt != null)
        {
            var lblGo = legacyTxt.gameObject;
            StripDecorators(lblGo);
            UnityEngine.Object.DestroyImmediate(legacyTxt);
            var tmp = lblGo.AddComponent<TextMeshProUGUI>();
            StyleTMP(tmp, tmpFont, tmpFont.material, label, fontSize, BoneWhite, TextAlignmentOptions.Center, FontStyles.Bold, 2f);
        }
        else
        {
            var tmp = btnGo.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                StyleTMP(tmp, tmpFont, tmpFont.material, label, fontSize, BoneWhite, TextAlignmentOptions.Center, FontStyles.Bold, 2f);
            }
        }
    }

    private static void WireHorrorAudioClips(GameObject canvasGo)
    {
        var clip01 = LoadClip("01_captain_intro.wav");
        var clip02 = LoadClip("02_captain_sector1_intel.wav");
        var clip02b = LoadClip("02b_captain_club_arrived.wav");
        var clip03 = LoadClip("03_recruit_chain.wav");
        var clip03b = LoadClip("03b_captain_chain_hint.wav");
        var clip04 = LoadClip("04_recruit_chain_burned.wav");
        var clip05 = LoadClip("05_captain_day2.wav");
        var clip06 = LoadClip("06_captain_day3.wav");
        var clip07 = LoadClip("07_captain_day4.wav");
        var clip07b = LoadClip("07b_captain_factory_burned.wav");
        var clip08a = LoadClip("08a_captain_extract_now.wav");
        var clip08 = LoadClip("08_captain_victory.wav");
        var clip09 = LoadClip("09_morning_warning_siren.wav");
        var clip10 = LoadClip("10_chain_burn_whoosh.wav");
        var clip11 = LoadClip("11_radio_click_in.wav");
        var clip12 = LoadClip("12_radio_click_out.wav");

        var dsm = UnityEngine.Object.FindAnyObjectByType<DaySurvivalManager>(FindObjectsInactive.Include);
        if (dsm != null)
        {
            dsm.morningSirenClip = clip09;
            dsm.captainSector1IntelClip = clip02;
            dsm.captainChainHintClip = clip03b;
            dsm.captainExtractNowClip = clip08a;
            dsm.victoryClip = clip08;
            dsm.radioClickInClip = clip11;
            dsm.radioClickOutClip = clip12;
            if (dsm.checkpoints != null && dsm.checkpoints.Length >= 4)
            {
                if (dsm.checkpoints[0] != null) dsm.checkpoints[0].voiceClip = clip01;
                if (dsm.checkpoints[1] != null) dsm.checkpoints[1].voiceClip = clip05;
                if (dsm.checkpoints[2] != null) dsm.checkpoints[2].voiceClip = clip06;
                if (dsm.checkpoints[3] != null) dsm.checkpoints[3].voiceClip = clip07;
            }
            EditorUtility.SetDirty(dsm);
        }

        var clubs = UnityEngine.Object.FindObjectsByType<ClubRoomTrigger>(FindObjectsInactive.Include);
        for (int i = 0; i < clubs.Length; i++)
        {
            clubs[i].clubRadioClip = clip02b;
            EditorUtility.SetDirty(clubs[i]);
        }

        var chains = UnityEngine.Object.FindObjectsByType<ZombieChainBlockade>(FindObjectsInactive.Include);
        for (int i = 0; i < chains.Length; i++)
        {
            chains[i].dialogueVoice = clip03;
            chains[i].chainHintVoice = clip03b;
            chains[i].burnedVoice = clip04;
            chains[i].burnWhooshClip = clip10;
            EditorUtility.SetDirty(chains[i]);
        }

        var burnables = UnityEngine.Object.FindObjectsByType<BurnableObjective>(FindObjectsInactive.Include);
        for (int i = 0; i < burnables.Length; i++)
        {
            burnables[i].captainBurnedClip = clip07b;
            burnables[i].ignitionClip = clip10;
            EditorUtility.SetDirty(burnables[i]);
        }
    }

    private static AudioClip LoadClip(string fileName)
    {
        string path = "Assets/Audio/Dialogue/" + fileName;
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning("[HorrorUIOverhaul] Missing AudioClip at " + path);
        return clip;
    }

    private static void RecolorLayer10Markers()
    {
        var allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        for (int i = 0; i < allTransforms.Length; i++)
        {
            var go = allTransforms[i].gameObject;
            if (go.layer != 10) continue;

            bool isPlayer = go.name.IndexOf("player", StringComparison.OrdinalIgnoreCase) >= 0
                || go.name.IndexOf("arrow", StringComparison.OrdinalIgnoreCase) >= 0;
            Color targetCol = isPlayer ? BoneWhite : SoftBone;

            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = targetCol;
                EditorUtility.SetDirty(sr);
            }

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mr.sharedMaterial != null)
            {
                Color c = mr.sharedMaterial.HasProperty("_Color") ? mr.sharedMaterial.color : Color.white;
                // Only recolor saturated cyan/green/yellow marker materials
                if (c.g > c.r + 0.15f || c.b > c.r + 0.15f || (c.r > 0.7f && c.g > 0.7f && c.b < 0.4f))
                {
                    if (!AssetDatabase.IsValidFolder("Assets/UI"))
                        AssetDatabase.CreateFolder("Assets", "UI");
                    if (!AssetDatabase.IsValidFolder("Assets/UI/Materials"))
                        AssetDatabase.CreateFolder("Assets/UI", "Materials");
                    string safeName = "MinimapMarker_" + (isPlayer ? "Bone" : "SoftBone");
                    string matPath = "Assets/UI/Materials/" + safeName + ".mat";
                    Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (m == null)
                    {
                        m = new Material(mr.sharedMaterial);
                        AssetDatabase.CreateAsset(m, matPath);
                    }
                    if (m.HasProperty("_Color")) m.color = targetCol;
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", targetCol * 0.4f);
                    EditorUtility.SetDirty(m);
                    mr.sharedMaterial = m;
                    EditorUtility.SetDirty(mr);
                }
            }
        }
    }

    // -------------------------------------------------------------------------
    // HELPERS
    // -------------------------------------------------------------------------
    private static void StyleStatusRow(GameObject rowGo, float yOffset, string label, string valText, Color fillColor, TMP_FontAsset tmpFont, Material shadowMat)
    {
        if (rowGo == null) return;
        SetTopStretchRect(rowGo, 0f, yOffset, 0f, 34f);

        var lbl = FindChild(rowGo.transform, "Label");
        if (lbl != null)
        {
            var rt = lbl.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, 0f);
            rt.sizeDelta = new Vector2(140f, 20f);
            var tmp = lbl.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, tmpFont, shadowMat, label, 12.5f, Ash, TextAlignmentOptions.TopLeft, FontStyles.Normal, 2f);
        }

        var val = FindChild(rowGo.transform, "Value");
        if (val != null)
        {
            var rt = val.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(0f, 0f);
            rt.sizeDelta = new Vector2(90f, 20f);
            var tmp = val.GetComponent<TextMeshProUGUI>();
            if (tmp != null) StyleTMP(tmp, tmpFont, shadowMat, valText, 14f, BoneWhite, TextAlignmentOptions.Right, FontStyles.Bold, 0f);
        }

        var track = FindChild(rowGo.transform, "Track");
        if (track != null)
        {
            SetTopStretchRect(track, 0f, -22f, 0f, 4f);
            var tImg = track.GetComponent<Image>();
            if (tImg != null) { tImg.sprite = null; tImg.color = new Color(0.031f, 0.035f, 0.043f, 0.533f); tImg.raycastTarget = false; } // #08090B88

            var fill = FindChild(track.transform, "Fill");
            if (fill != null)
            {
                var fRt = fill.GetComponent<RectTransform>();
                fRt.anchorMin = Vector2.zero;
                fRt.anchorMax = Vector2.one;
                fRt.pivot = new Vector2(0f, 0.5f);
                fRt.anchoredPosition = Vector2.zero;
                fRt.sizeDelta = Vector2.zero;
                var fImg = fill.GetComponent<Image>();
                if (fImg != null)
                {
                    fImg.color = fillColor;
                    fImg.fillAmount = valText == "0%" ? 0f : 1f;
                    fImg.raycastTarget = false;
                }
            }
        }
    }

    private static void StyleFramelessMenuButton(GameObject btnGo, string text, TMP_FontAsset tmpFont, Material mat, float fontSize, float charSpacing, TextAlignmentOptions align)
    {
        StripDecorators(btnGo);
        var img = btnGo.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = null;
            img.color = Color.white;
            img.raycastTarget = true;
        }
        var btn = btnGo.GetComponent<Button>();
        var childTmp = btnGo.GetComponentInChildren<TextMeshProUGUI>(true);
        if (btn != null)
        {
            // Target child text graphic so hovering highlights text instead of showing a box!
            if (img != null) img.color = new Color(1f, 1f, 1f, 0.004f); // invisible raycast hit area
            if (childTmp != null) btn.targetGraphic = childTmp;
            var cb = btn.colors;
            cb.normalColor = new Color(0.722f, 0.710f, 0.678f, 1f); // #B8B5AD
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.549f, 0.541f, 0.518f, 1f); // #8C8A84
            cb.selectedColor = Color.white;
            btn.colors = cb;
        }

        if (childTmp != null)
        {
            var rt = childTmp.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            StyleTMP(childTmp, tmpFont, mat, text, fontSize, BoneWhite, align, FontStyles.Bold, charSpacing);
        }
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
        for (int i = 0; i < shadows.Length; i++)
        {
            UnityEngine.Object.DestroyImmediate(shadows[i]);
        }
        var outlines = go.GetComponents<Outline>();
        for (int i = 0; i < outlines.Length; i++)
        {
            UnityEngine.Object.DestroyImmediate(outlines[i]);
        }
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
