using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class HeadlessUICapture
{
    private const int Width = 1920;
    private const int Height = 1080;

    private static string ProjectRoot
    {
        get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); }
    }

    private struct CanvasBackup
    {
        public Canvas canvas;
        public RenderMode mode;
        public Camera worldCamera;
        public float planeDistance;
    }

    [MenuItem("Tools/QA/Capture All Before (Headless)")]
    public static void CaptureAllBefore()
    {
        try
        {
            var auditSb = new StringBuilder();
            auditSb.AppendLine("=== UI HIERARCHY AUDIT (" + DateTime.UtcNow.ToString("u") + ") ===");
            auditSb.AppendLine();

            // 1. MainMenu.unity
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            DumpSceneUI("Assets/Scenes/MainMenu.unity", auditSb);
            CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Before_MainMenu.png"));

            var loadingGo = FindInSceneByName("LoadingScreen");
            if (loadingGo != null)
            {
                bool prev = loadingGo.activeSelf;
                loadingGo.SetActive(true);
                CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Before_MainMenu_Loading.png"));
                loadingGo.SetActive(prev);
            }
            else
            {
                Debug.LogWarning("[HeadlessUICapture] LoadingScreen not found in MainMenu.unity");
            }

            // 2. EndScreen.unity
            EditorSceneManager.OpenScene("Assets/Scenes/EndScreen.unity", OpenSceneMode.Single);
            DumpSceneUI("Assets/Scenes/EndScreen.unity", auditSb);
            var endStats = FindInSceneByName("StatsSummaryText");
            if (endStats != null)
            {
                var tmp = endStats.GetComponent<TextMeshProUGUI>();
                if (tmp != null && string.IsNullOrEmpty(tmp.text))
                {
                    tmp.text = ScoreManager.BuildSummaryText(false) + "\n\n<size=15><color=#9CA3AF>PRESS ANY KEY OR CLICK TO CONTINUE</color></size>";
                }
            }
            CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Before_EndScreen.png"));

            // 3. HorrorScene.unity
            EditorSceneManager.OpenScene("Assets/Scenes/HorrorScene.unity", OpenSceneMode.Single);
            DumpSceneUI("Assets/Scenes/HorrorScene.unity", auditSb);

            // 3a. HUD
            CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Before_Horror_HUD.png"));

            var mainCanvasGo = FindInSceneByName("Canvas");
            if (mainCanvasGo != null)
            {
                var invGo = FindChildRecursive(mainCanvasGo.transform, "InventoryMenu");
                var weaponGo = invGo != null ? FindChildRecursive(invGo.transform, "weaponMenu") : null;
                var itemGo = invGo != null ? FindChildRecursive(invGo.transform, "ItemMenu") : null;
                var combineGo = invGo != null ? FindChildRecursive(invGo.transform, "Combine Pannel") : null;

                // 3b. Inventory Weapons
                if (invGo != null)
                {
                    bool prevInv = invGo.activeSelf;
                    bool prevW = weaponGo != null && weaponGo.activeSelf;
                    bool prevI = itemGo != null && itemGo.activeSelf;
                    bool prevC = combineGo != null && combineGo.activeSelf;

                    invGo.SetActive(true);
                    if (weaponGo != null) weaponGo.SetActive(true);
                    if (itemGo != null) itemGo.SetActive(false);
                    if (combineGo != null) combineGo.SetActive(false);
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Before_Horror_Inventory_Weapons.png"));

                    // 3c. Inventory Items
                    if (weaponGo != null) weaponGo.SetActive(false);
                    if (itemGo != null) itemGo.SetActive(true);
                    if (combineGo != null) combineGo.SetActive(false);
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Before_Horror_Inventory_Items.png"));

                    if (weaponGo != null) weaponGo.SetActive(prevW);
                    if (itemGo != null) itemGo.SetActive(prevI);
                    if (combineGo != null) combineGo.SetActive(prevC);
                    invGo.SetActive(prevInv);
                }

                // 3d. Pause (Resumemenu)
                var pauseGo = FindInSceneByName("Resumemenu");
                if (pauseGo != null)
                {
                    bool prevPause = pauseGo.activeSelf;
                    pauseGo.SetActive(true);
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Before_Horror_Pause.png"));
                    pauseGo.SetActive(prevPause);
                }

                // 3e. Field Log (MissionOverlayPanel)
                var missionGo = FindChildRecursive(mainCanvasGo.transform, "MissionOverlayPanel");
                if (missionGo != null)
                {
                    bool prevM = missionGo.activeSelf;
                    missionGo.SetActive(true);
                    var mm = mainCanvasGo.GetComponent<MissionManager>();
                    if (mm != null)
                    {
                        var initM = typeof(MissionManager).GetMethod("InitializeDefaultMissions", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                        var updM = typeof(MissionManager).GetMethod("UpdateOverlayUI", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                        if (initM != null) initM.Invoke(mm, null);
                        if (updM != null) updM.Invoke(mm, null);
                    }
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Before_Horror_FieldLog.png"));
                    missionGo.SetActive(prevM);
                }

                // 3f. YouWon
                var youWonGo = FindChildRecursive(mainCanvasGo.transform, "YouWon");
                if (youWonGo != null)
                {
                    bool prevYw = youWonGo.activeSelf;
                    youWonGo.SetActive(true);
                    var sumGo = FindChildRecursive(youWonGo.transform, "SummaryStatsText");
                    if (sumGo != null)
                    {
                        var sumTmp = sumGo.GetComponent<TextMeshProUGUI>();
                        if (sumTmp != null && string.IsNullOrEmpty(sumTmp.text))
                        {
                            sumTmp.text = ScoreManager.BuildSummaryText(true) + "\n\n<size=14><color=#9CA3AF>PRESS ANY KEY TO RETURN TO MAIN MENU</color></size>";
                        }
                    }
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Before_Horror_YouWon.png"));
                    youWonGo.SetActive(prevYw);
                }
            }

            string toolsDir = Path.Combine(ProjectRoot, "Tools");
            if (!Directory.Exists(toolsDir)) Directory.CreateDirectory(toolsDir);
            string auditPath = Path.Combine(toolsDir, "ui_audit.txt");
            File.WriteAllText(auditPath, auditSb.ToString(), Encoding.UTF8);
            Debug.Log("[HeadlessUICapture] Audit written to " + auditPath + " and all QA_Before_*.png captured.");
        }
        catch (Exception ex)
        {
            Debug.LogError("[HeadlessUICapture] Failed: " + ex);
            throw;
        }
    }

    [MenuItem("Tools/QA/Capture All After (Headless)")]
    public static void CaptureAllAfter()
    {
        try
        {
            var auditSb = new StringBuilder();
            auditSb.AppendLine("=== UI HIERARCHY AUDIT AFTER OVERHAUL (" + DateTime.UtcNow.ToString("u") + ") ===");
            auditSb.AppendLine();

            // 1. MainMenu.unity
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            DumpSceneUI("Assets/Scenes/MainMenu.unity", auditSb);
            VerifySceneIntegrity("Assets/Scenes/MainMenu.unity", auditSb);
            CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_MainMenu.png"));

            var loadSceneComp = UnityEngine.Object.FindAnyObjectByType<LoadScene>(FindObjectsInactive.Include);
            if (loadSceneComp != null && loadSceneComp.settingsPanel != null)
            {
                loadSceneComp.settingsPanel.Open();
                CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_MainMenu_Settings.png"));
                loadSceneComp.settingsPanel.Close();
            }

            var loadingGo = FindInSceneByName("LoadingScreen");
            if (loadingGo != null)
            {
                bool prev = loadingGo.activeSelf;
                loadingGo.SetActive(true);
                CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_MainMenu_Loading.png"));
                loadingGo.SetActive(prev);
            }

            // 2. EndScreen.unity
            EditorSceneManager.OpenScene("Assets/Scenes/EndScreen.unity", OpenSceneMode.Single);
            DumpSceneUI("Assets/Scenes/EndScreen.unity", auditSb);
            VerifySceneIntegrity("Assets/Scenes/EndScreen.unity", auditSb);
            var endStats = FindInSceneByName("StatsSummaryText");
            if (endStats != null)
            {
                var tmp = endStats.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = ScoreManager.BuildSummaryText(false);
                }
            }
            CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_EndScreen.png"));

            // 3. HorrorScene.unity
            EditorSceneManager.OpenScene("Assets/Scenes/HorrorScene.unity", OpenSceneMode.Single);
            DumpSceneUI("Assets/Scenes/HorrorScene.unity", auditSb);
            VerifySceneIntegrity("Assets/Scenes/HorrorScene.unity", auditSb);
            VerifyHorrorSceneBindings(auditSb);

            // 3a. Clean Gameplay HUD + MultiRes checks
            CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_HUD.png"));
            CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_MultiRes_1280x720_HUD.png"), 1280, 720);
            CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_MultiRes_2560x1080_HUD.png"), 2560, 1080);

            var mainCanvasGo = FindInSceneByName("Canvas");
            if (mainCanvasGo != null)
            {
                // 3a-ii. HUD Critical/Exhausted/Infected States
                var mainGui = mainCanvasGo.GetComponent<MainGui>();
                if (mainGui != null)
                {
                    int prevHp = SaveScript.health;
                    float prevStam = SaveScript.stamina;
                    float prevFpsStam = FirstPersonController.FpsStamina;
                    bool prevExh = SaveScript.IsSprintExhausted;
                    float prevInf = SaveScript.infection;

                    SaveScript.health = 24;
                    SaveScript.stamina = 15f;
                    FirstPersonController.FpsStamina = 15f;
                    SaveScript.IsSprintExhausted = true;
                    SaveScript.infection = 65f;

                    SetPrivateField(mainGui, "currentHealthFill", 0.24f);
                    SetPrivateField(mainGui, "currentStaminaFill", 0.15f);
                    SetPrivateField(mainGui, "currentInfectionFill", 0.65f);
                    InvokePrivateMethod(mainGui, "Update");

                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_HUD_States.png"));

                    SaveScript.health = prevHp;
                    SaveScript.stamina = prevStam;
                    FirstPersonController.FpsStamina = prevFpsStam;
                    SaveScript.IsSprintExhausted = prevExh;
                    SaveScript.infection = prevInf;
                    SetPrivateField(mainGui, "currentHealthFill", Mathf.Clamp01(prevHp / 100f));
                    SetPrivateField(mainGui, "currentStaminaFill", Mathf.Clamp01(prevStam / 100f));
                    SetPrivateField(mainGui, "currentInfectionFill", Mathf.Clamp01(prevInf / 100f));
                    SetPrivateField(mainGui, "lastHealthInt", -1);
                    SetPrivateField(mainGui, "lastStaminaInt", -1);
                    SetPrivateField(mainGui, "lastInfectionInt", -1);
                    SetPrivateField(mainGui, "lastStatusWord", null);
                    SetPrivateField(mainGui, "lastExhausted", null);
                    InvokePrivateMethod(mainGui, "Update");
                }

                // 3b. CaptionPanel + RadioIndicator + CAPTAIN · RADIO
                var capGo = FindChildRecursive(mainCanvasGo.transform, "CaptionPanel");
                if (capGo != null)
                {
                    bool prevCap = capGo.activeSelf;
                    capGo.SetActive(true);
                    var cg = capGo.GetComponent<CanvasGroup>();
                    float prevAlpha = cg != null ? cg.alpha : 1f;
                    if (cg != null) cg.alpha = 1f;

                    var radInd = FindChildRecursive(capGo.transform, "RadioIndicator");
                    bool prevRad = radInd != null && radInd.activeSelf;
                    if (radInd != null) radInd.SetActive(true);
                    var dsm = UnityEngine.Object.FindAnyObjectByType<DaySurvivalManager>(FindObjectsInactive.Include);
                    if (dsm != null && dsm.radioSignalBars != null)
                    {
                        float[] sampleAlphas = { 0.90f, 0.55f, 0.78f };
                        for (int b = 0; b < dsm.radioSignalBars.Length; b++)
                        {
                            if (dsm.radioSignalBars[b] == null) continue;
                            Color bc = dsm.radioSignalBars[b].color;
                            bc.a = sampleAlphas[b % sampleAlphas.Length];
                            dsm.radioSignalBars[b].color = bc;
                        }
                    }

                    var spkGo = FindChildRecursive(capGo.transform, "SpeakerText");
                    var bodyGo = FindChildRecursive(capGo.transform, "CaptionBodyText");
                    if (spkGo != null && spkGo.GetComponent<TextMeshProUGUI>() != null)
                        spkGo.GetComponent<TextMeshProUGUI>().text = "CAPTAIN  \u00b7  RADIO";
                    if (bodyGo != null && bodyGo.GetComponent<TextMeshProUGUI>() != null)
                    {
                        var bTmp = bodyGo.GetComponent<TextMeshProUGUI>();
                        bTmp.text = "Listen up. No firearms remain in Sector 1 \u2014 check the Police Armory for melee gear and The Rusty Club for Molotov supplies.";
                        bTmp.maxVisibleCharacters = 9999;
                    }

                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_Caption_Radio.png"));

                    if (radInd != null) radInd.SetActive(prevRad);
                    if (cg != null) cg.alpha = prevAlpha;
                    capGo.SetActive(prevCap);
                }

                // 3b-ii. Pickup Prompt Interact Strip
                var pickupGo = FindChildRecursive(mainCanvasGo.transform, "PickupPannel");
                if (pickupGo != null)
                {
                    bool prevPick = pickupGo.activeSelf;
                    pickupGo.SetActive(true);
                    var ps = UnityEngine.Object.FindAnyObjectByType<PickupScript>(FindObjectsInactive.Include);
                    if (ps != null)
                    {
                        if (ps.mainImage != null && ps.weaponSprite != null && ps.weaponSprite.Length > 1 && ps.weaponSprite[1] != null)
                            ps.mainImage.sprite = ps.weaponSprite[1];
                        if (ps.mainTitleTmp != null) ps.mainTitleTmp.text = "Combat Cleaver";
                        if (ps.actionTmp != null) ps.actionTmp.text = "[E] PICK UP";
                    }
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_Pickup_Prompt.png"));
                    pickupGo.SetActive(prevPick);
                }

                // 3c. MissionBanner frameless strip
                var mBan = FindChildRecursive(mainCanvasGo.transform, "MissionBanner");
                if (mBan != null)
                {
                    bool prevMB = mBan.activeSelf;
                    mBan.SetActive(true);
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_Mission_Banner.png"));
                    mBan.SetActive(prevMB);
                }

                // 3d. MorningWarningBanner frameless strip
                var wBan = FindChildRecursive(mainCanvasGo.transform, "MorningWarningBanner");
                if (wBan != null)
                {
                    bool prevWB = wBan.activeSelf;
                    wBan.SetActive(true);
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_Warning_Banner.png"));
                    wBan.SetActive(prevWB);
                }

                // 3e. Field Log (MissionOverlayPanel)
                var missionGo = FindChildRecursive(mainCanvasGo.transform, "MissionOverlayPanel");
                if (missionGo != null)
                {
                    bool prevM = missionGo.activeSelf;
                    missionGo.SetActive(true);
                    var mm = mainCanvasGo.GetComponent<MissionManager>();
                    if (mm != null)
                    {
                        var initM = typeof(MissionManager).GetMethod("InitializeDefaultMissions", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                        var updM = typeof(MissionManager).GetMethod("UpdateOverlayUI", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                        if (initM != null) initM.Invoke(mm, null);
                        if (updM != null) updM.Invoke(mm, null);
                    }
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_FieldLog.png"));
                    missionGo.SetActive(prevM);
                }

                // 3f. Inventory Weapons & Items
                var invGo = FindChildRecursive(mainCanvasGo.transform, "InventoryMenu");
                var weaponGo = invGo != null ? FindChildRecursive(invGo.transform, "weaponMenu") : null;
                var itemGo = invGo != null ? FindChildRecursive(invGo.transform, "ItemMenu") : null;
                var combineGo = invGo != null ? FindChildRecursive(invGo.transform, "Combine Pannel") : null;
                if (invGo != null)
                {
                    bool prevInv = invGo.activeSelf;
                    bool prevW = weaponGo != null && weaponGo.activeSelf;
                    bool prevI = itemGo != null && itemGo.activeSelf;
                    bool prevC = combineGo != null && combineGo.activeSelf;

                    invGo.SetActive(true);
                    if (weaponGo != null) weaponGo.SetActive(true);
                    if (itemGo != null) itemGo.SetActive(false);
                    if (combineGo != null) combineGo.SetActive(false);
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_Inventory_Weapons.png"));

                    if (weaponGo != null) weaponGo.SetActive(false);
                    if (itemGo != null) itemGo.SetActive(true);
                    if (combineGo != null) combineGo.SetActive(false);
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_Inventory_Items.png"));

                    // 3f-iii. Inventory Combine View
                    if (weaponGo != null) weaponGo.SetActive(true);
                    if (itemGo != null) itemGo.SetActive(false);
                    if (combineGo != null) combineGo.SetActive(true);
                    var wi = weaponGo != null ? weaponGo.GetComponent<WeaponInventory>() : null;
                    int prevBottleAmt = SaveScript.weaponAmount[7];
                    if (wi != null)
                    {
                        SaveScript.weaponAmount[7] = 1;
                        wi.ChooseWeapon(7);
                        if (wi.bigIcon != null && wi.iconOverview != null && wi.iconOverview.Length > 7)
                            wi.bigIcon.sprite = wi.iconOverview[7];
                        if (wi.titleTmp != null) wi.titleTmp.text = "Alcohol Bottle";
                        if (wi.discriptionTmp != null) wi.discriptionTmp.text = "Combine with Rag & Lighter to craft a Molotov Cocktail.";
                        if (wi.amtTmp != null) wi.amtTmp.text = "QTY: 1";
                        if (wi.equippedBadgeTmp != null) wi.equippedBadgeTmp.text = "";
                    }
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_Inventory_Combine.png"));
                    SaveScript.weaponAmount[7] = prevBottleAmt;
                    if (wi != null) wi.ChooseWeapon(0);

                    if (weaponGo != null) weaponGo.SetActive(prevW);
                    if (itemGo != null) itemGo.SetActive(prevI);
                    if (combineGo != null) combineGo.SetActive(prevC);
                    invGo.SetActive(prevInv);
                }

                // 3g. Pause (Resumemenu) & Pause Settings
                var pauseGo = FindInSceneByName("Resumemenu");
                if (pauseGo != null)
                {
                    bool prevPause = pauseGo.activeSelf;
                    pauseGo.SetActive(true);
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_Pause.png"));

                    var resumeComp = UnityEngine.Object.FindAnyObjectByType<ResumeMenu>(FindObjectsInactive.Include);
                    if (resumeComp != null && resumeComp.settingsPanel != null)
                    {
                        resumeComp.settingsPanel.Open();
                        CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_Pause_Settings.png"));
                        resumeComp.settingsPanel.Close();
                    }

                    pauseGo.SetActive(prevPause);
                }

                // 3h. YouWon
                var youWonGo = FindChildRecursive(mainCanvasGo.transform, "YouWon");
                if (youWonGo != null)
                {
                    bool prevYw = youWonGo.activeSelf;
                    youWonGo.SetActive(true);
                    var sumGo = FindChildRecursive(youWonGo.transform, "SummaryStatsText");
                    if (sumGo != null)
                    {
                        var sumTmp = sumGo.GetComponent<TextMeshProUGUI>();
                        if (sumTmp != null)
                        {
                            sumTmp.text = ScoreManager.BuildSummaryText(true);
                        }
                    }
                    CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_After_Horror_YouWon.png"));
                    youWonGo.SetActive(prevYw);
                }
            }

            string toolsDir = Path.Combine(ProjectRoot, "Tools");
            if (!Directory.Exists(toolsDir)) Directory.CreateDirectory(toolsDir);
            string auditPath = Path.Combine(toolsDir, "ui_audit_after.txt");
            File.WriteAllText(auditPath, auditSb.ToString(), Encoding.UTF8);
            Debug.Log("[HeadlessUICapture] After-audit written to " + auditPath + " and all QA_After_* & QA_MultiRes_* captures saved.");
        }
        catch (Exception ex)
        {
            Debug.LogError("[HeadlessUICapture] CaptureAllAfter Failed: " + ex);
            throw;
        }
    }

    [MenuItem("Tools/QA/Verify Post-Reorg (Headless)")]
    public static void VerifyPostReorg()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== POST-REORG VERIFICATION (" + DateTime.UtcNow.ToString("u") + ") ===");

        // 1. Check build settings
        var buildScenes = EditorBuildSettings.scenes;
        sb.AppendLine("BuildScenesCount=" + buildScenes.Length);
        bool buildOk = buildScenes.Length == 3
            && buildScenes[0].enabled && buildScenes[0].path == "Assets/Scenes/MainMenu.unity"
            && buildScenes[1].enabled && buildScenes[1].path == "Assets/Scenes/HorrorScene.unity"
            && buildScenes[2].enabled && buildScenes[2].path == "Assets/Scenes/EndScreen.unity";
        foreach (var bs in buildScenes)
        {
            sb.AppendLine("  BuildScene: enabled=" + bs.enabled + " path=" + bs.path + " exists=" + File.Exists(bs.path));
        }

        // 2. Check moved UI assets load cleanly
        var matOk = AssetDatabase.LoadAssetAtPath<Material>("Assets/UI/Materials/UI_Clean_TMP.mat") != null;
        var arrowOk = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/TacticalPlayerArrow.png") != null;
        var gradOk = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/MenuLeftGradient.png") != null;
        var rtOk = AssetDatabase.LoadAssetAtPath<RenderTexture>("Assets/UI/Minimap/MinimapRT.renderTexture") != null;
        sb.AppendLine("MovedAssets: UI_Clean_TMP=" + matOk + ", TacticalPlayerArrow=" + arrowOk + ", MenuLeftGradient=" + gradOk + ", MinimapRT=" + rtOk);

        // 3. Check each active scene & capture 3 sanity renders
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        VerifySceneIntegrity("Assets/Scenes/MainMenu.unity", sb);
        CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Reorg_MainMenu.png"));

        EditorSceneManager.OpenScene("Assets/Scenes/HorrorScene.unity", OpenSceneMode.Single);
        VerifySceneIntegrity("Assets/Scenes/HorrorScene.unity", sb);
        VerifyHorrorSceneBindings(sb);
        CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Reorg_HorrorHUD.png"));

        EditorSceneManager.OpenScene("Assets/Scenes/EndScreen.unity", OpenSceneMode.Single);
        VerifySceneIntegrity("Assets/Scenes/EndScreen.unity", sb);
        CaptureCameraWithUI(Path.Combine(ProjectRoot, "QA_Reorg_EndScreen.png"));

        Debug.Log(sb.ToString());

        if (!buildOk || !matOk || !arrowOk || !gradOk || !rtOk)
        {
            Debug.LogError("[VerifyPostReorg] Asset/Build verification failed!");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    private static void VerifySceneIntegrity(string scenePath, StringBuilder sb)
    {
        int missingScripts = 0;
        int badScalers = 0;
        int antonCount = 0;
        int offPaletteCount = 0;

        var allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        for (int i = 0; i < allTransforms.Length; i++)
        {
            var go = allTransforms[i].gameObject;
            var comps = go.GetComponents<Component>();
            for (int c = 0; c < comps.Length; c++)
            {
                if (comps[c] == null)
                {
                    missingScripts++;
                    sb.AppendLine("[INTEGRITY FAIL] Missing script on " + go.name + " in " + scenePath);
                }
            }
        }

        var scalers = UnityEngine.Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include);
        for (int i = 0; i < scalers.Length; i++)
        {
            var cs = scalers[i];
            if (cs.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                Mathf.Abs(cs.referenceResolution.x - 1920f) > 0.1f ||
                Mathf.Abs(cs.referenceResolution.y - 1080f) > 0.1f)
            {
                badScalers++;
                sb.AppendLine("[INTEGRITY FAIL] Bad CanvasScaler on " + cs.gameObject.name + ": " + cs.referenceResolution);
            }
        }

        var tmps = UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Exclude);
        for (int i = 0; i < tmps.Length; i++)
        {
            var t = tmps[i];
            if (t.font != null && t.font.name.IndexOf("Anton", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                antonCount++;
                sb.AppendLine("[INTEGRITY FAIL] Active Anton SDF on " + t.gameObject.name);
            }
            if (IsBrightOffPalette(t.color))
            {
                offPaletteCount++;
                sb.AppendLine("[INTEGRITY WARN] Bright off-palette TMP color on " + t.gameObject.name + ": #" + ColorUtility.ToHtmlStringRGBA(t.color));
            }
        }

        var texts = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude);
        for (int i = 0; i < texts.Length; i++)
        {
            var t = texts[i];
            if (IsBrightOffPalette(t.color))
            {
                offPaletteCount++;
                sb.AppendLine("[INTEGRITY WARN] Bright off-palette Text color on " + t.gameObject.name + ": #" + ColorUtility.ToHtmlStringRGBA(t.color));
            }
        }

        sb.AppendLine("[INTEGRITY] " + scenePath + " -> missingScripts=" + missingScripts
            + ", badScalers=" + badScalers
            + ", activeAnton=" + antonCount
            + ", activeOffPalette=" + offPaletteCount);
    }

    private static bool IsBrightOffPalette(Color c)
    {
        if (c.a < 0.05f) return false;
        float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        float min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
        float sat = max > 0.001f ? (max - min) / max : 0f;
        // Bone-white/ash has saturation <= 0.12; flag any vivid saturated color > 0.25
        return sat > 0.25f;
    }

    private static void VerifyHorrorSceneBindings(StringBuilder sb)
    {
        sb.AppendLine("=== BINDING & QUALITY VERIFICATION ===");
        var dsm = UnityEngine.Object.FindAnyObjectByType<DaySurvivalManager>(FindObjectsInactive.Include);
        if (dsm != null)
        {
            sb.AppendLine("DaySurvivalManager(" + dsm.gameObject.name + "): siren=" + (dsm.morningSirenClip != null)
                + ", intel=" + (dsm.captainSector1IntelClip != null)
                + ", hint=" + (dsm.captainChainHintClip != null)
                + ", extract=" + (dsm.captainExtractNowClip != null)
                + ", victory=" + (dsm.victoryClip != null)
                + ", clickIn=" + (dsm.radioClickInClip != null)
                + ", clickOut=" + (dsm.radioClickOutClip != null)
                + ", radioInd=" + (dsm.radioIndicatorObject != null)
                + ", cp0=" + (dsm.checkpoints[0].voiceClip != null)
                + ", cp1=" + (dsm.checkpoints[1].voiceClip != null)
                + ", cp2=" + (dsm.checkpoints[2].voiceClip != null)
                + ", cp3=" + (dsm.checkpoints[3].voiceClip != null));
        }
        else
        {
            sb.AppendLine("DaySurvivalManager: NOT FOUND");
        }
        var club = UnityEngine.Object.FindAnyObjectByType<ClubRoomTrigger>(FindObjectsInactive.Include);
        if (club != null) sb.AppendLine("ClubRoomTrigger.clubRadioClip=" + (club.clubRadioClip != null));
        var chain = UnityEngine.Object.FindAnyObjectByType<ZombieChainBlockade>(FindObjectsInactive.Include);
        if (chain != null) sb.AppendLine("ZombieChainBlockade: voice=" + (chain.dialogueVoice != null) + ", hint=" + (chain.chainHintVoice != null) + ", burned=" + (chain.burnedVoice != null) + ", whoosh=" + (chain.burnWhooshClip != null));
        var burn = UnityEngine.Object.FindAnyObjectByType<BurnableObjective>(FindObjectsInactive.Include);
        if (burn != null) sb.AppendLine("BurnableObjective: burnedClip=" + (burn.captainBurnedClip != null) + ", ignition=" + (burn.ignitionClip != null));
        sb.AppendLine();
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        if (target == null) return;
        var fi = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        if (fi != null) fi.SetValue(target, value);
    }

    private static void InvokePrivateMethod(object target, string methodName)
    {
        if (target == null) return;
        var mi = target.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        if (mi != null) mi.Invoke(target, null);
    }

    private static void CaptureCameraWithUI(string outputPath, int width = Width, int height = Height)
    {
        Camera cam = Camera.main;
        bool createdTempCam = false;
        if (cam == null)
        {
            var cams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
            if (cams.Length > 0)
            {
                cam = cams[0];
            }
            else
            {
                var camGo = new GameObject("__TempCaptureCam");
                cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.03f, 0.03f, 0.04f, 1f);
                cam.orthographic = false;
                cam.fieldOfView = 60f;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 1000f;
                cam.cullingMask = ~0;
                createdTempCam = true;
            }
        }

        // Dedicated overlay camera placed far away from 3D geometry so ScreenSpaceOverlay UI
        // renders cleanly at target resolution without 3D clipping or main-camera PostProcessing tint.
        var uiCamGo = new GameObject("__TempUICaptureCam");
        uiCamGo.transform.position = new Vector3(0f, -50000f, 0f);
        uiCamGo.transform.rotation = Quaternion.identity;
        var uiCam = uiCamGo.AddComponent<Camera>();
        uiCam.clearFlags = CameraClearFlags.Depth;
        uiCam.orthographic = true;
        uiCam.orthographicSize = 5f;
        uiCam.nearClipPlane = 0.1f;
        uiCam.farClipPlane = 10f;
        uiCam.cullingMask = ~0;

        var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
        var backups = new List<CanvasBackup>();
        for (int i = 0; i < canvases.Length; i++)
        {
            var c = canvases[i];
            if (c.isRootCanvas && (c.renderMode == RenderMode.ScreenSpaceOverlay || c.renderMode == RenderMode.ScreenSpaceCamera))
            {
                backups.Add(new CanvasBackup
                {
                    canvas = c,
                    mode = c.renderMode,
                    worldCamera = c.worldCamera,
                    planeDistance = c.planeDistance
                });
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = uiCam;
                c.planeDistance = 1f;
            }
        }

        RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        Texture2D tex = null;
        try
        {
            cam.targetTexture = rt;
            cam.aspect = (float)width / height;
            cam.Render();

            uiCam.targetTexture = rt;
            uiCam.aspect = (float)width / height;
            Canvas.ForceUpdateCanvases();
            uiCam.Render();

            RenderTexture.active = rt;
            tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(outputPath, png);
            Debug.Log("[HeadlessUICapture] Saved " + outputPath + " (" + width + "x" + height + ", " + png.Length + " bytes)");
        }
        finally
        {
            RenderTexture.active = prevActive;
            cam.targetTexture = prevTarget;
            cam.ResetAspect();
            uiCam.targetTexture = null;

            for (int i = 0; i < backups.Count; i++)
            {
                var b = backups[i];
                if (b.canvas != null)
                {
                    b.canvas.renderMode = b.mode;
                    b.canvas.worldCamera = b.worldCamera;
                    b.canvas.planeDistance = b.planeDistance;
                }
            }
            Canvas.ForceUpdateCanvases();

            if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(uiCamGo);
            if (createdTempCam && cam != null) UnityEngine.Object.DestroyImmediate(cam.gameObject);
        }
    }

    private static GameObject FindInSceneByName(string name)
    {
        var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == name) return all[i].gameObject;
        }
        return null;
    }

    private static GameObject FindChildRecursive(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            var ch = parent.GetChild(i);
            if (ch.name == name) return ch.gameObject;
            var sub = FindChildRecursive(ch, name);
            if (sub != null) return sub;
        }
        return null;
    }

    private static void DumpSceneUI(string scenePath, StringBuilder sb)
    {
        sb.AppendLine("------------------------------------------------------------");
        sb.AppendLine("SCENE: " + scenePath);
        var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        sb.AppendLine("Root/Total Canvases found: " + canvases.Length);
        for (int i = 0; i < canvases.Length; i++)
        {
            var c = canvases[i];
            if (c.transform.parent == null || c.transform.parent.GetComponentInParent<Canvas>() == null)
            {
                DumpTransform(c.transform, "", sb);
            }
        }
        sb.AppendLine();
    }

    private static void DumpTransform(Transform t, string indent, StringBuilder sb)
    {
        var go = t.gameObject;
        var compsSb = new StringBuilder();
        var comps = go.GetComponents<Component>();
        for (int i = 0; i < comps.Length; i++)
        {
            var comp = comps[i];
            if (comp == null) { compsSb.Append("[NULL] "); continue; }
            var tp = comp.GetType();
            if (tp == typeof(RectTransform) || tp == typeof(CanvasRenderer)) continue;

            if (comp is Image)
            {
                var img = (Image)comp;
                compsSb.Append("Image(col=#" + ColorUtility.ToHtmlStringRGBA(img.color)
                    + ", spr=" + (img.sprite != null ? img.sprite.name : "null")
                    + ", type=" + img.type
                    + ", ray=" + img.raycastTarget + ") ");
            }
            else if (comp is RawImage)
            {
                var ri = (RawImage)comp;
                compsSb.Append("RawImage(col=#" + ColorUtility.ToHtmlStringRGBA(ri.color) + ") ");
            }
            else if (comp is Text)
            {
                var txt = (Text)comp;
                string s = txt.text != null ? txt.text.Replace("\r", "").Replace("\n", "\\n") : "";
                if (s.Length > 60) s = s.Substring(0, 60) + "...";
                compsSb.Append("Text(col=#" + ColorUtility.ToHtmlStringRGBA(txt.color)
                    + ", font=" + (txt.font != null ? txt.font.name : "null")
                    + ", sz=" + txt.fontSize
                    + ", align=" + txt.alignment
                    + ", txt=\"" + s + "\") ");
            }
            else if (comp is TextMeshProUGUI)
            {
                var tmp = (TextMeshProUGUI)comp;
                string s = tmp.text != null ? tmp.text.Replace("\r", "").Replace("\n", "\\n") : "";
                if (s.Length > 60) s = s.Substring(0, 60) + "...";
                compsSb.Append("TMP(col=#" + ColorUtility.ToHtmlStringRGBA(tmp.color)
                    + ", font=" + (tmp.font != null ? tmp.font.name : "null")
                    + ", sz=" + tmp.fontSize
                    + ", align=" + tmp.alignment
                    + ", txt=\"" + s + "\") ");
            }
            else if (comp is Button)
            {
                var btn = (Button)comp;
                int pc = btn.onClick.GetPersistentEventCount();
                var evSb = new StringBuilder();
                for (int j = 0; j < pc; j++)
                {
                    var tgt = btn.onClick.GetPersistentTarget(j);
                    evSb.Append((tgt != null ? tgt.name + "." + tgt.GetType().Name : "null") + ":" + btn.onClick.GetPersistentMethodName(j) + ";");
                }
                compsSb.Append("Button(int=" + btn.interactable
                    + ", nrm=#" + ColorUtility.ToHtmlStringRGBA(btn.colors.normalColor)
                    + ", hl=#" + ColorUtility.ToHtmlStringRGBA(btn.colors.highlightedColor)
                    + ", prs=#" + ColorUtility.ToHtmlStringRGBA(btn.colors.pressedColor)
                    + ", onClick=[" + evSb + "]) ");
            }
            else if (comp is Slider)
            {
                var sl = (Slider)comp;
                compsSb.Append("Slider(val=" + sl.value + "/" + sl.maxValue + ") ");
            }
            else if (comp is Canvas)
            {
                var cv = (Canvas)comp;
                compsSb.Append("Canvas(mode=" + cv.renderMode + ", order=" + cv.sortingOrder + ") ");
            }
            else if (comp is CanvasScaler)
            {
                var cs = (CanvasScaler)comp;
                compsSb.Append("CanvasScaler(mode=" + cs.uiScaleMode + ", ref=" + cs.referenceResolution + ", match=" + cs.matchWidthOrHeight + ") ");
            }
            else if (comp is CanvasGroup)
            {
                var cg = (CanvasGroup)comp;
                compsSb.Append("CanvasGroup(a=" + cg.alpha + ", int=" + cg.interactable + ", blk=" + cg.blocksRaycasts + ") ");
            }
            else
            {
                compsSb.Append(tp.Name + " ");
            }
        }

        var rt = go.GetComponent<RectTransform>();
        string rts = rt != null
            ? (" [aMin=" + rt.anchorMin + " aMax=" + rt.anchorMax + " piv=" + rt.pivot + " pos=" + rt.anchoredPosition + " sz=" + rt.sizeDelta + "]")
            : "";

        sb.AppendLine(indent + go.name + " (active=" + go.activeSelf + "/" + go.activeInHierarchy + ")" + rts + " :: " + compsSb);
        for (int c = 0; c < t.childCount; c++)
        {
            DumpTransform(t.GetChild(c), indent + "  ", sb);
        }
    }
}
