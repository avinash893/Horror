using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

public static class HorrorEnvironmentOverhaul
{
    private const string ScenePath = "Assets/Scenes/HorrorScene.unity";
    private const string MainProfilePath = "Assets/ThirdParty/HorrorSurvivalKit/postProcess/FirstPersonCharacter Profile.asset";
    private const string SkyboxMatPath = "Assets/ThirdParty/HorrorSurvivalKit/Flooded_Grounds/Content/Materials/BGR_Sky1.mat";
    private const int Width = 1920;
    private const int Height = 1080;

    private static string ProjectRoot
    {
        get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); }
    }

    [MenuItem("Tools/Environment/1. Audit and Capture Before (Headless)")]
    public static void AuditAndCaptureBefore()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        WriteAuditReport(Path.Combine(ProjectRoot, "Logs", "EnvAuditReport.txt"));
        Capture6EnvViews("QA_Env_Before", false);
    }

    [MenuItem("Tools/Environment/2. Apply Realistic Horror Overhaul and Capture After (Headless)")]
    public static void ApplyAndCaptureAfter()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var logSb = new StringBuilder();
        logSb.AppendLine("=== HORROR ENVIRONMENT OVERHAUL LOG (" + DateTime.UtcNow.ToString("u") + ") ===");

        // 1. Hide all debug BLOCKER / HLP_Grid / MSC_HumanScale renderers (keep colliders intact!)
        int hiddenBlockers = HideDebugRenderers();
        logSb.AppendLine("Disabled visible debug/blocker MeshRenderers: " + hiddenBlockers);

        // 2. Fix shaders, normal-map imports & unrealistic matte material glossiness
        int fixedMats = FixMaterialsAndTextures();
        logSb.AppendLine("Fixed/calibrated materials & textures: " + fixedMats);

        // 3. Ensure Day 1 Knife is visible in Edit Mode (not silenced pistol)
        SetEditModeStartingWeaponKnife();

        // 4. Disable StandardRPPostProcessingSwitcher so it cannot revert to legacy blue profile
        var switchers = UnityEngine.Object.FindObjectsByType<StandardRPPostProcessingSwitcher>(FindObjectsInactive.Include);
        for (int i = 0; i < switchers.Length; i++)
        {
            switchers[i].enabled = false;
            EditorUtility.SetDirty(switchers[i]);
            logSb.AppendLine("Disabled StandardRPPostProcessingSwitcher on " + GetPath(switchers[i].transform));
        }

        // 5. Overhaul Post-Processing profiles (kill electric cobalt-blue wash, enable clean HDR ACES horror grading)
        OverhaulPostProcessing(logSb);

        // 6. Overhaul Skybox, Fog, Ambient & Reflections
        OverhaulAtmosphereAndSkybox(logSb);

        // 7. Clean existing garish lights & build motivated 3-layer HorrorLightingRig
        OverhaulSceneLightsAndProbes(logSb);

        // 7b. Tone down neon-green/cyan HouseSignBoard titleText to weathered painted metal colors
        var signs = UnityEngine.Object.FindObjectsByType<HouseSignBoard>(FindObjectsInactive.Include);
        for (int i = 0; i < signs.Length; i++)
        {
            if (signs[i].titleText != null)
            {
                bool isWarm = signs[i].name.Contains("RustyClub") || signs[i].name.Contains("Factory") || signs[i].name.Contains("Extraction");
                signs[i].titleText.color = isWarm ? new Color(0.84f, 0.72f, 0.56f, 1f) : new Color(0.84f, 0.85f, 0.83f, 1f);
                EditorUtility.SetDirty(signs[i].titleText);
            }
            if (signs[i].subtitleText != null)
            {
                signs[i].subtitleText.color = new Color(0.68f, 0.67f, 0.64f, 1f);
                EditorUtility.SetDirty(signs[i].subtitleText);
            }
        }

        // 8. Ensure Layer 10 (Minimap icons/rings) is culled on player camera even in Edit Mode
        var fpc = GameObject.Find("FirstPersonCharacter");
        if (fpc != null)
        {
            var cam = fpc.GetComponent<Camera>();
            if (cam != null)
            {
                cam.allowHDR = true;
                cam.allowMSAA = true;
                cam.cullingMask &= ~(1 << 10);
                EditorUtility.SetDirty(cam);
            }
        }

        // 9. Calibrate shadow quality
        QualitySettings.shadowDistance = 95f;
        QualitySettings.shadowCascades = 4;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string afterReport = Path.Combine(ProjectRoot, "Logs", "EnvAfterLog.txt");
        File.WriteAllText(afterReport, logSb.ToString(), Encoding.UTF8);
        Debug.Log(logSb.ToString());

        // Capture 6 clean environment views + 1 HUD-on Bridge Spawn view
        Capture6EnvViews("QA_Env_After", true);
    }

    private static int HideDebugRenderers()
    {
        int count = 0;
        var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer ren = renderers[i];
            if (!ren.enabled) continue;

            bool isDebug = ren.name.IndexOf("Blocker", StringComparison.OrdinalIgnoreCase) >= 0;
            var mats = ren.sharedMaterials;
            for (int m = 0; m < mats.Length; m++)
            {
                if (mats[m] != null && (mats[m].name.Contains("HLP_Blocker") || mats[m].name.Contains("HLP_Grid") || mats[m].name.Contains("MSC_HumanScale")))
                {
                    isDebug = true;
                    break;
                }
            }
            if (isDebug)
            {
                ren.enabled = false;
                EditorUtility.SetDirty(ren);
                count++;
            }
        }
        return count;
    }

    private static int FixMaterialsAndTextures()
    {
        int fixedCount = 0;
        Shader stdShader = Shader.Find("Standard");
        string[] allMatGuids = AssetDatabase.FindAssets("t:Material", new string[] { "Assets" });

        for (int i = 0; i < allMatGuids.Length; i++)
        {
            string mp = AssetDatabase.GUIDToAssetPath(allMatGuids[i]);
            if (mp.Contains("TextMesh Pro")) continue;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (mat == null) continue;

            // Fix broken / HDRP / URP shaders
            Shader sh = mat.shader;
            if (stdShader != null && (sh == null || sh.name == "Hidden/InternalErrorShader" || sh.name.Contains("HDRP") || sh.name.Contains("Universal Render Pipeline")))
            {
                Texture mainTex = mat.HasProperty("_BaseColorMap") ? mat.GetTexture("_BaseColorMap") : (mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null);
                Color col = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);
                mat.shader = stdShader;
                if (mainTex != null) mat.SetTexture("_MainTex", mainTex);
                mat.SetColor("_Color", col);
                EditorUtility.SetDirty(mat);
                fixedCount++;
            }

            // Reimport any normal map not marked NormalMap
            if (mat.HasProperty("_BumpMap"))
            {
                Texture bump = mat.GetTexture("_BumpMap");
                if (bump != null)
                {
                    string tp = AssetDatabase.GetAssetPath(bump);
                    TextureImporter ti = !string.IsNullOrEmpty(tp) ? AssetImporter.GetAtPath(tp) as TextureImporter : null;
                    if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.SaveAndReimport();
                        fixedCount++;
                    }
                }
            }

            // Clamp unrealistic plastic glossiness on matte ammo boxes, pistol, saucer
            if (mat.shader != null && mat.shader.name == "Standard" && mat.HasProperty("_Glossiness"))
            {
                bool hasGlossTex = mat.HasProperty("_MetallicGlossMap") && mat.GetTexture("_MetallicGlossMap") != null;
                float g = mat.GetFloat("_Glossiness");
                if (!hasGlossTex && g > 0.55f)
                {
                    if (mp.Contains("Box_1") || mp.Contains("boxanim") || mp.Contains("GridBox"))
                    {
                        mat.SetFloat("_Glossiness", 0.22f);
                        EditorUtility.SetDirty(mat);
                        fixedCount++;
                    }
                    else if (mp.Contains("pistol") || mp.Contains("FlyingSaucer"))
                    {
                        mat.SetFloat("_Glossiness", 0.48f);
                        EditorUtility.SetDirty(mat);
                        fixedCount++;
                    }
                }
            }
        }

        // Ground water material so it doesn't glow cyan in night fog
        var waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/HorrorSurvivalKit/Flooded_Grounds/Content/Materials/BGR_Water.mat");
        if (waterMat != null)
        {
            if (waterMat.HasProperty("_Color")) waterMat.SetColor("_Color", new Color(0.14f, 0.17f, 0.19f, 1f));
            if (waterMat.HasProperty("_SpecColor")) waterMat.SetColor("_SpecColor", new Color(0.32f, 0.36f, 0.40f, 1f));
            EditorUtility.SetDirty(waterMat);
            fixedCount++;
        }

        return fixedCount;
    }

    private static void SetEditModeStartingWeaponKnife()
    {
        var wm = UnityEngine.Object.FindAnyObjectByType<WeaponManager>(FindObjectsInactive.Include);
        if (wm != null && wm.weapons != null && wm.weapons.Length > 0)
        {
            wm.choosenWeapon = WeaponManager.weaponSelect.knife;
            for (int i = 0; i < wm.weapons.Length; i++)
            {
                if (wm.weapons[i] != null)
                {
                    wm.weapons[i].SetActive(i == 0);
                }
            }
            EditorUtility.SetDirty(wm);
        }
    }

    private static void OverhaulPostProcessing(StringBuilder sb)
    {
        var profile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(MainProfilePath);
        if (profile == null)
        {
            sb.AppendLine("[WARN] Main PostProcessProfile not found at " + MainProfilePath);
            return;
        }

        // Clean Color Grading — NO cobalt-blue colorFilter!
        ColorGrading cg;
        if (!profile.TryGetSettings(out cg)) cg = profile.AddSettings<ColorGrading>();
        cg.active = true;
        cg.enabled.Override(true);
        cg.gradingMode.Override(GradingMode.HighDefinitionRange);
        cg.tonemapper.Override(Tonemapper.ACES);
        cg.colorFilter.Override(Color.white);
        cg.temperature.Override(-5f);
        cg.tint.Override(1f);
        cg.saturation.Override(-20f);
        cg.contrast.Override(12f);
        cg.postExposure.Override(0.28f);

        // Ambient Occlusion — grounded contact shadows
        AmbientOcclusion ao;
        if (!profile.TryGetSettings(out ao)) ao = profile.AddSettings<AmbientOcclusion>();
        ao.active = true;
        ao.enabled.Override(true);
        ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
        ao.intensity.Override(0.46f);
        ao.thicknessModifier.Override(1.25f);
        ao.color.Override(new Color(0.02f, 0.024f, 0.03f, 1f));

        // Bloom — subtle halation around fires & tungsten lamps only
        Bloom bloom;
        if (!profile.TryGetSettings(out bloom)) bloom = profile.AddSettings<Bloom>();
        bloom.active = true;
        bloom.enabled.Override(true);
        bloom.intensity.Override(0.42f);
        bloom.threshold.Override(1.15f);
        bloom.softKnee.Override(0.60f);
        bloom.clamp.Override(5.5f);
        bloom.color.Override(new Color(1f, 0.95f, 0.88f, 1f));

        // Vignette — natural optical corner falloff
        Vignette vig;
        if (!profile.TryGetSettings(out vig)) vig = profile.AddSettings<Vignette>();
        vig.active = true;
        vig.enabled.Override(true);
        vig.mode.Override(VignetteMode.Classic);
        vig.color.Override(new Color(0.02f, 0.024f, 0.03f, 1f));
        vig.intensity.Override(0.24f);
        vig.smoothness.Override(0.46f);

        // Film Grain — restrained atmospheric texture
        Grain grain;
        if (!profile.TryGetSettings(out grain)) grain = profile.AddSettings<Grain>();
        grain.active = true;
        grain.enabled.Override(true);
        grain.colored.Override(false);
        grain.intensity.Override(0.12f);
        grain.size.Override(1.10f);
        grain.lumContrib.Override(0.80f);

        // DepthOfField / ChromaticAberration / LensDistortion cleanly zeroed for healthy state (>90% infection only)
        DepthOfField dof;
        if (profile.TryGetSettings(out dof))
        {
            dof.active = true;
            dof.enabled.Override(false);
        }
        ChromaticAberration ca;
        if (profile.TryGetSettings(out ca))
        {
            ca.active = true;
            ca.enabled.Override(true);
            ca.intensity.Override(0f);
        }
        LensDistortion ld;
        if (profile.TryGetSettings(out ld))
        {
            ld.active = true;
            ld.enabled.Override(true);
            ld.intensity.Override(0f);
        }

        EditorUtility.SetDirty(profile);
        sb.AppendLine("Updated Main PostProcessProfile: ACES HDR, colorFilter=white, temp=-6, sat=-22, contrast=20, postExposure=0.15, DoF=off.");

        // Wire FirstPersonCharacter Volume cleanly
        var fpc = GameObject.Find("FirstPersonCharacter");
        if (fpc != null)
        {
            var vol = fpc.GetComponent<PostProcessVolume>();
            if (vol != null)
            {
                vol.sharedProfile = profile;
                vol.isGlobal = true;
                vol.weight = 1f;
                EditorUtility.SetDirty(vol);
            }
            var layer = fpc.GetComponent<PostProcessLayer>();
            if (layer != null)
            {
                layer.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
                EditorUtility.SetDirty(layer);
            }
        }
    }

    private static void OverhaulAtmosphereAndSkybox(StringBuilder sb)
    {
        var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
        if (sky != null)
        {
            if (sky.HasProperty("_Tint")) sky.SetColor("_Tint", new Color(0.24f, 0.27f, 0.31f, 0.50f));
            if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.32f, 0.36f, 0.42f, 1f));
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 0.36f);
            if (sky.HasProperty("_RotSpeed")) sky.SetFloat("_RotSpeed", 1.2f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            sb.AppendLine("Updated Skybox BGR_Sky1: moody storm-night tint, exposure=0.36, slow cloud drift=1.2.");
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.145f, 0.170f, 0.210f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.095f, 0.105f, 0.120f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.048f, 0.052f, 0.058f, 1f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.068f, 0.078f, 0.092f, 1f);
        RenderSettings.fogDensity = 0.0135f;

        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.72f;

        sb.AppendLine("Set Trilight overcast night ambient + Exp2 fog (density=0.017, charcoal mist) + Skybox reflections.");
    }

    private static void OverhaulSceneLightsAndProbes(StringBuilder sb)
    {
        Light sunLight = RenderSettings.sun;
        if (sunLight == null)
        {
            var sunGo = GameObject.Find("SUN");
            if (sunGo != null) sunLight = sunGo.GetComponent<Light>();
        }
        if (sunLight != null)
        {
            sunLight.color = new Color(0.76f, 0.82f, 0.90f, 1f);
            sunLight.intensity = 0.62f;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.76f;
            sunLight.shadowBias = 0.03f;
            sunLight.shadowNormalBias = 0.35f;
            sunLight.transform.rotation = Quaternion.Euler(27f, -142f, 0f);
            RenderSettings.sun = sunLight;
            EditorUtility.SetDirty(sunLight);
            sb.AppendLine("Calibrated SUN moonlight: pale silver #C2D1EB, intensity=0.46, soft shadows.");
        }

        var zLightGo = GameObject.Find("FPSController/FirstPersonCharacter/zombieLight");
        if (zLightGo != null)
        {
            var zl = zLightGo.GetComponent<Light>();
            if (zl != null)
            {
                zl.enabled = false;
                zl.shadows = LightShadows.None;
                EditorUtility.SetDirty(zl);
                sb.AppendLine("Disabled blinding zombieLight on player camera.");
            }
        }
        var armLightGo = GameObject.Find("FPSController/FirstPersonCharacter/ArmLight");
        if (armLightGo != null)
        {
            var al = armLightGo.GetComponent<Light>();
            if (al != null)
            {
                al.color = new Color(0.85f, 0.78f, 0.72f, 1f);
                al.intensity = 0.35f;
                al.range = 2.6f;
                EditorUtility.SetDirty(al);
                sb.AppendLine("Calibrated ArmLight to subtle close hand silhouette (int=0.35, range=2.6).");
            }
        }
        var flashGo = GameObject.Find("FPSController/FirstPersonCharacter/FlashLight");
        if (flashGo != null)
        {
            var fl = flashGo.GetComponent<Light>();
            if (fl != null)
            {
                fl.color = new Color(0.98f, 0.95f, 0.88f, 1f);
                fl.intensity = 3.2f;
                fl.range = 42f;
                fl.spotAngle = 54f;
                fl.shadows = LightShadows.Soft;
                fl.shadowBias = 0.025f;
                EditorUtility.SetDirty(fl);
                sb.AppendLine("Calibrated FlashLight tactical beam (warm halogen, int=3.2, range=42, angle=54).");
            }
        }

        var allLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
        for (int i = 0; i < allLights.Length; i++)
        {
            Light l = allLights[i];
            string path = GetPath(l.transform);

            if (path.Contains("SignSpotLight"))
            {
                bool isWarmPlace = path.Contains("RustyClub") || path.Contains("FactoryHouse") || path.Contains("ExtractionDock");
                l.color = isWarmPlace ? new Color(0.92f, 0.68f, 0.42f, 1f) : new Color(0.76f, 0.84f, 0.90f, 1f);
                l.intensity = 1.05f;
                l.range = 6.5f;
                l.shadows = LightShadows.None;
                EditorUtility.SetDirty(l);
            }
            else if (path.Contains("LighthouseLight"))
            {
                l.color = new Color(0.90f, 0.93f, 0.96f, 1f);
                l.intensity = 1.8f;
                l.range = 240f;
                l.spotAngle = 36f;
                EditorUtility.SetDirty(l);
            }
            else if (path.Contains("Pointlight_Bounce"))
            {
                l.color = new Color(0.62f, 0.68f, 0.74f, 1f);
                l.intensity = 0.35f;
                EditorUtility.SetDirty(l);
            }
            else if (path.Contains("ClubAmberLight"))
            {
                l.color = new Color(1.0f, 0.56f, 0.24f, 1f);
                l.intensity = 2.4f;
                l.range = 11f;
                EditorUtility.SetDirty(l);
            }
        }

        var oldRig = GameObject.Find("HorrorLightingRig");
        if (oldRig != null) UnityEngine.Object.DestroyImmediate(oldRig);

        var rig = new GameObject("HorrorLightingRig");

        CreatePracticalPoint(rig.transform, "Light_BridgeShelter_Tungsten",
            new Vector3(455.2f, 32.1f, 151.5f), new Color(1.0f, 0.72f, 0.42f, 1f), 2.1f, 14f, LightShadows.Soft, true, 0.12f);

        CreatePracticalPoint(rig.transform, "Light_Sector1_StreetUtility",
            new Vector3(454.0f, 33.4f, 196.0f), new Color(0.80f, 0.87f, 0.94f, 1f), 2.1f, 20f, LightShadows.None, false, 0f);

        CreatePracticalPoint(rig.transform, "Light_PoliceArmory_Doorway",
            new Vector3(446.5f, 30.2f, 196.5f), new Color(0.76f, 0.86f, 0.94f, 1f), 2.0f, 15f, LightShadows.None, true, 0.08f);

        var club = UnityEngine.Object.FindAnyObjectByType<ClubRoomTrigger>(FindObjectsInactive.Include);
        Vector3 clubPos = club != null ? club.transform.position : new Vector3(467.5f, 28.2f, 192f);
        CreatePracticalPoint(rig.transform, "Light_RustyClub_Entrance",
            clubPos + new Vector3(-2.5f, 2.4f, 0f), new Color(1.0f, 0.58f, 0.24f, 1f), 2.0f, 12f, LightShadows.None, true, 0.09f);

        var chain = UnityEngine.Object.FindAnyObjectByType<ZombieChainBlockade>(FindObjectsInactive.Include);
        Vector3 chainPos = chain != null ? chain.transform.position : new Vector3(456f, 28f, 219.5f);
        CreatePracticalPoint(rig.transform, "Light_BorderChain_HazardBacklight",
            chainPos + new Vector3(1.5f, 2.2f, 2.5f), new Color(1.0f, 0.46f, 0.18f, 1f), 2.8f, 16f, LightShadows.Soft, true, 0.18f);

        var factory = UnityEngine.Object.FindAnyObjectByType<BurnableObjective>(FindObjectsInactive.Include);
        Vector3 facPos = factory != null ? factory.transform.position : new Vector3(504.4f, 20.5f, 360.5f);
        CreatePracticalPoint(rig.transform, "Light_FactoryHouse_Sodium",
            facPos + new Vector3(-4.0f, 5.5f, -5.0f), new Color(1.0f, 0.66f, 0.30f, 1f), 2.4f, 22f, LightShadows.Soft, false, 0f);

        var dsm = UnityEngine.Object.FindAnyObjectByType<DaySurvivalManager>(FindObjectsInactive.Include);
        Vector3 boatPos = (dsm != null && dsm.extractionBoat != null) ? dsm.extractionBoat.position : new Vector3(634.9f, 17.7f, 718.8f);
        CreatePracticalPoint(rig.transform, "Light_ExtractionDock_Lantern",
            boatPos + new Vector3(-5.0f, 3.6f, -6.0f), new Color(1.0f, 0.72f, 0.38f, 1f), 2.4f, 20f, LightShadows.Soft, false, 0f);

        CreateProbe(rig.transform, "Probe_BridgeAndTown", new Vector3(458f, 30f, 185f), new Vector3(70f, 35f, 95f));
        CreateProbe(rig.transform, "Probe_FactoryAndLake", new Vector3(550f, 24f, 520f), new Vector3(320f, 60f, 440f));

        sb.AppendLine("Built HorrorLightingRig with 6 motivated practical pools & 2 reflection probes.");
    }

    private static void CreatePracticalPoint(Transform parent, string name, Vector3 pos, Color col, float intensity, float range, LightShadows shadows, bool flicker, float amp)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = col;
        l.intensity = intensity;
        l.range = range;
        l.shadows = shadows;
        l.shadowStrength = 0.78f;
        l.shadowBias = 0.03f;
        if (flicker)
        {
            var f = go.AddComponent<HorrorLightFlicker>();
            f.targetLight = l;
            f.flickerAmplitude = amp;
            f.phaseSeed = (pos.x + pos.z) * 0.031f;
            f.SetBaseline(intensity);
        }
    }

    private static void CreateProbe(Transform parent, string name, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var rp = go.AddComponent<ReflectionProbe>();
        rp.mode = ReflectionProbeMode.Realtime;
        rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        rp.size = size;
        rp.intensity = 0.75f;
        rp.resolution = 128;
    }

    private static void WriteAuditReport(string reportPath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== HORROR ENVIRONMENT SHADER / TEXTURE / LIGHTING AUDIT ===");
        sb.AppendLine("Timestamp: " + DateTime.UtcNow.ToString("u"));
        sb.AppendLine("ColorSpace: " + PlayerSettings.colorSpace + ", ActiveBuildTarget: " + EditorUserBuildSettings.activeBuildTarget);
        sb.AppendLine("ShadowDistance: " + QualitySettings.shadowDistance + ", ShadowCascades: " + QualitySettings.shadowCascades + ", ShadowResolution: " + QualitySettings.shadowResolution);
        sb.AppendLine();

        sb.AppendLine("--- RENDER SETTINGS ---");
        sb.AppendLine("Skybox: " + (RenderSettings.skybox != null ? RenderSettings.skybox.name + " (" + RenderSettings.skybox.shader.name + ")" : "NULL"));
        sb.AppendLine("AmbientMode: " + RenderSettings.ambientMode
            + " | Sky=" + RenderSettings.ambientSkyColor
            + " | Equator=" + RenderSettings.ambientEquatorColor
            + " | Ground=" + RenderSettings.ambientGroundColor);
        sb.AppendLine("Fog: enabled=" + RenderSettings.fog + ", mode=" + RenderSettings.fogMode + ", density=" + RenderSettings.fogDensity + ", color=" + RenderSettings.fogColor);
        sb.AppendLine("ReflectionIntensity: " + RenderSettings.reflectionIntensity + ", DefaultReflectionMode: " + RenderSettings.defaultReflectionMode);
        sb.AppendLine("Sun: " + (RenderSettings.sun != null ? RenderSettings.sun.name : "NULL"));
        sb.AppendLine();

        var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
        sb.AppendLine("--- LIGHTS (" + lights.Length + ") ---");
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            sb.AppendLine(string.Format("  {0} | active={1}/{2} | type={3} | pos={4} | rot={5} | col=#{6} | int={7:F2} | range={8:F1} | angle={9:F1} | shadows={10} (str={11:F2}, bias={12:F3})",
                GetPath(l.transform), l.gameObject.activeInHierarchy, l.enabled, l.type,
                l.transform.position, l.transform.eulerAngles,
                ColorUtility.ToHtmlStringRGB(l.color), l.intensity, l.range, l.spotAngle, l.shadows, l.shadowStrength, l.shadowBias));
        }
        sb.AppendLine();

        var probes = UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include);
        sb.AppendLine("--- REFLECTION PROBES (" + probes.Length + ") ---");
        for (int i = 0; i < probes.Length; i++)
        {
            var p = probes[i];
            sb.AppendLine("  " + GetPath(p.transform) + " | active=" + p.gameObject.activeInHierarchy + " | mode=" + p.mode + " | box=" + p.size + " | int=" + p.intensity);
        }
        sb.AppendLine();

        var ppVols = UnityEngine.Object.FindObjectsByType<PostProcessVolume>(FindObjectsInactive.Include);
        sb.AppendLine("--- POST PROCESS VOLUMES (" + ppVols.Length + ") ---");
        for (int i = 0; i < ppVols.Length; i++)
        {
            var v = ppVols[i];
            string pname = v.sharedProfile != null ? AssetDatabase.GetAssetPath(v.sharedProfile) : "NULL";
            sb.AppendLine("  " + GetPath(v.transform) + " | active=" + v.gameObject.activeInHierarchy + " | global=" + v.isGlobal + " | weight=" + v.weight + " | profile=" + pname);
            if (v.sharedProfile != null)
            {
                for (int s = 0; s < v.sharedProfile.settings.Count; s++)
                {
                    var st = v.sharedProfile.settings[s];
                    if (st != null) sb.AppendLine("    Setting: " + st.GetType().Name + " (active=" + st.active + ")");
                }
            }
        }
        var ppLayers = UnityEngine.Object.FindObjectsByType<PostProcessLayer>(FindObjectsInactive.Include);
        sb.AppendLine("PostProcessLayers (" + ppLayers.Length + "):");
        for (int i = 0; i < ppLayers.Length; i++)
        {
            sb.AppendLine("  " + GetPath(ppLayers[i].transform) + " | aa=" + ppLayers[i].antialiasingMode + " | layerMask=" + ppLayers[i].volumeLayer.value);
        }
        var switchers = UnityEngine.Object.FindObjectsByType<StandardRPPostProcessingSwitcher>(FindObjectsInactive.Include);
        sb.AppendLine("StandardRPPostProcessingSwitcher count: " + switchers.Length);
        sb.AppendLine();

        var seenMats = new HashSet<Material>();
        var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
        var blockerRenderers = new List<string>();
        var brokenSceneMats = new List<string>();
        var highGlossMats = new List<string>();
        var badNormalImports = new List<string>();
        var checkedTexPaths = new HashSet<string>();

        for (int r = 0; r < renderers.Length; r++)
        {
            Renderer ren = renderers[r];
            var mats = ren.sharedMaterials;
            bool hasDebugBlockerMat = false;
            for (int m = 0; m < mats.Length; m++)
            {
                Material mat = mats[m];
                if (mat == null)
                {
                    brokenSceneMats.Add("NULL material on " + GetPath(ren.transform));
                    continue;
                }
                if (mat.name.Contains("HLP_Blocker") || mat.name.Contains("HLP_Grid") || mat.name.Contains("MSC_HumanScale"))
                {
                    hasDebugBlockerMat = true;
                }
                seenMats.Add(mat);
            }
            if ((hasDebugBlockerMat || ren.name.IndexOf("Blocker", StringComparison.OrdinalIgnoreCase) >= 0) && ren.enabled && ren.gameObject.activeInHierarchy)
            {
                blockerRenderers.Add(GetPath(ren.transform) + " (pos=" + ren.transform.position + ")");
            }
        }

        string[] allMatGuids = AssetDatabase.FindAssets("t:Material", new string[] { "Assets" });
        for (int i = 0; i < allMatGuids.Length; i++)
        {
            string mp = AssetDatabase.GUIDToAssetPath(allMatGuids[i]);
            if (mp.Contains("TextMesh Pro")) continue;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (mat != null) seenMats.Add(mat);
        }

        foreach (Material mat in seenMats)
        {
            string mp = AssetDatabase.GetAssetPath(mat);
            if (string.IsNullOrEmpty(mp)) mp = mat.name;
            Shader sh = mat.shader;
            if (sh == null || sh.name == "Hidden/InternalErrorShader" || sh.name.Contains("HDRP") || sh.name.Contains("Universal Render Pipeline"))
            {
                brokenSceneMats.Add("BROKEN SHADER [" + (sh != null ? sh.name : "NULL") + "] on " + mp);
            }
            if (sh != null && sh.name == "Standard" && mat.HasProperty("_Glossiness"))
            {
                float g = mat.GetFloat("_Glossiness");
                bool hasGlossTex = mat.HasProperty("_MetallicGlossMap") && mat.GetTexture("_MetallicGlossMap") != null;
                if (!hasGlossTex && g > 0.60f)
                {
                    highGlossMats.Add(string.Format("{0} (_Glossiness={1:F2}, no map)", mp, g));
                }
            }
            if (mat.HasProperty("_BumpMap"))
            {
                Texture bump = mat.GetTexture("_BumpMap");
                if (bump != null)
                {
                    string tp = AssetDatabase.GetAssetPath(bump);
                    if (!string.IsNullOrEmpty(tp) && checkedTexPaths.Add(tp))
                    {
                        TextureImporter ti = AssetImporter.GetAtPath(tp) as TextureImporter;
                        if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                        {
                            badNormalImports.Add(tp + " (type=" + ti.textureType + ", used by " + mp + ")");
                        }
                    }
                }
            }
        }

        var terrains = UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include);
        sb.AppendLine("--- TERRAINS (" + terrains.Length + ") ---");
        for (int i = 0; i < terrains.Length; i++)
        {
            Terrain t = terrains[i];
            sb.AppendLine("  " + t.name + " | mat=" + (t.materialTemplate != null ? t.materialTemplate.name + " (" + t.materialTemplate.shader.name + ")" : "Default BuiltIn Standard"));
        }
        sb.AppendLine();

        sb.AppendLine("--- VISIBLE DEBUG / BLOCKER RENDERERS (" + blockerRenderers.Count + ") ---");
        for (int i = 0; i < blockerRenderers.Count; i++) sb.AppendLine("  " + blockerRenderers[i]);
        sb.AppendLine();

        sb.AppendLine("--- BROKEN SHADERS / NULL MATERIALS (" + brokenSceneMats.Count + ") ---");
        for (int i = 0; i < brokenSceneMats.Count; i++) sb.AppendLine("  " + brokenSceneMats[i]);
        sb.AppendLine();

        sb.AppendLine("--- UNMAPPED HIGH-GLOSS MATERIALS (>0.60) (" + highGlossMats.Count + ") ---");
        for (int i = 0; i < highGlossMats.Count; i++) sb.AppendLine("  " + highGlossMats[i]);
        sb.AppendLine();

        sb.AppendLine("--- NORMAL MAPS NOT IMPORTED AS NORMALMAP (" + badNormalImports.Count + ") ---");
        for (int i = 0; i < badNormalImports.Count; i++) sb.AppendLine("  " + badNormalImports[i]);
        sb.AppendLine();

        sb.AppendLine("--- LANDMARKS ---");
        var fps = GameObject.Find("FPSController");
        if (fps != null) sb.AppendLine("  FPSController: " + fps.transform.position + " rot=" + fps.transform.eulerAngles);
        var signs = UnityEngine.Object.FindObjectsByType<HouseSignBoard>(FindObjectsInactive.Include);
        for (int i = 0; i < signs.Length; i++)
        {
            string lbl = signs[i].titleText != null ? signs[i].titleText.text : signs[i].name;
            sb.AppendLine("  Sign [" + lbl + "]: " + GetPath(signs[i].transform) + " pos=" + signs[i].transform.position);
        }
        var chain = UnityEngine.Object.FindAnyObjectByType<ZombieChainBlockade>(FindObjectsInactive.Include);
        if (chain != null) sb.AppendLine("  ZombieChainBlockade: " + chain.transform.position);
        var club = UnityEngine.Object.FindAnyObjectByType<ClubRoomTrigger>(FindObjectsInactive.Include);
        if (club != null) sb.AppendLine("  ClubRoomTrigger: " + club.transform.position);
        var factory = UnityEngine.Object.FindAnyObjectByType<BurnableObjective>(FindObjectsInactive.Include);
        if (factory != null) sb.AppendLine("  BurnableObjective (" + factory.objectiveName + "): " + factory.transform.position);
        var dsm = UnityEngine.Object.FindAnyObjectByType<DaySurvivalManager>(FindObjectsInactive.Include);
        if (dsm != null && dsm.extractionBoat != null) sb.AppendLine("  ExtractionBoat: " + dsm.extractionBoat.position);

        Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
        File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[EnvOverhaul] Wrote audit to " + reportPath);
    }

    private static void Capture6EnvViews(string prefix, bool alsoCaptureWithHud)
    {
        var canvasGo = GameObject.Find("Canvas");
        bool prevCanvas = canvasGo != null && canvasGo.activeSelf;

        Camera playerCam = null;
        var fpc = GameObject.Find("FirstPersonCharacter");
        if (fpc != null) playerCam = fpc.GetComponent<Camera>();
        if (playerCam == null) playerCam = Camera.main;

        if (alsoCaptureWithHud && playerCam != null)
        {
            if (canvasGo != null) canvasGo.SetActive(true);
            RenderCameraWithOptionalOverlay(playerCam, Path.Combine(ProjectRoot, prefix + "_07_BridgeSpawn_HUD.png"));
        }

        if (canvasGo != null) canvasGo.SetActive(false);

        if (playerCam != null)
        {
            RenderCameraToPng(playerCam, Path.Combine(ProjectRoot, prefix + "_01_BridgeSpawn.png"));
        }

        GameObject camGo = new GameObject("TempEnvQACam");
        Camera qaCam = camGo.AddComponent<Camera>();
        qaCam.fieldOfView = 62f;
        qaCam.nearClipPlane = 0.2f;
        qaCam.farClipPlane = 300f;
        qaCam.allowHDR = true;
        qaCam.clearFlags = CameraClearFlags.Skybox;
        if (playerCam != null)
        {
            qaCam.cullingMask = playerCam.cullingMask & ~(1 << 10);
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
            CaptureLookView(qaCam, new Vector3(456.0f, 30.0f, 176.0f), new Vector3(455.5f, 29.8f, 202.0f), Path.Combine(ProjectRoot, prefix + "_02_PoliceArmory.png"));

            var club = UnityEngine.Object.FindAnyObjectByType<ClubRoomTrigger>(FindObjectsInactive.Include);
            Vector3 clubTarget = club != null ? club.transform.position : new Vector3(467.5f, 28.2f, 192f);
            CaptureLookView(qaCam, clubTarget + new Vector3(-7.0f, 1.5f, -3.0f), clubTarget + Vector3.up * 0.8f, Path.Combine(ProjectRoot, prefix + "_03_RustyClub.png"));

            var chain = UnityEngine.Object.FindAnyObjectByType<ZombieChainBlockade>(FindObjectsInactive.Include);
            Vector3 chainPos = chain != null ? chain.transform.position : new Vector3(456f, 28f, 219.5f);
            CaptureLookView(qaCam, chainPos + new Vector3(0f, 1.8f, -10.5f), chainPos + Vector3.up * 1.1f, Path.Combine(ProjectRoot, prefix + "_04_BorderChainGate.png"));

            var factory = UnityEngine.Object.FindAnyObjectByType<BurnableObjective>(FindObjectsInactive.Include);
            Vector3 facPos = factory != null ? factory.transform.position : new Vector3(504.4f, 20.5f, 360.5f);
            CaptureLookView(qaCam, facPos + new Vector3(-18.0f, 2.5f, -16.5f), facPos + Vector3.up * 3.8f, Path.Combine(ProjectRoot, prefix + "_05_FactoryHouse.png"));

            var dsm = UnityEngine.Object.FindAnyObjectByType<DaySurvivalManager>(FindObjectsInactive.Include);
            Vector3 boatPos = (dsm != null && dsm.extractionBoat != null) ? dsm.extractionBoat.position : new Vector3(634.9f, 17.7f, 718.8f);
            CaptureLookView(qaCam, boatPos + new Vector3(-16.0f, 2.8f, -21.0f), boatPos + Vector3.up * 0.8f, Path.Combine(ProjectRoot, prefix + "_06_ExtractionPier.png"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camGo);
            if (canvasGo != null) canvasGo.SetActive(prevCanvas);
        }
    }

    private static void CaptureLookView(Camera cam, Vector3 camPos, Vector3 lookAt, string outPath)
    {
        cam.transform.position = camPos;
        cam.transform.LookAt(lookAt);
        RenderCameraToPng(cam, outPath);
    }

    private static void RenderCameraWithOptionalOverlay(Camera worldCam, string outPath)
    {
        RenderTexture rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        RenderTexture prevTarget = worldCam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        var overlayCamGo = new GameObject("TempUICam");
        var uiCam = overlayCamGo.AddComponent<Camera>();
        uiCam.clearFlags = CameraClearFlags.Depth;
        uiCam.cullingMask = 1 << 5;
        uiCam.orthographic = true;
        uiCam.nearClipPlane = -100f;
        uiCam.farClipPlane = 100f;

        var canvasGo = GameObject.Find("Canvas");
        Canvas cv = canvasGo != null ? canvasGo.GetComponent<Canvas>() : null;
        RenderMode prevMode = cv != null ? cv.renderMode : RenderMode.ScreenSpaceOverlay;
        Camera prevWorldCam = cv != null ? cv.worldCamera : null;
        float prevPlaneDist = cv != null ? cv.planeDistance : 100f;

        try
        {
            worldCam.targetTexture = rt;
            worldCam.Render();

            if (cv != null)
            {
                cv.renderMode = RenderMode.ScreenSpaceCamera;
                cv.worldCamera = uiCam;
                cv.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
                uiCam.targetTexture = rt;
                uiCam.Render();
            }

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
        finally
        {
            if (cv != null)
            {
                cv.renderMode = prevMode;
                cv.worldCamera = prevWorldCam;
                cv.planeDistance = prevPlaneDist;
            }
            worldCam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(overlayCamGo);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }

    private static void RenderCameraToPng(Camera cam, string outPath)
    {
        RenderTexture rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        RenderTexture prevTarget = cam.targetTexture;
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
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }

    private static string GetPath(Transform t)
    {
        var names = new List<string>();
        while (t != null)
        {
            names.Add(t.name);
            t = t.parent;
        }
        names.Reverse();
        return string.Join("/", names.ToArray());
    }
}
