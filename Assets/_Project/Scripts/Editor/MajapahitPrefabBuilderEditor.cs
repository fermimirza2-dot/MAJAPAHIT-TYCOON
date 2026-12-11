#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using TMPro;
using System.IO;

/// <summary>Phase 2: generates the 2.5D hero prefab, the floating-text prefab and placeholder region terrain.</summary>
public static class MajapahitPrefabBuilderEditor
{
    public const string PREFAB_DIR = "Assets/_Project/Prefabs";
    public const string ART_DIR = "Assets/_Project/Art";
    public const string PLACEHOLDER_CHARACTER_DIR = ART_DIR + "/Characters/Placeholders";
    public const string PLACEHOLDER_FX_DIR = ART_DIR + "/Placeholders";
    public const string MATERIAL_DIR = ART_DIR + "/Materials";
    public const string ANIM_DIR = ART_DIR + "/Animation";

    public const string HERO_PREFAB_PATH = PREFAB_DIR + "/Hero_25D_Template.prefab";
    public const string FLOATING_TEXT_PREFAB_PATH = PREFAB_DIR + "/FloatingText_TMP.prefab";
    private const string HERO_SPRITE_PATH = PLACEHOLDER_CHARACTER_DIR + "/Hero_Capsule_Placeholder.png";
    private const string SHADOW_SPRITE_PATH = PLACEHOLDER_FX_DIR + "/Shadow_Blob.png";
    private const string HERO_ANIMATOR_PATH = ANIM_DIR + "/Hero_25D_Placeholder.controller";
    private const string FLOATING_TEXT_MATERIAL_PATH = MATERIAL_DIR + "/FloatingText_Outline.mat";

    private static readonly Vector3 BillboardEuler = new Vector3(35f, 45f, 0f);

    private static readonly Color[] RegionTints =
    {
        new Color(0.36f, 0.58f, 0.30f), // T1 Alas Trik forest
        new Color(0.33f, 0.45f, 0.32f), // T2 Rawa Pening marsh
        new Color(0.82f, 0.80f, 0.70f), // T3 limestone cliffs
        new Color(0.45f, 0.30f, 0.25f), // T4 Bromo caldera
        new Color(0.30f, 0.27f, 0.36f), // T5 cursed ruins
        new Color(0.25f, 0.45f, 0.40f), // T6 mangroves
        new Color(0.62f, 0.56f, 0.45f), // T7 sea fortress
        new Color(0.55f, 0.22f, 0.15f), // T8 Mahameru peak
        new Color(0.15f, 0.28f, 0.45f), // T9 southern abyss
        new Color(0.85f, 0.72f, 0.35f)  // T10 celestial realm
    };

    [MenuItem("Majapahit Tycoon/2. Build 2.5D Prefabs & Region Chunks (All)", priority = 2)]
    public static void BuildAll()
    {
        BuildHeroPrefab();
        BuildFloatingTextPrefab();
        BuildRegionTerrainChunks();
        Debug.Log("[Majapahit Tycoon] Phase 2 complete. Save the scene (Ctrl/Cmd+S).");
    }

    // ------------------------------------------------------------------ Hero prefab

