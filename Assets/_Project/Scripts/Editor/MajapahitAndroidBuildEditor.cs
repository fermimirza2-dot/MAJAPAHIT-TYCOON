#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using System;
using System.IO;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

/// <summary>
/// Import rules for PNGs under Assets/_Project/Art/:
///   Characters/ & Buildings/  → Sprite, Bottom pivot
///   UI/ & Icons/ (and others) → Sprite, Center pivot
///   All                       → no mipmaps, ASTC 6x6 on Android
/// Rules are applied on first import so artists can still hand-tune a texture later.
/// Use "Majapahit Tycoon/4b. Reapply Art Import Rules" to force them on every PNG again.
/// </summary>
public class MajapahitArtImportPostprocessor : AssetPostprocessor
{
    public const string ART_ROOT = "Assets/_Project/Art/";
    internal static bool forceReapply;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(ART_ROOT, StringComparison.Ordinal)) return;
        if (!assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return;

        TextureImporter importer = assetImporter as TextureImporter;
        if (importer == null) return;
        if (!importer.importSettingsMissing && !forceReapply) return;

        ApplyRules(importer, assetPath);
    }

    public static bool UsesBottomPivot(string path)
    {
        if (path.IndexOf("/Characters/NPC/", StringComparison.OrdinalIgnoreCase) >= 0) return false; // UI portraits
        if (path.IndexOf("/Characters/Rigs/", StringComparison.OrdinalIgnoreCase) >= 0) return false; // rig parts rotate about their centre offsets
        return path.IndexOf("/Characters/", StringComparison.OrdinalIgnoreCase) >= 0 ||
               path.IndexOf("/Buildings/", StringComparison.OrdinalIgnoreCase) >= 0 ||
               path.IndexOf("/Environment/Props/", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// World scale of the Gemini art pack (sheets ~250px per asset): heroes ≈ 1.7 units tall, monsters ≈ 1.5,
    /// bosses ≈ 2.6, buildings ≈ 3.5 units wide. UI icons keep 100 (PPU does not affect UI Images).
    /// </summary>
    public static float GetPixelsPerUnit(string path)
    {
        if (path.IndexOf("/Characters/Heroes/", StringComparison.OrdinalIgnoreCase) >= 0) return 170f;
        if (path.IndexOf("/Characters/Monsters/", StringComparison.OrdinalIgnoreCase) >= 0) return 165f;
        if (path.IndexOf("/Characters/Bosses/", StringComparison.OrdinalIgnoreCase) >= 0) return 115f;
        if (path.IndexOf("/Buildings/", StringComparison.OrdinalIgnoreCase) >= 0) return 115f;
        if (path.IndexOf("/Environment/Props/", StringComparison.OrdinalIgnoreCase) >= 0) return 160f; // props ≈ 1-2 units, below the buildings
        return 100f;
    }

    /// <summary>
    /// 9-slice borders (left, bottom, right, top in pixels) for the UI kit, as fractions of the sprite's own size so a
    /// re-generated kit at a higher resolution keeps working. Zero for everything that is not stretched.
    /// </summary>
    public static Vector4 GetSpriteBorder(string path, int w, int h)
    {
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        if (!name.StartsWith("Kit_", StringComparison.Ordinal)) return Vector4.zero;
        float m = Mathf.Min(w, h);
        if (name.StartsWith("Kit_Btn_", StringComparison.Ordinal)) return B(0.42f * h, 0.40f * h, 0.42f * h, 0.40f * h);
        if (name.StartsWith("Kit_BarFill_", StringComparison.Ordinal)) return B(0.06f * w, 0.40f * h, 0.06f * w, 0.40f * h);
        switch (name)
        {
            case "Kit_MainPanel": return B(0.17f * m, 0.17f * m, 0.17f * m, 0.17f * m);
            case "Kit_PopupWindow": return B(0.16f * m, 0.16f * m, 0.16f * m, 0.30f * h);
            case "Kit_CardFrame": return B(0.16f * m, 0.16f * m, 0.16f * m, 0.16f * m);
            case "Kit_TitleBar": return B(0.14f * w, 0.40f * h, 0.14f * w, 0.40f * h);
            case "Kit_ToastBanner": return B(0.16f * w, 0.38f * h, 0.16f * w, 0.38f * h);
            case "Kit_TooltipBox": return B(0.18f * m, 0.30f * h, 0.18f * m, 0.18f * m);
            case "Kit_BarFrame": return B(0.10f * w, 0.40f * h, 0.10f * w, 0.40f * h);
            case "Kit_BossGauge": return B(0.36f * w, 0.42f * h, 0.08f * w, 0.42f * h);
            case "Kit_ResourceChip": return B(0.45f * h, 0.40f * h, 0.45f * h, 0.40f * h);
            case "Kit_TabActive": return B(0.20f * w, 0.35f * h, 0.20f * w, 0.30f * h);
            default: return Vector4.zero;
        }
    }

    private static Vector4 B(float l, float b, float r, float t) => new Vector4(Mathf.Round(l), Mathf.Round(b), Mathf.Round(r), Mathf.Round(t));

    /// <summary>Full-screen key art (title screen, Nusantara map) keeps its native 1344 px; everything else is ≤ 512.</summary>
    public static int GetAndroidMaxSize(string path)
    {
        return path.IndexOf("/UI/Backgrounds/", StringComparison.OrdinalIgnoreCase) >= 0 ? 2048 : 512;
    }

    public static void ApplyRules(TextureImporter importer, string path)
    {
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.spritePixelsPerUnit = GetPixelsPerUnit(path);
        int srcW, srcH;
        importer.GetSourceTextureWidthAndHeight(out srcW, out srcH);
        importer.spriteBorder = GetSpriteBorder(path, srcW, srcH);

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)(UsesBottomPivot(path) ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
        importer.SetTextureSettings(settings);

        TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.format = TextureImporterFormat.ASTC_6x6;
        android.maxTextureSize = GetAndroidMaxSize(path); // sprites are ≤ 452 px; keeps Android memory low
        android.compressionQuality = 50;
        importer.SetPlatformTextureSettings(android);
    }
}

/// <summary>Phase 4: Android / Google Play closed-beta release configuration.</summary>
public static class MajapahitAndroidBuildEditor
{
    public const string DEFAULT_PACKAGE_NAME = "com.studio.majapahittycoon";
    public const string PRODUCT_NAME = "Majapahit Tycoon";

    public const string APP_ICON_DIR = "Assets/_Project/AppIcon";

    /// <summary>
    /// Priority Pack 1: default (legacy) icon for every platform plus Android adaptive layers (432x432 background +
    /// foreground). Returns a one-line status for the report. The notification icon (white silhouette) is shipped
    /// for the Mobile Notifications package and must be assigned in its own settings.
    /// </summary>
    public static string ApplyAppIcons()
    {
        Texture2D legacy = AssetDatabase.LoadAssetAtPath<Texture2D>(APP_ICON_DIR + "/AppIcon_Legacy_192.png");
        Texture2D bg = AssetDatabase.LoadAssetAtPath<Texture2D>(APP_ICON_DIR + "/AppIcon_Adaptive_Background.png");
        Texture2D fg = AssetDatabase.LoadAssetAtPath<Texture2D>(APP_ICON_DIR + "/AppIcon_Adaptive_Foreground.png");
        if (legacy == null) return "not found (copy Assets/_Project/AppIcon from the art pack)";

        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacy }, IconKind.Application);
#if UNITY_ANDROID
        if (bg != null && fg != null)
        {
            PlatformIcon[] adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            foreach (PlatformIcon icon in adaptive) icon.SetTextures(bg, fg);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptive);

            PlatformIcon[] round = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Round);
            foreach (PlatformIcon icon in round) icon.SetTextures(legacy);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Round, round);
            return "default + Android adaptive (Senopati) + round";
        }
