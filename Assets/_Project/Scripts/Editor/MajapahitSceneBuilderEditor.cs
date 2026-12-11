#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Phase 1: builds (or repairs) the main scene hierarchy and core singleton managers. Safe to run repeatedly.</summary>
public static class MajapahitSceneBuilderEditor
{
    public const string MANAGERS_ROOT_NAME = "--- MANAGERS ---";
    public const string TOWN_SPAWN_NAME = "Town_Trowulan_Spawn";
    public const float CAMERA_ORTHO_SIZE = 7.5f;
    public static readonly Vector3 CameraEuler = new Vector3(35f, 45f, 0f);

    [MenuItem("Majapahit Tycoon/1. Build Main Scene Hierarchy", priority = 1)]
    public static void BuildMainSceneHierarchy()
    {
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Majapahit Main Scene");

        Camera cam = SetupMainCamera();
        SetupDirectionalLight();
        GameObject managers = FindOrCreate(MANAGERS_ROOT_NAME, null);

        GuildEconomyManager economy = Ensure<GuildEconomyManager>(managers);
        WorldMapManager world = Ensure<WorldMapManager>(managers);
        TavernRecruitmentManager tavern = Ensure<TavernRecruitmentManager>(managers);
        Ensure<BlacksmithManager>(managers);
        Ensure<TownShopManager>(managers);
        Ensure<RegionBossManager>(managers);
        Ensure<TownUpgradeManager>(managers);
        Ensure<MonetizationAndIAPManager>(managers);
        Ensure<SaveAndOfflineManager>(managers);
        Ensure<FloatingTextManager>(managers);
        // Required by WorldMapManager / RegionBossManager / offline rewards for item drops.
        Ensure<LootGenerator>(managers);
        // Phase 4 juice layer (adds its own AudioSource). Safe with no clips assigned.
        Ensure<MajapahitFeedbackManager>(managers);
        // Phase 6 retention & long-term economy.
        Ensure<RoyalDecreeQuestManager>(managers);
        Ensure<SumpahPalapaPrestigeManager>(managers);
        // Phase 7 art: region monsters & raid boss on screen (shows nothing until the Art Database is built).
        Ensure<ZoneMonsterSpawner25D>(managers);
        Ensure<SkillImpactVfxManager>(managers);              // Phase 8: pooled skill-impact sprites

        Undo.RecordObject(world, "Assign Camera");
        world.mainIsometricCamera = cam;
        EditorUtility.SetDirty(world);

        GameObject anchorRoot = FindOrCreate(MajapahitDataPopulatorEditor.ANCHOR_ROOT_NAME, null);
        GameObject spawn = FindOrCreate(TOWN_SPAWN_NAME, anchorRoot.transform);
        spawn.transform.localPosition = Vector3.zero;
        spawn.transform.position = Vector3.zero;

        Undo.RecordObject(tavern, "Assign Town Spawn");
        tavern.townSpawnPoint = spawn.transform;
        EditorUtility.SetDirty(tavern);
        EditorUtility.SetDirty(economy);

        MajapahitDataPopulatorEditor.PopulateAllMajapahitData();

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(managers.scene);
        Selection.activeGameObject = managers;
        Debug.Log("[Majapahit Tycoon] Phase 1 complete: camera, managers, anchors and 10 regions are ready. Save the scene (Ctrl/Cmd+S).");
    }

    private static Camera SetupMainCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = GameObject.Find("Main Camera");
            if (camObj == null)
            {
                camObj = new GameObject("Main Camera");
                Undo.RegisterCreatedObjectUndo(camObj, "Create Main Camera");
                camObj.AddComponent<AudioListener>();
            }
            camObj.tag = "MainCamera";
            cam = camObj.GetComponent<Camera>();
            if (cam == null) cam = Undo.AddComponent<Camera>(camObj);
        }

        Undo.RecordObject(cam, "Configure Camera");
        Undo.RecordObject(cam.transform, "Configure Camera Transform");
        cam.orthographic = true;
        cam.orthographicSize = CAMERA_ORTHO_SIZE;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 500f;
        cam.transform.rotation = Quaternion.Euler(CameraEuler);

        IsometricCameraController25D controller = Ensure<IsometricCameraController25D>(cam.gameObject);
        Undo.RecordObject(controller, "Configure Iso Controller");
        controller.isometricEulerAngles = CameraEuler;
        cam.transform.position = Vector3.zero + controller.cameraOffset; // looks at the Town / T1 anchor
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(cam);
        return cam;
    }

    private static void SetupDirectionalLight()
    {
        if (Object.FindFirstObjectByType<Light>() != null) return;
        GameObject lightObj = new GameObject("Directional Light");
        Undo.RegisterCreatedObjectUndo(lightObj, "Create Light");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    public static GameObject FindOrCreate(string name, Transform parent)
    {
        GameObject go = null;
        if (parent != null)
        {
            Transform child = parent.Find(name);
            if (child != null) go = child.gameObject;
        }
        else
        {
            go = GameObject.Find(name);
        }

        if (go == null)
        {
            go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            if (parent != null) go.transform.SetParent(parent, false);
        }
        return go;
    }

    public static T Ensure<T>(GameObject go) where T : Component
    {
        T existing = go.GetComponent<T>();
        if (existing != null) return existing;

        T elsewhere = Object.FindFirstObjectByType<T>();
        if (elsewhere != null && elsewhere.gameObject != go)
        {
            Debug.LogWarning($"[Majapahit Tycoon] {typeof(T).Name} already exists on '{elsewhere.gameObject.name}'. Reusing it to avoid duplicate singletons.");
            return elsewhere;
        }
        return Undo.AddComponent<T>(go);
    }
}
#endif