    [MenuItem("Majapahit Tycoon/2a. Build Hero 2.5D Prefab", priority = 3)]
    public static void BuildHeroPrefab()
    {
        EnsureFolder(PREFAB_DIR);
        Sprite bodySprite = GetOrCreatePlaceholderSprite(HERO_SPRITE_PATH, 64, 128, DrawCapsule, new Vector2(0.5f, 0f));
        Sprite shadowSprite = GetOrCreatePlaceholderSprite(SHADOW_SPRITE_PATH, 64, 64, DrawSoftCircle, new Vector2(0.5f, 0.5f));
        RuntimeAnimatorController animController = GetOrCreateHeroAnimator();

        GameObject root = new GameObject("Hero_25D_Template");
        try
        {
            HeroAgent agent = root.AddComponent<HeroAgent>();
            root.AddComponent<JobSkillController>();
            HeroVisual25D visual = root.AddComponent<HeroVisual25D>();
            agent.heroName = "Template Hero";

            // Shadow blob flat on the ground, under the feet.
            GameObject shadow = new GameObject("ShadowBlob");
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = new Vector3(1.3f, 0.75f, 1f);
            SpriteRenderer shadowRenderer = shadow.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = shadowSprite;
            shadowRenderer.color = new Color(0f, 0f, 0f, 0.45f);
            shadowRenderer.sortingOrder = -1;

            // Body: bottom-pivot sprite rotated to match the fixed isometric camera (static billboard, zero runtime cost).
            GameObject body = new GameObject("VisualBody");
            body.transform.SetParent(root.transform, false);
            body.transform.localRotation = Quaternion.Euler(BillboardEuler);
            SpriteRenderer bodyRenderer = body.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = bodySprite;
            bodyRenderer.color = Color.white;
            Animator animator = body.AddComponent<Animator>();
            animator.runtimeAnimatorController = animController;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;

            // World-space HP bar.
            GameObject hpCanvasObj = new GameObject("WorldHPBar", typeof(RectTransform));
            hpCanvasObj.transform.SetParent(root.transform, false);
            hpCanvasObj.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            hpCanvasObj.transform.localRotation = Quaternion.Euler(BillboardEuler);
            hpCanvasObj.transform.localScale = Vector3.one * 0.01f;
            Canvas hpCanvas = hpCanvasObj.AddComponent<Canvas>();
            hpCanvas.renderMode = RenderMode.WorldSpace;
            hpCanvas.sortingOrder = 10;
            ((RectTransform)hpCanvasObj.transform).sizeDelta = new Vector2(120f, 16f);

            Slider slider;
            Image fill;
            BuildHealthSlider(hpCanvasObj.transform, out slider, out fill);

            HeroWorldHealthBar hpBar = hpCanvasObj.AddComponent<HeroWorldHealthBar>();
            hpBar.hero = agent;
            hpBar.slider = slider;
            hpBar.fillImage = fill;

            visual.animator = animator;
            visual.visualBodyTransform = body.transform;
            visual.healthBarCanvas = hpCanvasObj;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HERO_PREFAB_PATH);
            LinkHeroPrefabToTavern(prefab);
            Debug.Log($"[Majapahit Tycoon] Hero prefab saved to {HERO_PREFAB_PATH}");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildHealthSlider(Transform parent, out Slider slider, out Image fill)
    {
        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        GameObject sliderObj = new GameObject("HPSlider", typeof(RectTransform));
        sliderObj.transform.SetParent(parent, false);
        Stretch((RectTransform)sliderObj.transform);

        GameObject bg = new GameObject("Background", typeof(RectTransform));
        bg.transform.SetParent(sliderObj.transform, false);
        Stretch((RectTransform)bg.transform);
        Image bgImage = bg.AddComponent<Image>();
        bgImage.sprite = uiSprite;
        bgImage.type = Image.Type.Sliced;
        bgImage.color = new Color(0.08f, 0.08f, 0.08f, 0.85f);
        bgImage.raycastTarget = false;

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRect = (RectTransform)fillArea.transform;
        Stretch(fillAreaRect);
        fillAreaRect.offsetMin = new Vector2(2f, 2f);
        fillAreaRect.offsetMax = new Vector2(-2f, -2f);

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform));
        fillObj.transform.SetParent(fillArea.transform, false);
        Stretch((RectTransform)fillObj.transform);
        fill = fillObj.AddComponent<Image>();
        fill.sprite = uiSprite;
        fill.type = Image.Type.Sliced;
        fill.color = new Color(0.25f, 0.9f, 0.35f);
        fill.raycastTarget = false;

        slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = (RectTransform)fillObj.transform;
        slider.targetGraphic = fill;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        Navigation nav = slider.navigation;
        nav.mode = Navigation.Mode.None;
        slider.navigation = nav;
    }

    private static RuntimeAnimatorController GetOrCreateHeroAnimator()
    {
        AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(HERO_ANIMATOR_PATH);
        if (existing != null) return existing;

        EnsureFolder(ANIM_DIR);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(HERO_ANIMATOR_PATH);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle");
        AnimatorState move = sm.AddState("Move");
        AnimatorState attack = sm.AddState("Attack");
        sm.defaultState = idle;

        AnimatorStateTransition toMove = idle.AddTransition(move);
        toMove.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
        toMove.hasExitTime = false; toMove.duration = 0.05f;

        AnimatorStateTransition toIdle = move.AddTransition(idle);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
        toIdle.hasExitTime = false; toIdle.duration = 0.05f;

        AnimatorStateTransition anyToAttack = sm.AddAnyStateTransition(attack);
        anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        anyToAttack.hasExitTime = false; anyToAttack.duration = 0.02f;

        AnimatorStateTransition attackBack = attack.AddTransition(idle);
        attackBack.hasExitTime = true; attackBack.exitTime = 0.9f; attackBack.duration = 0.05f;

        AssetDatabase.SaveAssets();
        return controller;
    }

    private static void LinkHeroPrefabToTavern(GameObject prefab)
    {
        TavernRecruitmentManager tavern = Object.FindFirstObjectByType<TavernRecruitmentManager>();
        if (tavern == null)
        {
            Debug.LogWarning("[Majapahit Tycoon] No TavernRecruitmentManager in the scene. Run Phase 1, then re-run this menu to link the hero prefab.");
            return;
        }
        Undo.RecordObject(tavern, "Link Hero Prefab");
        tavern.heroPrefab25D = prefab;
        EditorUtility.SetDirty(tavern);
        EditorSceneManager.MarkSceneDirty(tavern.gameObject.scene);
    }

    // ------------------------------------------------------------------ Floating text prefab

    [MenuItem("Majapahit Tycoon/2b. Build Floating Text Prefab", priority = 4)]
    public static void BuildFloatingTextPrefab()
    {
        EnsureFolder(PREFAB_DIR);
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro Essentials Missing",
                "Import TMP Essential Resources first (Window > TextMeshPro > Import TMP Essential Resources), then run this menu again.", "OK");
            return;
        }

        GameObject root = new GameObject("FloatingText_TMP", typeof(RectTransform));
        try
        {
            TextMeshPro tmp = root.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.fontSharedMaterial = GetOrCreateOutlineMaterial(font);
            tmp.text = "999";
            tmp.fontSize = 6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.sortingOrder = 50;
            ((RectTransform)root.transform).sizeDelta = new Vector2(14f, 3f); // wide enough that "CRIT! 12.5K" never wraps

            root.AddComponent<FloatingTextItem>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, FLOATING_TEXT_PREFAB_PATH);
            LinkFloatingTextPrefab(prefab);
            Debug.Log($"[Majapahit Tycoon] Floating text prefab saved to {FLOATING_TEXT_PREFAB_PATH}");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static Material GetOrCreateOutlineMaterial(TMP_FontAsset font)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(FLOATING_TEXT_MATERIAL_PATH);
        if (existing != null) return existing;

        EnsureFolder(MATERIAL_DIR);
        // A dedicated preset keeps the outline in an asset instead of an unsaved per-instance material.
        Material mat = new Material(font.material);
        mat.name = "FloatingText_Outline";
        mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
        mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.05f, 0.03f, 0.02f, 1f));
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
        AssetDatabase.CreateAsset(mat, FLOATING_TEXT_MATERIAL_PATH);
        return mat;
    }

    private static void LinkFloatingTextPrefab(GameObject prefab)
    {
        FloatingTextManager manager = Object.FindFirstObjectByType<FloatingTextManager>();
        if (manager == null)
        {
            Debug.LogWarning("[Majapahit Tycoon] No FloatingTextManager in the scene. Run Phase 1, then re-run this menu.");
            return;
        }
        Undo.RecordObject(manager, "Link Floating Text Prefab");
        manager.floatingTextPrefab = prefab.GetComponent<FloatingTextItem>();
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
    }

    // ------------------------------------------------------------------ Region terrain chunks

    [MenuItem("Majapahit Tycoon/2c. Build Placeholder Region Terrain", priority = 5)]
    public static void BuildRegionTerrainChunks()
    {
        WorldMapManager world = Object.FindFirstObjectByType<WorldMapManager>();
        if (world == null || world.allZones.Count == 0)
        {
            EditorUtility.DisplayDialog("Regions Missing", "Run 'Majapahit Tycoon/1. Build Main Scene Hierarchy' first so the 10 region anchors exist.", "OK");
            return;
        }

        EnsureFolder(MATERIAL_DIR);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        int built = 0;
        foreach (var zone in world.allZones)
        {
            if (zone.cameraAnchorPoint == null) continue;
            int tier = Mathf.Clamp(zone.mapTier, 1, RegionTints.Length);
            string chunkName = $"Ground_T{tier}";

            Transform existing = zone.cameraAnchorPoint.Find(chunkName);
            if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Undo.RegisterCreatedObjectUndo(ground, "Create Region Ground");
            ground.name = chunkName;
            ground.transform.SetParent(zone.cameraAnchorPoint, false);
            ground.transform.localPosition = Vector3.zero;
            ground.transform.localScale = new Vector3(2f, 1f, 2f); // Unity plane is 10x10 → 20x20 units
            ground.isStatic = true;

            Collider col = ground.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col); // no physics needed for idle simulation

            ground.GetComponent<MeshRenderer>().sharedMaterial = GetOrCreateRegionMaterial(shader, tier);
            built++;
        }

        EditorSceneManager.MarkSceneDirty(world.gameObject.scene);
        Debug.Log($"[Majapahit Tycoon] Built {built} placeholder 20x20 region ground chunks.");
    }

    private static Material GetOrCreateRegionMaterial(Shader shader, int tier)
    {
        string path = $"{MATERIAL_DIR}/Region_T{tier}_Ground.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        Color tint = RegionTints[tier - 1];
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.1f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ------------------------------------------------------------------ Placeholder sprites

    private delegate float PixelAlpha(float u, float v);

    private static float DrawCapsule(float u, float v)
    {
        // Capsule occupying the texture: radius 0.5 in width units, height aspect 2:1.
        float x = (u - 0.5f) * 2f;          // -1..1
        float y = v * 4f - 2f;               // -2..2 (texture is 1:2)
        float cy = Mathf.Clamp(y, -1f, 1f);
        float d = Mathf.Sqrt(x * x + (y - cy) * (y - cy));
        return Mathf.Clamp01((1f - d) * 12f);
    }

    private static float DrawSoftCircle(float u, float v)
    {
        float x = (u - 0.5f) * 2f, y = (v - 0.5f) * 2f;
        float d = Mathf.Sqrt(x * x + y * y);
        return Mathf.Clamp01(1f - d) * Mathf.Clamp01((1f - d) * 3f);
    }

    private static Sprite GetOrCreatePlaceholderSprite(string assetPath, int width, int height, PixelAlpha alphaFunc, Vector2 pivot)
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (existing != null) return existing;

        EnsureFolder(Path.GetDirectoryName(assetPath).Replace('\\', '/'));
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float a = alphaFunc((x + 0.5f) / width, (y + 0.5f) / height);
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        // MajapahitArtImportPostprocessor applies Sprite + pivot rules on first import; enforce the pivot explicitly as well.
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    // ------------------------------------------------------------------ Helpers

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