#endif
        return bg != null && fg != null ? "default set; adaptive layers apply after switching to Android" : "default set (adaptive layers missing)";
    }

    [MenuItem("Majapahit Tycoon/4. Configure Android Release Settings", priority = 20)]
    public static void ConfigureAndroidReleaseSettings()
    {
        NamedBuildTarget android = NamedBuildTarget.Android;

        // Core requirements
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        EditorUserBuildSettings.buildAppBundle = true;

        // Identity (only fill defaults; never overwrite values the team already chose)
        if (string.IsNullOrEmpty(PlayerSettings.productName) || PlayerSettings.productName == "New Unity Project")
            PlayerSettings.productName = PRODUCT_NAME;
        string currentId = PlayerSettings.GetApplicationIdentifier(android);
        if (string.IsNullOrEmpty(currentId) || currentId.StartsWith("com.DefaultCompany", StringComparison.Ordinal) || currentId.StartsWith("com.Company", StringComparison.Ordinal))
            PlayerSettings.SetApplicationIdentifier(android, DEFAULT_PACKAGE_NAME);

        // The HUD is built for 1920x1080 landscape.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        // IL2CPP code-size vs. safety: Low stripping keeps JsonUtility save models intact.
        PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);

        bool inputChanged = EnsureLegacyInputEnabled();
        string iconStatus = ApplyAppIcons();

        AssetDatabase.SaveAssets();

        string report =
            "Applied:\n" +
            "• Scripting Backend: IL2CPP\n" +
            "• Target Architectures: ARM64\n" +
            "• Minimum API: Android 8.0 (API 26)\n" +
            "• Target API: Automatic (highest installed)\n" +
            "• Build App Bundle (.aab): ON\n" +
            "• Orientation: Landscape only\n" +
            $"• Package: {PlayerSettings.GetApplicationIdentifier(android)}\n" +
            (inputChanged ? "• Active Input Handling: Both (RESTART THE EDITOR to apply)\n" : "") +
            $"• App icon: {iconStatus}\n" +
            "\nStill manual: create/select your upload keystore in Player Settings > Publishing Settings, and bump the Bundle Version Code for every upload.";

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            if (EditorUtility.DisplayDialog("Majapahit Tycoon - Android", report + "\n\nThe active platform is not Android. Switch now? (This reimports assets and can take a while.)", "Switch to Android", "Later"))
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }
        else
        {
            EditorUtility.DisplayDialog("Majapahit Tycoon - Android", report, "OK");
        }

        Debug.Log("[Majapahit Tycoon] Android release settings configured.\n" + report);
    }

    /// <summary>
    /// Camera + EventSystem use the legacy Input Manager. Unity 6 templates default to the new Input System only,
    /// which throws InvalidOperationException on Input.* calls. Switches "Input System only" to "Both".
    /// </summary>
    private static bool EnsureLegacyInputEnabled()
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0) return false;

        SerializedObject so = new SerializedObject(assets[0]);
        SerializedProperty prop = so.FindProperty("activeInputHandler");
        if (prop == null || prop.intValue != 1) return false; // 0 = Old, 1 = New only, 2 = Both

        prop.intValue = 2;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    [MenuItem("Majapahit Tycoon/4b. Reapply Art Import Rules", priority = 21)]
    public static void ReapplyArtImportRules()
    {
        string root = MajapahitArtImportPostprocessor.ART_ROOT.TrimEnd('/');
        if (!AssetDatabase.IsValidFolder(root))
        {
            EditorUtility.DisplayDialog("No Art Folder", $"'{root}' does not exist yet.", "OK");
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { root });
        int count = 0;
        MajapahitArtImportPostprocessor.forceReapply = true;
        try
        {
            AssetDatabase.StartAssetEditing();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                count++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            MajapahitArtImportPostprocessor.forceReapply = false;
        }
        Debug.Log($"[Majapahit Tycoon] Reapplied art import rules to {count} PNG(s).");
    }

    [MenuItem("Majapahit Tycoon/Debug/Delete Local Save File", priority = 100)]
    public static void DeleteLocalSave()
    {
        string path = Path.Combine(Application.persistentDataPath, "majapahit_tycoon_save.json");
        if (!EditorUtility.DisplayDialog("Delete Save?", $"Delete the local save file?\n{path}\n\nThis cannot be undone.", "Delete", "Cancel")) return;
        foreach (string p in new[] { path, path + ".bak", path + ".tmp" })
        {
            if (File.Exists(p)) File.Delete(p);
        }
        Debug.Log("[Majapahit Tycoon] Local save deleted.");
    }
}
#endif
