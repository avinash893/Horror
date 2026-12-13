using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ProjectStructureOrganizer
{
    private static int errors = 0;

    [MenuItem("Tools/Organize Project Structure")]
    public static void Run()
    {
        errors = 0;
        Debug.Log("[Reorg] Starting headless Unity project structure organization...");

        try
        {
            EnsureFolder("Assets", "Audio");
            EnsureFolder("Assets/Audio", "Music");
            EnsureFolder("Assets", "UI");
            EnsureFolder("Assets/UI", "Sprites");
            EnsureFolder("Assets/UI", "Materials");
            EnsureFolder("Assets/UI", "Minimap");
            EnsureFolder("Assets", "ThirdParty");
            AssetDatabase.Refresh();

            // 1. Consolidate active scenes at Assets/Scenes/
            MoveAssetSafe("Assets/Scenes/MyScenes/HorrorScene.unity", "Assets/Scenes/HorrorScene.unity");
            MoveAssetSafe("Assets/Scenes/MyScenes/HorrorScene", "Assets/Scenes/HorrorScene");

            // 2. Move project C# scripts to Assets/Scripts/
            MoveAssetSafe("Assets/Scenes/Horror Survival 2022/Assets/Scripts", "Assets/Scripts");

            // 3. Move remaining Horror Survival 2022 kit assets into Assets/ThirdParty/HorrorSurvivalKit/
            MoveAssetSafe("Assets/Scenes/Horror Survival 2022/Assets", "Assets/ThirdParty/HorrorSurvivalKit");

            // 4. Move third-party packs into Assets/ThirdParty/
            string[] thirdPartyPacks = new string[]
            {
                "AutoLOD",
                "BloodDecalsAndEffects",
                "Ciconia Studio",
                "Deadly Kombat Free version",
                "free horror ambience 2",
                "Horror Elements",
                "Smacks-And-Scuffles_Pack01",
                "Tybug Studios",
                "UnityTechnologies"
            };
            foreach (string pack in thirdPartyPacks)
            {
                MoveAssetSafe("Assets/" + pack, "Assets/ThirdParty/" + pack);
            }

            // 5. Move active music out of Assets/Scenes/
            MoveAssetSafe("Assets/Scenes/11L-create_a_horror_game-1743585859339.mp3", "Assets/Audio/Music/11L-create_a_horror_game-1743585859339.mp3");
            MoveAssetSafe("Assets/Scenes/i_want_a_horror_intr.mp3", "Assets/Audio/Music/i_want_a_horror_intr.mp3");

            // 6. Consolidate active UI sprites, materials, and minimap assets under Assets/UI/
            MoveAssetSafe("Assets/UI/RE_Bar_Fill.png", "Assets/UI/Sprites/RE_Bar_Fill.png");
            MoveAssetSafe("Assets/UI/RE_Minimap_Border.png", "Assets/UI/Sprites/RE_Minimap_Border.png");
            MoveAssetSafe("Assets/UI/RE_Panel_BG.png", "Assets/UI/Sprites/RE_Panel_BG.png");
            MoveAssetSafe("Assets/Textures/UI/MenuLeftGradient.png", "Assets/UI/Sprites/MenuLeftGradient.png");
            MoveAssetSafe("Assets/Textures/UI/TacticalPlayerArrow.png", "Assets/UI/Sprites/TacticalPlayerArrow.png");
            MoveAssetSafe("Assets/Scenes/Untitled Project 1.jpg", "Assets/UI/Sprites/Untitled Project 1.jpg");
            MoveAssetSafe("Assets/Scenes/mainscreenname.png", "Assets/UI/Sprites/mainscreenname.png");

            MoveAssetSafe("Assets/Materials/UI_Clean_TMP.mat", "Assets/UI/Materials/UI_Clean_TMP.mat");

            MoveAssetSafe("Assets/Minimap/CheckpointIcon.png", "Assets/UI/Minimap/CheckpointIcon.png");
            MoveAssetSafe("Assets/Minimap/MinimapMask.png", "Assets/UI/Minimap/MinimapMask.png");
            MoveAssetSafe("Assets/Minimap/MinimapRT.renderTexture", "Assets/UI/Minimap/MinimapRT.renderTexture");

            // 7. Delete unreferenced junk & foreign debris (verified 0 references in active scenes)
            string[] toDelete = new string[]
            {
                "Assets/THE_NIGHT_SHIFT_ASSETS",
                "Assets/Generated",
                "Assets/Scenes 1",
                "Assets/Scenes/Horror_Axe",
                "Assets/Scenes/Horror_Axe.unity",
                "Assets/Scenes/SampleScene.unity",
                "Assets/Scenes/LoadingSreen.unity",
                "Assets/Scenes/gameoverscreen.jpg",
                "Assets/Scenes/Screenshot 2024-12-11 014515.png",
                "Assets/Audio/Dialogue/02_captain_club.wav",
                "Assets/UI/AAA_Bar_Fill.png",
                "Assets/UI/AAA_Bar_Track.png",
                "Assets/UI/AAA_Card_BG.png",
                "Assets/UI/Bar_Fill.png",
                "Assets/UI/Bar_Track.png",
                "Assets/UI/Card_BG.png",
                "Assets/UI/RE_Bar_Track.png",
                "Assets/Minimap/PlayerArrow.png",
                "Assets/Minimap/MinimapBorder.png",
                "Assets/Scenes/Horror Survival 2022/ProjectSettings"
            };
            foreach (string path in toDelete)
            {
                DeleteAssetSafe(path);
            }

            // 8. Delete empty leftover folders
            DeleteIfEmptyFolder("Assets/Scenes/MyScenes");
            DeleteIfEmptyFolder("Assets/Scenes/Horror Survival 2022");
            DeleteIfEmptyFolder("Assets/Textures/UI");
            DeleteIfEmptyFolder("Assets/Textures");
            DeleteIfEmptyFolder("Assets/Minimap");
            DeleteIfEmptyFolder("Assets/Materials");
        }
        catch (Exception ex)
        {
            Debug.LogError("[Reorg] Exception: " + ex);
            errors++;
        }

        // 9. Update EditorBuildSettings.scenes cleanly
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/HorrorScene.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/EndScreen.unity", true)
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (errors > 0)
        {
            Debug.LogError("[Reorg] Completed with " + errors + " error(s).");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
        else
        {
            Debug.Log("[Reorg] Project structure organization succeeded cleanly with 0 errors.");
        }
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string full = parent + "/" + folderName;
        if (!AssetDatabase.IsValidFolder(full))
        {
            string guid = AssetDatabase.CreateFolder(parent, folderName);
            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogError("[Reorg] Failed to create folder: " + full);
                errors++;
            }
        }
    }

    private static bool AssetExistsOnDisk(string assetPath)
    {
        return File.Exists(assetPath) || Directory.Exists(assetPath);
    }

    private static void MoveAssetSafe(string src, string dst)
    {
        if (!AssetExistsOnDisk(src))
        {
            if (AssetExistsOnDisk(dst))
            {
                Debug.Log("[Reorg] Already moved: " + dst);
            }
            else
            {
                Debug.Log("[Reorg] Skip missing source: " + src);
            }
            return;
        }

        string err = AssetDatabase.MoveAsset(src, dst);
        if (!string.IsNullOrEmpty(err))
        {
            Debug.LogError("[Reorg] MoveAsset FAILED (" + src + " -> " + dst + "): " + err);
            errors++;
        }
        else
        {
            Debug.Log("[Reorg] Moved: " + src + " -> " + dst);
        }
    }

    private static void DeleteAssetSafe(string path)
    {
        if (!AssetExistsOnDisk(path)) return;
        if (!AssetDatabase.DeleteAsset(path))
        {
            Debug.LogError("[Reorg] DeleteAsset FAILED: " + path);
            errors++;
        }
        else
        {
            Debug.Log("[Reorg] Deleted: " + path);
        }
    }

    private static void DeleteIfEmptyFolder(string folderPath)
    {
        if (!Directory.Exists(folderPath)) return;
        string[] entries = Directory.GetFileSystemEntries(folderPath);
        bool onlyMetaOrEmpty = true;
        foreach (string e in entries)
        {
            if (!e.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
            {
                onlyMetaOrEmpty = false;
                break;
            }
        }
        if (onlyMetaOrEmpty)
        {
            AssetDatabase.DeleteAsset(folderPath);
            Debug.Log("[Reorg] Removed empty folder: " + folderPath);
        }
    }
}
