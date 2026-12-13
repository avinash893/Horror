using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

public static class HorrorPlayabilityOverhaul
{
    private const string ScenePath = "Assets/Scenes/HorrorScene.unity";
    private const string InventoryProfilePath = "Assets/ThirdParty/HorrorSurvivalKit/postProcess/InventoryProfile.asset";
    private const string MainProfilePath = "Assets/ThirdParty/HorrorSurvivalKit/postProcess/FirstPersonCharacter Profile.asset";
    private const string SignFbxPath = "Assets/Models/AAA/SM_HouseBoard_Sign.fbx";
    private const string SignMatPath = "Assets/Models/AAA/Materials/M_SM_HouseBoard_Sign.mat";
    private const int Width = 1920;
    private const int Height = 1080;

    private static string ProjectRoot
    {
        get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); }
    }

    [MenuItem("Tools/Playability/Overhaul Checkpoints and Gameplay (Headless)")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var audit = new StringBuilder();
        audit.AppendLine("=== PLAYABILITY & CHECKPOINT AUDIT (" + DateTime.UtcNow.ToString("u") + ") ===");

        // 1. Clean InventoryProfile so Inventory screen isn't washed bright blue
        CleanInventoryProfile(audit);

        // 2. Verify & fix core gameplay component bindings (modeChange, BottleThrow, PickupScript, HideSpot, Borders, Chain, Burnable)
        AuditAndFixBindings(audit);

        // 3. Build 4 Physical Scene-Wise Day Checkpoints ("DAY 1", "DAY 2", "DAY 3", "DAY 4")
        BuildDayCheckpoints(audit);

        // 4. Wire Captain voice guidance clips & live checkpoint bearing HUD
        WireCheckpointCaptainGuidanceInternal(audit);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string auditPath = Path.Combine(ProjectRoot, "Logs", "PlayabilityAudit.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(auditPath));
        File.WriteAllText(auditPath, audit.ToString(), Encoding.UTF8);
        Debug.Log(audit.ToString());

        // 5. Capture 4 1920x1080 QA screenshots of all 4 Day Checkpoint Stations
        Capture4CheckpointViews();
    }

    [MenuItem("Tools/Playability/Wire Checkpoint Captain Guidance (Headless)")]
    public static void WireCheckpointCaptainGuidance()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var audit = new StringBuilder();
        WireCheckpointCaptainGuidanceInternal(audit);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[WireCheckpointCaptainGuidance]\n" + audit);
    }

    private static void WireCheckpointCaptainGuidanceInternal(StringBuilder audit)
    {
        string[] reachedClips = {
            "Assets/Audio/Dialogue/13_captain_cp1_reached.wav",
            "Assets/Audio/Dialogue/14_captain_cp2_reached.wav",
            "Assets/Audio/Dialogue/15_captain_cp3_reached.wav",
            "Assets/Audio/Dialogue/16_captain_cp4_reached.wav"
        };
        string[] reachedLines = {
            "Bridgehead shelter reached. Grab the supplies on the table, then head east toward the town and The Rusty Club.",
            "Checkpoint Two reached at Valley Outpost. Restock here, watch for fast runners, and burn down the infected Factory House.",
            "You made it to Checkpoint Three at Central Armory. Grab the heavy firepower on the rack and keep distance from blast infected.",
            "Final checkpoint reached at Extraction Pier. Grab what ammo you can and sprint onto the rescue boat at the dock."
        };
        string[] nudgeClips = {
            "Assets/Audio/Dialogue/17_captain_nudge_cp1.wav",
            "Assets/Audio/Dialogue/18_captain_nudge_cp2.wav",
            "Assets/Audio/Dialogue/19_captain_nudge_cp3.wav",
            "Assets/Audio/Dialogue/20_captain_nudge_cp4.wav"
        };

        var zones = UnityEngine.Object.FindObjectsByType<CheckpointZone>(FindObjectsInactive.Include);
        int wiredZones = 0;
        for (int i = 0; i < zones.Length; i++)
        {
            var z = zones[i];
            int idx = Mathf.Clamp(z.dayNumber - 1, 0, 3);
            z.arrivalVoiceClip = AssetDatabase.LoadAssetAtPath<AudioClip>(reachedClips[idx]);
            z.arrivalCaptainLine = reachedLines[idx];
            var sc = z.GetComponent<SphereCollider>();
            if (sc != null) sc.radius = 8.5f;
            EditorUtility.SetDirty(z);
            wiredZones++;
        }

        var dsm = UnityEngine.Object.FindAnyObjectByType<DaySurvivalManager>(FindObjectsInactive.Include);
        if (dsm != null)
        {
            dsm.checkpointNudgeClips = new AudioClip[4];
            for (int i = 0; i < 4; i++)
            {
                dsm.checkpointNudgeClips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(nudgeClips[i]);
            }

            // Ensure crisp bearing readout directly below Score inside DaySurvivalHUD
            var dayHud = GameObject.Find("Canvas/DaySurvivalHUD");
            if (dayHud != null)
            {
                var rt = dayHud.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(240f, 94f);
                var bearGo = dayHud.transform.Find("CheckpointBearingText")?.gameObject;
                if (bearGo == null)
                {
                    bearGo = new GameObject("CheckpointBearingText", typeof(RectTransform));
                    bearGo.layer = dayHud.layer;
                    bearGo.transform.SetParent(dayHud.transform, false);
                }
                var bRt = bearGo.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0f, 1f);
                bRt.anchorMax = new Vector2(1f, 1f);
                bRt.pivot = new Vector2(0f, 1f);
                bRt.anchoredPosition = new Vector2(0f, -68f);
                bRt.sizeDelta = new Vector2(0f, 20f);
                var tmp = bearGo.GetComponent<TextMeshProUGUI>() ?? bearGo.AddComponent<TextMeshProUGUI>();
                var semiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/OpenSansSemibold_SDF.asset");
                var semiMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/UI/Materials/UI_Semibold_TMP.mat");
                if (semiFont != null) tmp.font = semiFont;
                if (semiMat != null) tmp.fontSharedMaterial = semiMat;
                tmp.fontSize = 12f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.characterSpacing = 1.5f;
                tmp.color = new Color(0.498f, 0.639f, 0.608f, 1f); // StaminaReady muted sage #7FA39B
                tmp.alignment = TextAlignmentOptions.Left;
                tmp.text = "CP 1  \u00b7  FORWARD N";
                dsm.checkpointBearingText = tmp;

                // Nudge toast & stealth badge down slightly so zero overlap with Bearing readout
                var toast = GameObject.Find("Canvas/ScorePopupToast");
                if (toast != null) toast.GetComponent<RectTransform>().anchoredPosition = new Vector2(24f, -326f);
                var stealth = GameObject.Find("Canvas/HiddenStatusBadge");
                if (stealth != null) stealth.GetComponent<RectTransform>().anchoredPosition = new Vector2(24f, -354f);
            }

            EditorUtility.SetDirty(dsm);
        }

        audit.AppendLine("Wired Checkpoint Captain Guidance: zones=" + wiredZones + ", dsmNudges=4, bearingHUD=" + (dsm != null && dsm.checkpointBearingText != null));
    }

    private static void CleanInventoryProfile(StringBuilder sb)
    {
        var invProfile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(InventoryProfilePath);
        if (invProfile == null)
        {
            sb.AppendLine("[WARN] InventoryProfile.asset missing at " + InventoryProfilePath);
            return;
        }
        ColorGrading cg;
        if (invProfile.TryGetSettings(out cg))
        {
            cg.active = true;
            cg.enabled.Override(true);
            cg.colorFilter.Override(Color.white);
            cg.temperature.Override(-4f);
            cg.saturation.Override(-45f);
            cg.contrast.Override(12f);
            cg.postExposure.Override(-0.35f);
        }
        DepthOfField dof;
        if (invProfile.TryGetSettings(out dof))
        {
            dof.enabled.Override(false);
        }
        EditorUtility.SetDirty(invProfile);
        sb.AppendLine("Cleaned InventoryProfile.asset (removed blue colorFilter & DoF).");
    }

    private static void AuditAndFixBindings(StringBuilder sb)
    {
        var fpc = GameObject.Find("FirstPersonCharacter");
        var fps = GameObject.Find("FPSController");
        int playerLayerMask = fps != null ? (1 << fps.layer) : 0;

        if (fpc != null)
        {
            var mc = fpc.GetComponent<modeChange>();
            if (mc != null)
            {
                var mainProf = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(MainProfilePath);
                var invProf = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(InventoryProfilePath);
                if (mainProf != null) mc.std = mainProf;
                if (invProf != null) mc.inventory = invProf;
                EditorUtility.SetDirty(mc);
                sb.AppendLine("modeChange verified: std=" + (mc.std != null) + ", inv=" + (mc.inventory != null)
                    + ", nv=" + (mc.NightVision != null) + ", fl=" + (mc.FlOverlay != null) + ", invMenu=" + (mc.InventoryMenu != null));
            }

            var bt = fpc.GetComponent<BottleThrow>();
            if (bt != null)
            {
                // Keep all solid layers active except IgnoreRaycast (2) and non-zero player layer
                int mask = ~(1 << 2);
                if (fps != null && fps.layer != 0) mask &= ~(1 << fps.layer);
                bt.collideLayer = mask;
                EditorUtility.SetDirty(bt);
                sb.AppendLine("BottleThrow verified: bottle=" + (bt.bottleObj != null) + ", molotov=" + (bt.molotovBottleObj != null) + ", collideMask=" + bt.collideLayer.value);
            }

            var ps = fpc.GetComponent<PickupScript>();
            if (ps != null)
            {
                int exMask = 1 << 2;
                if (fps != null && fps.layer != 0) exMask |= (1 << fps.layer);
                ps.excludeLayers = exMask;
                EditorUtility.SetDirty(ps);
                sb.AppendLine("PickupScript verified: pickupPanel=" + (ps.pickupPanel != null) + ", doorMsg=" + (ps.doorMessageObj != null) + ", excludeMask=" + ps.excludeLayers.value);
            }
        }

        // Audit HideSpotInteractable lockers
        var lockers = UnityEngine.Object.FindObjectsByType<HideSpotInteractable>(FindObjectsInactive.Include);
        sb.AppendLine("HideSpotInteractable count: " + lockers.Length);
        for (int i = 0; i < lockers.Length; i++)
        {
            var col = lockers[i].GetComponent<Collider>();
            if (col == null) col = lockers[i].GetComponentInChildren<Collider>();
            if (col == null) sb.AppendLine("  [WARN] Locker missing Collider: " + lockers[i].name);
        }

        // Audit DayBorderGates
        var gates = UnityEngine.Object.FindObjectsByType<DayBorderGate>(FindObjectsInactive.Include);
        sb.AppendLine("DayBorderGate count: " + gates.Length);
        for (int i = 0; i < gates.Length; i++)
        {
            sb.AppendLine("  Gate [" + gates[i].borderName + "] unlockDay=" + gates[i].unlockOnDay + " requiresChain=" + gates[i].requiresChainBurned + " col=" + (gates[i].blockingCollider != null));
        }

        // Audit ZombieChainBlockade & BurnableObjective
        var chain = UnityEngine.Object.FindAnyObjectByType<ZombieChainBlockade>(FindObjectsInactive.Include);
        sb.AppendLine("ZombieChainBlockade: " + (chain != null ? ("zombies=" + (chain.chainedZombies != null ? chain.chainedZombies.Length : 0) + ", fireFX=" + (chain.fireEffectPrefab != null) + ", gate=" + (chain.linkedBorderGate != null)) : "MISSING"));
        var burn = UnityEngine.Object.FindAnyObjectByType<BurnableObjective>(FindObjectsInactive.Include);
        sb.AppendLine("BurnableObjective: " + (burn != null ? (burn.objectiveName + " fire=" + (burn.firePrefab != null)) : "MISSING"));
    }

    private struct CheckpointSpec
    {
        public int day;
        public string title;
        public string subtitle;
        public Vector3 hintPos;
        public float yawFacingPlayer; // forward (+Z) faces this yaw
        public Color lampColor;
        public int supplyMode; // 1=starter consumables, 2=pistol+meds, 3=shotgun+meds, 4=final ammo+meds
    }

    private static void BuildDayCheckpoints(StringBuilder sb)
    {
        // Clean up any obsolete 10-day prototype Layer-10 Checkpoint_Day1..10 sprites
        for (int d = 1; d <= 10; d++)
        {
            string legacyName = "Checkpoint_Day" + d;
            var allGos = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int k = 0; k < allGos.Length; k++)
            {
                if (allGos[k] != null && allGos[k].name == legacyName && allGos[k].gameObject.layer == 10)
                {
                    UnityEngine.Object.DestroyImmediate(allGos[k].gameObject);
                }
            }
        }

        GameObject worldRoot = GameObject.Find("WorldOverhaul_AAA");
        if (worldRoot == null) worldRoot = new GameObject("WorldOverhaul_AAA");

        Transform oldCp = worldRoot.transform.Find("Checkpoints");
        if (oldCp != null) UnityEngine.Object.DestroyImmediate(oldCp.gameObject);

        GameObject cpRoot = new GameObject("Checkpoints");
        cpRoot.transform.SetParent(worldRoot.transform, false);

        // Locate pickup templates from scene once
        GameObject tplPistol = FindWeaponTemplate(WeaponManager.weaponSelect.pistol);
        GameObject tplShotgun = FindWeaponTemplate(WeaponManager.weaponSelect.shotgun);
        GameObject tplBottle = FindWeaponTemplate(WeaponManager.weaponSelect.bottle);
        GameObject tplRag = FindItemTemplate(ItemsType.typeOfItem.rag);
        GameObject tplLighter = FindItemTemplate(ItemsType.typeOfItem.lighter);
        GameObject tplHealth = FindItemTemplate(ItemsType.typeOfItem.healthPack);
        GameObject tplPills = FindItemTemplate(ItemsType.typeOfItem.pills);
        GameObject tplFlBat = FindItemTemplate(ItemsType.typeOfItem.FlashlightBattery);
        GameObject tplNvBat = FindItemTemplate(ItemsType.typeOfItem.NightVisionBattery);
        GameObject tplPistolAmmo = FindAmmoTemplate(AmmoType.ammoType.gunAmmo);
        GameObject tplShotgunAmmo = FindAmmoTemplate(AmmoType.ammoType.shotGunAmmo);

        sb.AppendLine(string.Format("Pickup Templates found -> Pistol:{0} Shotgun:{1} Bottle:{2} Rag:{3} Lighter:{4} Health:{5} Pills:{6} PAmmo:{7} SAmmo:{8}",
            tplPistol != null, tplShotgun != null, tplBottle != null, tplRag != null, tplLighter != null, tplHealth != null, tplPills != null, tplPistolAmmo != null, tplShotgunAmmo != null));

        CheckpointSpec[] specs = new CheckpointSpec[]
        {
            new CheckpointSpec {
                day = 1,
                title = "DAY 1  ·  CHECKPOINT",
                subtitle = "BRIDGEHEAD SHELTER  ·  NO GUNS IN SECTOR 1",
                hintPos = new Vector3(454.15f, 27.14f, 155.5f),
                yawFacingPlayer = 185f, // Front (+Z) faces South directly toward Bridge Spawn (455, 148)
                lampColor = new Color(1.0f, 0.72f, 0.42f, 1f),
                supplyMode = 1
            },
            new CheckpointSpec {
                day = 2,
                title = "DAY 2  ·  CHECKPOINT",
                subtitle = "VALLEY OUTPOST  ·  BURN FACTORY HOUSE",
                hintPos = new Vector3(478.0f, 17.07f, 255.0f),
                yawFacingPlayer = 210f, // Faces South-West toward players entering Valley from Bridge
                lampColor = new Color(1.0f, 0.66f, 0.34f, 1f),
                supplyMode = 2
            },
            new CheckpointSpec {
                day = 3,
                title = "DAY 3  ·  CHECKPOINT",
                subtitle = "CENTRAL ARMORY  ·  WATCH FOR BLAST INFECTED",
                hintPos = new Vector3(468.0f, 16.90f, 444.0f),
                yawFacingPlayer = 180f, // Faces South along main valley road
                lampColor = new Color(0.80f, 0.88f, 0.96f, 1f),
                supplyMode = 3
            },
            new CheckpointSpec {
                day = 4,
                title = "DAY 4  ·  FINAL CHECKPOINT",
                subtitle = "EXTRACTION PIER  ·  BOARD RESCUE BOAT",
                hintPos = new Vector3(621.5f, 16.80f, 699.5f),
                yawFacingPlayer = 215f, // Dry shoreline approach before Board_ExtractionDock (628, 706) & Rescue Boat
                lampColor = new Color(1.0f, 0.74f, 0.42f, 1f),
                supplyMode = 4
            }
        };

        GameObject signFbx = AssetDatabase.LoadAssetAtPath<GameObject>(SignFbxPath);
        Material signMat = AssetDatabase.LoadAssetAtPath<Material>(SignMatPath);
        GameObject tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/HorrorSurvivalKit/Flooded_Grounds/Prefabs/Props/Prop_SmallTable_A.prefab");
        TMP_FontAsset tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        Shader stdShader = Shader.Find("Standard");

        var dsm = UnityEngine.Object.FindAnyObjectByType<DaySurvivalManager>(FindObjectsInactive.Include);

        for (int i = 0; i < specs.Length; i++)
        {
            var sp = specs[i];
            float groundY = SampleGroundHeight(sp.hintPos.x, sp.hintPos.z, sp.hintPos.y);
            Vector3 stationPos = new Vector3(sp.hintPos.x, groundY, sp.hintPos.z);

            GameObject station = new GameObject("Checkpoint_Day" + sp.day);
            station.transform.SetParent(cpRoot.transform, false);
            station.transform.position = stationPos;
            station.transform.rotation = Quaternion.Euler(0f, sp.yawFacingPlayer, 0f);

            // A. Steel Checkpoint Signpost (grounded!)
            BuildCheckpointSignBoard(station.transform, sp.title, sp.subtitle, signFbx, signMat, tmpFont, stdShader);

            // B. Trigger Zone (IgnoreRaycast layer 2 so it never blocks gunfire or melee casts)
            GameObject trigGo = new GameObject("Trigger_Day" + sp.day);
            trigGo.layer = 2;
            trigGo.transform.SetParent(station.transform, false);
            trigGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var sphere = trigGo.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 6.5f;
            var cpZone = trigGo.AddComponent<CheckpointZone>();
            cpZone.dayNumber = sp.day;
            cpZone.checkpointTitle = sp.subtitle;

            // C. Subtle Practical Lantern Light illuminating sign & supply crate cleanly
            GameObject lGo = new GameObject("CheckpointLantern_Day" + sp.day);
            lGo.transform.SetParent(station.transform, false);
            lGo.transform.localPosition = new Vector3(0f, 2.75f, 1.05f);
            var pt = lGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = sp.lampColor;
            pt.intensity = 2.15f;
            pt.range = 12.5f;
            pt.shadows = LightShadows.None;

            // D. Layer-10 Minimap Marker (crisp off-white diamond/square)
            GameObject mapMarker = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mapMarker.name = "MinimapMarker_Day" + sp.day;
            mapMarker.layer = 10;
            UnityEngine.Object.DestroyImmediate(mapMarker.GetComponent<Collider>());
            mapMarker.transform.SetParent(station.transform, false);
            mapMarker.transform.localPosition = new Vector3(0f, 8f, 0f);
            mapMarker.transform.rotation = Quaternion.Euler(90f, 45f, 0f);
            mapMarker.transform.localScale = new Vector3(4.2f, 4.2f, 1f);
            if (stdShader != null)
            {
                var mr = mapMarker.GetComponent<MeshRenderer>();
                Material mmMat = new Material(Shader.Find("Unlit/Color") ?? stdShader);
                mmMat.color = new Color(0.90f, 0.88f, 0.84f, 1f);
                mr.sharedMaterial = mmMat;
            }

            // E. Weathered Wooden Supply Table + Sector Pickups grounded flush to terrain/deck
            float crateLocalX = (sp.day == 1) ? -1.15f : 1.38f;
            Vector3 tableXZ = station.transform.TransformPoint(new Vector3(crateLocalX, 0f, 0.25f));
            float tableGroundY = SampleGroundHeight(tableXZ.x, tableXZ.z, groundY);

            GameObject tableGo;
            Vector3 tableTop;
            if (tablePrefab != null)
            {
                tableGo = (GameObject)PrefabUtility.InstantiatePrefab(tablePrefab);
                tableGo.name = "SupplyTable_Day" + sp.day;
                tableGo.transform.SetParent(station.transform, false);
                tableGo.transform.position = new Vector3(tableXZ.x, tableGroundY, tableXZ.z);
                tableGo.transform.rotation = station.transform.rotation;
                Bounds tb = CalcWorldBounds(tableGo, new Bounds(tableGo.transform.position + new Vector3(0f, 0.4f, 0f), new Vector3(1.1f, 0.8f, 0.65f)));
                // Shift vertically so feet rest right at tableGroundY (-0.02m embed for uneven slopes)
                float liftY = (tableGroundY - 0.02f) - tb.min.y;
                tableGo.transform.position += new Vector3(0f, liftY, 0f);
                tableTop = new Vector3(tb.center.x, tb.max.y + liftY + 0.015f, tb.center.z);
            }
            else
            {
                tableGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tableGo.name = "SupplyCrate_Day" + sp.day;
                tableGo.transform.SetParent(station.transform, false);
                tableGo.transform.position = new Vector3(tableXZ.x, tableGroundY + 0.38f, tableXZ.z);
                tableGo.transform.rotation = station.transform.rotation;
                tableGo.transform.localScale = new Vector3(1.25f, 0.76f, 0.65f);
                tableTop = new Vector3(tableXZ.x, tableGroundY + 0.77f, tableXZ.z);
            }

            if (sp.supplyMode == 1)
            {
                SpawnSupplyClone(station.transform, tplHealth, tableTop + station.transform.right * -0.34f);
                SpawnSupplyClone(station.transform, tplLighter, tableTop + station.transform.right * -0.08f);
                SpawnSupplyClone(station.transform, tplRag, tableTop + station.transform.right * 0.16f);
                SpawnSupplyClone(station.transform, tplFlBat, tableTop + station.transform.right * 0.38f);
            }
            else if (sp.supplyMode == 2)
            {
                SpawnSupplyClone(station.transform, tplPistol, tableTop + station.transform.right * -0.34f);
                SpawnSupplyClone(station.transform, tplPistolAmmo, tableTop + station.transform.right * -0.10f);
                SpawnSupplyClone(station.transform, tplHealth, tableTop + station.transform.right * 0.14f);
                SpawnSupplyClone(station.transform, tplBottle, tableTop + station.transform.right * 0.36f);
            }
            else if (sp.supplyMode == 3)
            {
                SpawnSupplyClone(station.transform, tplShotgun, tableTop + station.transform.right * -0.34f);
                SpawnSupplyClone(station.transform, tplShotgunAmmo, tableTop + station.transform.right * -0.06f);
                SpawnSupplyClone(station.transform, tplPills, tableTop + station.transform.right * 0.18f);
                SpawnSupplyClone(station.transform, tplNvBat, tableTop + station.transform.right * 0.38f);
            }
            else
            {
                SpawnSupplyClone(station.transform, tplShotgunAmmo, tableTop + station.transform.right * -0.34f);
                SpawnSupplyClone(station.transform, tplPistolAmmo, tableTop + station.transform.right * -0.10f);
                SpawnSupplyClone(station.transform, tplHealth, tableTop + station.transform.right * 0.14f);
                SpawnSupplyClone(station.transform, tplPills, tableTop + station.transform.right * 0.36f);
            }

            // Sync DaySurvivalManager checkpoint name cleanly without shifting spawn onto crate
            if (dsm != null && dsm.checkpoints != null && (sp.day - 1) < dsm.checkpoints.Length && dsm.checkpoints[sp.day - 1] != null)
            {
                dsm.checkpoints[sp.day - 1].checkpointName = "Day " + sp.day + " · " + sp.subtitle;
                EditorUtility.SetDirty(dsm);
            }

            sb.AppendLine(string.Format("Built Checkpoint_Day{0} at groundY={1:F2} pos={2}", sp.day, groundY, stationPos));
        }
    }

    private static Bounds CalcWorldBounds(GameObject go, Bounds fallback)
    {
        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0) return fallback;
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return b;
    }

    private static void BuildCheckpointSignBoard(Transform parent, string mainTitle, string subTitle, GameObject signFbx, Material signMat, TMP_FontAsset tmpFont, Shader stdShader)
    {
        // Sturdy matte weathered steel signpost + framed signboard backing (clean, grounded to y=0)
        Material steelMat = signMat != null ? signMat : new Material(stdShader);
        if (signMat == null)
        {
            steelMat.color = new Color(0.18f, 0.19f, 0.20f, 1f);
            steelMat.SetFloat("_Metallic", 0.65f);
            steelMat.SetFloat("_Glossiness", 0.35f);
        }

        // Grounded Steel Post (base right at y=0 extending -0.2m into ground)
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
        post.name = "SignPost_Steel";
        post.transform.SetParent(parent, false);
        post.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        post.transform.localScale = new Vector3(0.11f, 2.30f, 0.11f);
        post.GetComponent<MeshRenderer>().sharedMaterial = steelMat;

        // Backing Framed Signboard centered cleanly at y = 2.08m
        Vector3 plaqueCenterLocal = new Vector3(0f, 2.08f, 0f);
        float plaqueW = 1.66f;
        float plaqueH = 0.60f;
        float plaqueHalfDepth = 0.055f;

        if (signFbx != null)
        {
            GameObject board = (GameObject)PrefabUtility.InstantiatePrefab(signFbx);
            board.name = "SignBoard_Mesh";
            board.transform.SetParent(parent, false);
            board.transform.localPosition = new Vector3(0f, 2.08f, 0f);
            board.transform.localRotation = Quaternion.identity;
            board.transform.localScale = new Vector3(0.95f, 1.05f, 1.0f);

            Bounds wb = CalcWorldBounds(board, new Bounds(board.transform.position, new Vector3(1.85f, 0.72f, 0.10f)));
            Vector3 boardCenterLocal = parent.InverseTransformPoint(wb.center);
            // Align SM_HouseBoard_Sign's panel center right to y = 2.08f on top of the steel post
            float shiftY = 2.08f - boardCenterLocal.y;
            board.transform.localPosition += new Vector3(0f, shiftY, -boardCenterLocal.z);

            wb = CalcWorldBounds(board, wb);
            plaqueCenterLocal = parent.InverseTransformPoint(wb.center);
            plaqueCenterLocal.y -= 0.02f;
            plaqueW = Mathf.Clamp(wb.size.x * 0.84f, 1.35f, 1.90f);
            plaqueH = Mathf.Clamp(wb.size.y * 0.64f, 0.48f, 0.72f);
            plaqueHalfDepth = Mathf.Max(0.055f, (wb.size.z * 0.5f) + 0.012f);
        }
        else
        {
            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "SignBoard_Mesh";
            board.transform.SetParent(parent, false);
            board.transform.localPosition = new Vector3(0f, 2.08f, 0f);
            board.transform.localScale = new Vector3(1.80f, 0.72f, 0.08f);
            board.GetComponent<MeshRenderer>().sharedMaterial = steelMat;
        }

        // Matte Dark Plaque inset inside SM_HouseBoard_Sign frame so stenciled DAY X lettering has crisp readability
        GameObject facePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        facePlate.name = "SignPlaque";
        UnityEngine.Object.DestroyImmediate(facePlate.GetComponent<Collider>());
        facePlate.transform.SetParent(parent, false);
        facePlate.transform.localPosition = plaqueCenterLocal;
        facePlate.transform.localScale = new Vector3(plaqueW, plaqueH, plaqueHalfDepth * 2f);
        Material plaqueMat = new Material(stdShader);
        plaqueMat.color = new Color(0.06f, 0.065f, 0.075f, 1f);
        plaqueMat.SetFloat("_Glossiness", 0.20f);
        facePlate.GetComponent<MeshRenderer>().sharedMaterial = plaqueMat;

        // Dual-sided TextMeshPro clamped strictly inside plaqueW so front/back glyphs never protrude past plaque edges
        float textZ = plaqueHalfDepth + 0.008f;
        CreateSignTextSide(parent, "FrontText", plaqueCenterLocal + new Vector3(0f, 0f, textZ), Quaternion.Euler(0f, 180f, 0f), plaqueW * 0.90f, plaqueH, mainTitle, subTitle, tmpFont);
        CreateSignTextSide(parent, "BackText", plaqueCenterLocal + new Vector3(0f, 0f, -textZ), Quaternion.identity, plaqueW * 0.90f, plaqueH, mainTitle, subTitle, tmpFont);
    }

    private static void CreateSignTextSide(Transform parent, string name, Vector3 localPos, Quaternion localRot, float maxW, float plaqueH, string mainTitle, string subTitle, TMP_FontAsset tmpFont)
    {
        GameObject textRoot = new GameObject(name);
        textRoot.transform.SetParent(parent, false);
        textRoot.transform.localPosition = localPos;
        textRoot.transform.localRotation = localRot;

        var titleGo = new GameObject("DayTitle");
        titleGo.transform.SetParent(textRoot.transform, false);
        titleGo.transform.localPosition = new Vector3(0f, plaqueH * 0.17f, 0f);
        var rt1 = titleGo.AddComponent<RectTransform>();
        rt1.sizeDelta = new Vector2(maxW, plaqueH * 0.44f);
        var t1 = titleGo.AddComponent<TextMeshPro>();
        if (tmpFont != null) t1.font = tmpFont;
        t1.text = mainTitle;
        t1.enableAutoSizing = true;
        t1.fontSizeMin = 0.65f;
        t1.fontSizeMax = 1.42f;
        t1.fontStyle = FontStyles.Bold;
        t1.characterSpacing = 1.5f;
        t1.color = new Color(0.925f, 0.918f, 0.894f, 1f);
        t1.alignment = TextAlignmentOptions.Center;
        t1.textWrappingMode = TextWrappingModes.NoWrap;

        var subGo = new GameObject("DaySubtitle");
        subGo.transform.SetParent(textRoot.transform, false);
        subGo.transform.localPosition = new Vector3(0f, -plaqueH * 0.21f, 0f);
        var rt2 = subGo.AddComponent<RectTransform>();
        rt2.sizeDelta = new Vector2(maxW, plaqueH * 0.36f);
        var t2 = subGo.AddComponent<TextMeshPro>();
        if (tmpFont != null) t2.font = tmpFont;
        t2.text = subTitle;
        t2.enableAutoSizing = true;
        t2.fontSizeMin = 0.45f;
        t2.fontSizeMax = 0.80f;
        t2.characterSpacing = 1.0f;
        t2.color = new Color(0.76f, 0.75f, 0.72f, 1f);
        t2.alignment = TextAlignmentOptions.Center;
        t2.textWrappingMode = TextWrappingModes.Normal;
    }

    public static void ProbeGround()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Vector3[] pts = new Vector3[] {
            new Vector3(453.7f, 28.5f, 155.0f),
            new Vector3(455.0f, 28.5f, 155.0f),
            new Vector3(456.0f, 28.0f, 228.0f),
            new Vector3(478.0f, 19.5f, 255.0f),
            new Vector3(465.0f, 21.6f, 440.0f),
            new Vector3(455.0f, 21.6f, 488.0f),
            new Vector3(520.0f, 18.8f, 595.0f),
            new Vector3(626.0f, 17.5f, 704.0f),
            new Vector3(631.0f, 17.5f, 712.0f)
        };
        Terrain ter = Terrain.activeTerrain;
        foreach (var p in pts)
        {
            float th = ter != null ? ter.SampleHeight(p) + ter.transform.position.y : -999f;
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(p.x, 80f, p.z), Vector3.down, 100f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            string topHits = "";
            for (int i = 0; i < Mathf.Min(3, hits.Length); i++)
            {
                topHits += hits[i].collider.name + "@" + hits[i].point.y.ToString("F2") + "; ";
            }
            Debug.Log("[PROBE] " + p + " | terrainY=" + th.ToString("F2") + " | rayHits: " + topHits);
        }
    }

    private static float SampleGroundHeight(float x, float z, float fallbackY)
    {
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, 80f, z), Vector3.down, 110f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            var h = hits[i];
            if (h.collider == null) continue;
            string n = h.collider.name;
            if (n.Contains("Player") || n.Contains("Tree") || n.Contains("Board") || n.Contains("Sign") || n.Contains("Zombie") || n.Contains("Fence") || n.Contains("Divider")) continue;
            return h.point.y;
        }
        Terrain ter = Terrain.activeTerrain;
        if (ter != null) return ter.SampleHeight(new Vector3(x, 0f, z)) + ter.transform.position.y;
        return fallbackY;
    }

    private static GameObject FindWeaponTemplate(WeaponManager.weaponSelect wt)
    {
        var all = UnityEngine.Object.FindObjectsByType<WeaponType>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            if ((int)all[i].chooseWeapon == (int)wt && all[i].CompareTag("weapon")) return all[i].gameObject;
        }
        return null;
    }

    private static GameObject FindItemTemplate(ItemsType.typeOfItem it)
    {
        var all = UnityEngine.Object.FindObjectsByType<ItemsType>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].chooseItem == it && all[i].CompareTag("item")) return all[i].gameObject;
        }
        return null;
    }

    private static GameObject FindAmmoTemplate(AmmoType.ammoType at)
    {
        var all = UnityEngine.Object.FindObjectsByType<AmmoType>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].chooseAmmo == at && all[i].CompareTag("ammo")) return all[i].gameObject;
        }
        return null;
    }

    private static void SpawnSupplyClone(Transform parent, GameObject template, Vector3 worldPos)
    {
        if (template == null) return;
        GameObject clone = UnityEngine.Object.Instantiate(template, worldPos, Quaternion.identity, parent);
        clone.name = "Supply_" + template.name;
        clone.SetActive(true);
        // Lift so collider bottom sits flush on crate surface
        var col = clone.GetComponentInChildren<Collider>();
        if (col != null)
        {
            float bottomOffset = clone.transform.position.y - col.bounds.min.y;
            if (bottomOffset > 0f && bottomOffset < 1f)
            {
                clone.transform.position += new Vector3(0f, bottomOffset + 0.01f, 0f);
            }
        }
        else
        {
            clone.transform.position += new Vector3(0f, 0.08f, 0f);
        }
    }

    private static void Capture4CheckpointViews()
    {
        var canvasGo = GameObject.Find("Canvas");
        bool prevCanvas = canvasGo != null && canvasGo.activeSelf;
        if (canvasGo != null) canvasGo.SetActive(false);

        Camera playerCam = null;
        var fpc = GameObject.Find("FirstPersonCharacter");
        if (fpc != null) playerCam = fpc.GetComponent<Camera>();

        GameObject camGo = new GameObject("TempPlayQACam");
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 260f;
        cam.allowHDR = true;
        cam.clearFlags = CameraClearFlags.Skybox;
        if (playerCam != null)
        {
            cam.cullingMask = playerCam.cullingMask & ~(1 << 10);
            var srcPpl = playerCam.GetComponent<PostProcessLayer>();
            if (srcPpl != null)
            {
                var ppl = camGo.AddComponent<PostProcessLayer>();
                ppl.volumeTrigger = camGo.transform;
                ppl.volumeLayer = srcPpl.volumeLayer;
                ppl.antialiasingMode = srcPpl.antialiasingMode;
            }
        }

        try
        {
            CaptureCpView(cam, "Checkpoint_Day1", new Vector3(0.4f, 1.70f, 4.6f), Path.Combine(ProjectRoot, "QA_Play_Day1_Checkpoint.png"));
            CaptureCpView(cam, "Checkpoint_Day2", new Vector3(0.0f, 1.70f, 4.6f), Path.Combine(ProjectRoot, "QA_Play_Day2_Checkpoint.png"));
            CaptureCpView(cam, "Checkpoint_Day3", new Vector3(0.0f, 1.70f, 4.6f), Path.Combine(ProjectRoot, "QA_Play_Day3_Checkpoint.png"));
            CaptureCpView(cam, "Checkpoint_Day4", new Vector3(0.0f, 1.70f, 4.6f), Path.Combine(ProjectRoot, "QA_Play_Day4_Checkpoint.png"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camGo);
            if (canvasGo != null) canvasGo.SetActive(prevCanvas);
        }
    }

    private static void CaptureCpView(Camera cam, string cpName, Vector3 localCamOffset, string outPath)
    {
        var go = GameObject.Find("WorldOverhaul_AAA/Checkpoints/" + cpName);
        if (go == null)
        {
            Debug.LogWarning("[Playability] Could not find WorldOverhaul_AAA/Checkpoints/" + cpName + " for QA screenshot");
            return;
        }
        cam.transform.position = go.transform.TransformPoint(localCamOffset);
        cam.transform.LookAt(go.transform.TransformPoint(new Vector3(0.35f, 1.50f, 0.0f)));

        RenderTexture rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        RenderTexture prevActive = RenderTexture.active;
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
        finally
        {
            cam.targetTexture = null;
            RenderTexture.active = prevActive;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
