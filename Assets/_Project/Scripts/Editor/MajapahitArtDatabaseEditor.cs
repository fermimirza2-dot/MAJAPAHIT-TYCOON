#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// Phases 7-8: builds Resources/MajapahitArtDatabase.asset from the 142-sprite art pack in Assets/_Project/Art and applies
/// the art to the scene (Trowulan skyline + town props, zone monster spawner, skill VFX pool) and the hero prefab.
/// Safe to run repeatedly.
/// </summary>
public static class MajapahitArtDatabaseEditor
{
    public const string ART_ROOT = "Assets/_Project/Art";
    public const string RESOURCES_DIR = "Assets/_Project/Resources";
    public const string DATABASE_PATH = RESOURCES_DIR + "/MajapahitArtDatabase.asset";

    // File names (without .png) of the 74-asset Gemini art pack, in database order.
    private static readonly string[] HeroFiles = { "Hero_Bhayangkara", "Hero_Pemanah", "Hero_Brahmana", "Hero_Tabib", "Hero_PendekarSilat", "Hero_TelikSandi", "Hero_EmpuKeris", "Hero_Pawang", "Hero_Resi", "Hero_Senopati" };
    private static readonly string[] MonsterFiles = { "Monster_T1_ForestTuyul", "Monster_T2_MarshLeech", "Monster_T3_LimestoneGolem", "Monster_T4_BromoFireSpirit", "Monster_T5_PurwoBanaspati", "Monster_T6_MangroveCrab", "Monster_T7_UluwatuSentinel", "Monster_T8_LavaSalamander", "Monster_T9_SeaSiluman", "Monster_T10_KahyanganGuardian" };
    private static readonly string[] BossFiles = { "Boss_T1_ButoIjo", "Boss_T2_BaruKlinthing", "Boss_T3_GajahMungkur", "Boss_T4_NagaGeni", "Boss_T5_RatuLeakPurwo", "Boss_T6_KalaRau", "Boss_T7_GiantKumbakarna", "Boss_T8_HyangAgni", "Boss_T9_NyiRoroKidul", "Boss_T10_GarudaWisnuKala" };
    private static readonly string[] RegionFiles = { "Region_T1_AlasTrik", "Region_T2_RawaPening", "Region_T3_KendengCliffs", "Region_T4_MountBromo", "Region_T5_AlasPurwo", "Region_T6_SegaraAnakan", "Region_T7_UluwatuFortress", "Region_T8_PeakOfMahameru", "Region_T9_SouthernAbyss", "Region_T10_KahyanganRealm" };
    private static readonly string[] EquipFiles = { "Equip_T1_IronwoodBuckler", "Equip_T2_DragonfangKris", "Equip_T3_RujakpoloMace", "Equip_T4_MagmaPearlAmulet", "Equip_T5_PurwoMantraRobe", "Equip_T6_PasopatiGreatbow", "Equip_T7_MajapahitRoyalPlate", "Equip_T8_KrisOfMpuGandring", "Equip_T9_SignetOfTheSouthSea", "Equip_T10_CrownOfSuryaMajapahit" };
    private static readonly string[] BuildingFiles = { "Building_GrandPendopo", "Building_BesalenEmpu", "Building_BalaiUsada", "Building_PasarBubat" };
    private static readonly string[] CurrencyFiles = { "Currency_Gobog", "Currency_MonsterMaterials", "Currency_PamorDust", "Currency_RajahCharm", "Currency_SuryaSeals", "Icon_RoyalChest" };
    private static readonly string[] HazardFiles = { null, "Status_ToxicSwamp", "Status_MagmaBurn", "Status_HeavyArmor", "Status_UndeadCurse" };
    private static readonly string[] HazardBadgeFiles = { null, "Hazard_PoisonSwamp", "Hazard_MagmaBurn", "Hazard_HeavyArmor", "Hazard_UndeadCurse" };
    private static readonly string[] BuffFiles = { "Buff_SquadAttack", "Buff_SquadDefense", "Buff_Haste", "Buff_ExpBoost", "Buff_GoldTax", "Status_ForestPoison" };

    // Phase 8 (18-sheet pack): navigation, NPCs, quests, relics, props, VFX, frames, full-screen art.
    private static readonly string[] NavFiles = { "Nav_WorldMap", "Nav_TavernRecruit", "Nav_BesalenForge", "Nav_TownUpgrades", "Nav_RoyalShop", "Nav_HeroRoster", "Nav_RoyalDecrees", "Nav_SumpahPalapa", "Nav_ReforgeStats", "Nav_Settings" };
    private static readonly string[] NpcFiles = { "NPC_PatihTrowulan", "NPC_EmpuBesalen", "NPC_TabibBalaiUsada", "NPC_SaudagarPasar" };
    private static readonly string[] QuestFiles = { "Quest_HuntMonsters", "Quest_DefeatBoss", "Quest_RecruitHeroes", "Quest_SquadTraining", "Quest_ForgeGear", "Quest_EnhanceItems", "Quest_TradeGoods", "Quest_CollectTaxes", "Quest_UpgradeBuildings", "Quest_DiscoverRegion", "Quest_SumpahPalapa", "Quest_RoyalBounty" };
    private static readonly string[] RelicFiles = { "Relic_GoldenGong", "Relic_SacredKrisSheath", "Relic_MajapahitSeal", "Relic_RoyalSpiceBox", "Relic_TerracottaUrn", "Relic_JadeGarudaPendant", "Relic_MeteoricPamorOre", "Relic_SpiritLotus", "Relic_JamuElixir", "Relic_BronzeTempleKey", "Relic_SummoningBell", "Relic_SacredWaterVessel" };
    private static readonly string[] PropFiles = { "Prop_CandiBentar", "Prop_GapuraBajangRatu", "Prop_DwarapalaStatue", "Prop_BanyanTree", "Prop_MerchantCart", "Prop_StoneLantern", "Prop_TerracePaddy", "Prop_BrickWall" };
    private static readonly string[] VfxFiles = { "VFX_KrisSlash", "VFX_PiercingThrust", "VFX_HeavyImpact", "VFX_CriticalFlash", "VFX_SuryaNova", "VFX_BlackMistHex", "VFX_WhiteTigerFlurry", "VFX_ArrowRainBurst", "VFX_TirtaAmertaHeal", "VFX_PamorShield", "VFX_BesalenForgeSparks", "VFX_AscensionRadiance" };
    private static readonly string[] HeroFrameFiles = { "Frame_Hero_Common", "Frame_Hero_Rare", "Frame_Hero_Heroic", "Frame_Hero_Legendary" };
    private static readonly string[] ItemFrameFiles = { "Frame_Item_Common", "Frame_Item_Rare", "Frame_Item_Heroic", "Frame_Item_Legendary" };
    // Priority Pack 1: generic gear per slot (tier 1-10), UI kit (UIKitSprite order), buttons (style * 3 + state).
    private static readonly string[] GearWeaponFiles = { "Gear_Weapon_T1_VillageIronKris", "Gear_Weapon_T2_BambooTombak", "Gear_Weapon_T3_HuntersShortbow", "Gear_Weapon_T4_LimestoneWarClub", "Gear_Weapon_T5_BronzePedang", "Gear_Weapon_T6_MangroveTrisula", "Gear_Weapon_T7_FortressHalberd", "Gear_Weapon_T8_VolcanicGlaive", "Gear_Weapon_T9_AbyssalCoralKris", "Gear_Weapon_T10_CelestialSunSpear" };
    private static readonly string[] GearArmorFiles = { "Gear_Armor_T1_WovenRattanVest", "Gear_Armor_T2_LeatherJerkin", "Gear_Armor_T3_StuddedHideArmor", "Gear_Armor_T4_BronzeScaleVest", "Gear_Armor_T5_BatikWarriorRobe", "Gear_Armor_T6_SeaTurtleShellPlate", "Gear_Armor_T7_BhayangkaraLamellar", "Gear_Armor_T8_LavaForgedCuirass", "Gear_Armor_T9_PearlTideMail", "Gear_Armor_T10_KahyanganCelestialPlate" };
    private static readonly string[] GearAccessoryFiles = { "Gear_Accessory_T1_WoodenPrayerBeads", "Gear_Accessory_T2_CopperBangle", "Gear_Accessory_T3_JadeEarring", "Gear_Accessory_T4_EmberStoneRing", "Gear_Accessory_T5_BoneTalisman", "Gear_Accessory_T6_CoralAnklet", "Gear_Accessory_T7_SilverKelatBahu", "Gear_Accessory_T8_FireOpalPendant", "Gear_Accessory_T9_MoonpearlNecklace", "Gear_Accessory_T10_GarudaWingBrooch" };
    private static readonly string[] UIKitFiles = { "Kit_MainPanel", "Kit_PopupWindow", "Kit_CardFrame", "Kit_TitleBar", "Kit_TooltipBox", "Kit_ToastBanner", "Kit_BarFrame", "Kit_BarFill_HP", "Kit_BarFill_Heal", "Kit_BarFill_EXP", "Kit_BossGauge", "Kit_SliderKnob", "Kit_ToggleOn", "Kit_ToggleOff", "Kit_TabActive", "Kit_AlertBadge", "Kit_ResourceChip", "Kit_Icon_Close", "Kit_Icon_Back", "Kit_Icon_Info", "Kit_Icon_Plus", "Kit_Icon_Lock", "Kit_Icon_Check", "Kit_Icon_Star", "Kit_Icon_Timer", "Kit_Icon_AdReward" };
    private static readonly string[] ButtonFiles = { "Kit_Btn_Primary", "Kit_Btn_Primary_Pressed", "Kit_Btn_Primary_Disabled", "Kit_Btn_Secondary", "Kit_Btn_Secondary_Pressed", "Kit_Btn_Secondary_Disabled", "Kit_Btn_Premium", "Kit_Btn_Premium_Pressed", "Kit_Btn_Premium_Disabled", "Kit_Btn_Neutral", "Kit_Btn_Neutral_Pressed", "Kit_Btn_Neutral_Disabled" };
    private const string WorldMapFile = "BG_NusantaraWorldMap";
    private const string SplashFile = "BG_SplashTitle";

    public const int EXPECTED_SPRITE_COUNT = 210;

    /// <summary>Every file name the database expects (QC / validation).</summary>
    public static IEnumerable<string> AllExpectedFiles()
    {
        string[][] lists = { HeroFiles, MonsterFiles, BossFiles, RegionFiles, EquipFiles, BuildingFiles, CurrencyFiles, HazardFiles, HazardBadgeFiles, BuffFiles,
                             NavFiles, NpcFiles, QuestFiles, RelicFiles, PropFiles, VfxFiles, HeroFrameFiles, ItemFrameFiles, new[] { WorldMapFile, SplashFile },
                             GearWeaponFiles, GearArmorFiles, GearAccessoryFiles, UIKitFiles, ButtonFiles };
        foreach (string[] list in lists)
            foreach (string name in list)
                if (name != null) yield return name;
    }

    // Trowulan town dressing: prop, position on the Town_Trowulan_Spawn chunk (camera looks toward +X/+Z).
    private static readonly TownProp[] PropKinds =
    {
        TownProp.GapuraBajangRatu, TownProp.CandiBentar, TownProp.DwarapalaStatue, TownProp.DwarapalaStatue, TownProp.BanyanTree,
        TownProp.StoneLantern, TownProp.StoneLantern, TownProp.MerchantCart, TownProp.TerracePaddy, TownProp.BrickWall, TownProp.BrickWall
    };
    private static readonly Vector3[] PropSpots =
    {
        new Vector3(4.5f, 0f, 9.3f), new Vector3(9.3f, 0f, 4.5f), new Vector3(2.4f, 0f, 7.6f), new Vector3(7.6f, 0f, 2.4f), new Vector3(-3.8f, 0f, 9.4f),
        new Vector3(5.8f, 0f, 6.6f), new Vector3(6.6f, 0f, 5.8f), new Vector3(5.6f, 0f, -8.2f), new Vector3(-9.2f, 0f, 3.2f), new Vector3(9.5f, 0f, -3.8f), new Vector3(-9.3f, 0f, -0.5f)
    };

    private static readonly Vector3 BillboardEuler = new Vector3(35f, 45f, 0f);

    [MenuItem("Majapahit Tycoon/5. Build Art Database & Apply Art", priority = 30)]
    public static void BuildAndApply()
    {
        MajapahitArtDatabase db = BuildDatabase(out List<string> missing);
        if (db == null) return;

        ApplyToHeroPrefab(db);
        ApplyToScene(db);

        int assigned = db.CountAssigned();
        string report = $"Art database ready: {assigned}/{EXPECTED_SPRITE_COUNT} sprites, {db.CountRigs()} cut-out rigs assigned.";
        if (db.CountRigs() == 0) report += "\nRun menu 6 to build the cut-out rig prefabs.";
        if (missing.Count > 0) report += $"\n\nMissing ({missing.Count}):\n" + string.Join("\n", missing.GetRange(0, Mathf.Min(12, missing.Count)));
        Debug.Log("[Majapahit Tycoon] " + report);

        if (EditorUtility.DisplayDialog("Majapahit Tycoon - Art", report + "\n\nRebuild the HUD canvas now so every panel picks up the new icons?", "Rebuild HUD", "Later"))
            MajapahitUIBuilderEditor.BuildAndWireHUD();
    }

    // ------------------------------------------------------------------ Database

    public static MajapahitArtDatabase BuildDatabase(out List<string> missing)
    {
        missing = new List<string>();
        if (!AssetDatabase.IsValidFolder(ART_ROOT))
        {
            EditorUtility.DisplayDialog("Art Pack Not Found", $"Copy the art pack into {ART_ROOT} first.", "OK");
            return null;
        }

        MajapahitPrefabBuilderEditor.EnsureFolder(RESOURCES_DIR);
        MajapahitArtDatabase db = AssetDatabase.LoadAssetAtPath<MajapahitArtDatabase>(DATABASE_PATH);
        if (db == null)
        {
            db = ScriptableObject.CreateInstance<MajapahitArtDatabase>();
            AssetDatabase.CreateAsset(db, DATABASE_PATH);
        }

        Dictionary<string, string> index = IndexArtFiles();

        db.heroJobSprites = LoadAll(HeroFiles, index, missing);
        db.monsterSprites = LoadAll(MonsterFiles, index, missing);
        db.bossSprites = LoadAll(BossFiles, index, missing);
        db.regionSprites = LoadAll(RegionFiles, index, missing);
        db.blueprintIcons = LoadAll(EquipFiles, index, missing);
        db.buildingSprites = LoadAll(BuildingFiles, index, missing);
        db.currencyIcons = LoadAll(CurrencyFiles, index, missing);
        db.hazardIcons = LoadAll(HazardFiles, index, missing);
        db.hazardBadgeIcons = LoadAll(HazardBadgeFiles, index, missing);
        db.buffIcons = LoadAll(BuffFiles, index, missing);
        db.navIcons = LoadAll(NavFiles, index, missing);
        db.npcPortraits = LoadAll(NpcFiles, index, missing);
        db.questBadges = LoadAll(QuestFiles, index, missing);
        db.relicIcons = LoadAll(RelicFiles, index, missing);
        db.townProps = LoadAll(PropFiles, index, missing);
        db.skillVfx = LoadAll(VfxFiles, index, missing);
        db.heroFrames = LoadAll(HeroFrameFiles, index, missing);
        db.itemFrames = LoadAll(ItemFrameFiles, index, missing);
        db.worldMapBackground = LoadAll(new[] { WorldMapFile }, index, missing)[0];
        db.splashBackground = LoadAll(new[] { SplashFile }, index, missing)[0];
        db.gearWeapons = LoadAll(GearWeaponFiles, index, missing);
        db.gearArmor = LoadAll(GearArmorFiles, index, missing);
        db.gearAccessories = LoadAll(GearAccessoryFiles, index, missing);
        db.uiKit = LoadAll(UIKitFiles, index, missing);
        db.buttonSprites = LoadAll(ButtonFiles, index, missing);
        MajapahitRigBuilderEditor.AssignRigs(db);   // prefabs from menu 6 (missing ones stay null = flat sprites)

        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        MajapahitArtDatabase.SetActive(db);
        return db;
    }

    /// <summary>file name → asset path for every PNG under the Art root (folder layout may change freely).</summary>
    private static Dictionary<string, string> IndexArtFiles()
    {
        Dictionary<string, string> map = new Dictionary<string, string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ART_ROOT }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) continue;
            map[Path.GetFileNameWithoutExtension(path)] = path;
        }
        return map;
    }

    private static Sprite[] LoadAll(string[] names, Dictionary<string, string> index, List<string> missing)
    {
        Sprite[] result = new Sprite[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            if (names[i] == null) continue;
            string path;
            if (!index.TryGetValue(names[i], out path)) { missing.Add(names[i] + ".png"); continue; }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                // Imported before the art rules existed: force them and reimport once.
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    MajapahitArtImportPostprocessor.ApplyRules(importer, path);
                    importer.SaveAndReimport();
                    sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }
            }
            if (sprite == null) missing.Add(names[i] + ".png (not a Sprite)");
            result[i] = sprite;
        }
        return result;
    }

    // ------------------------------------------------------------------ Hero prefab

    private static void ApplyToHeroPrefab(MajapahitArtDatabase db)
    {
        string path = MajapahitPrefabBuilderEditor.HERO_PREFAB_PATH;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            HeroVisual25D visual = root.GetComponent<HeroVisual25D>();
            if (visual != null && visual.visualBodyTransform != null)
            {
                SpriteRenderer body = visual.visualBodyTransform.GetComponent<SpriteRenderer>();
                // Preview sprite only: HeroVisual25D swaps in the hired hero's job art at runtime.
                if (body != null && db.heroJobSprites[0] != null) body.sprite = db.heroJobSprites[0];
            }
            if (visual != null && visual.healthBarCanvas != null)
                visual.healthBarCanvas.transform.localPosition = new Vector3(0f, 2.0f, 0f); // above the taller character art
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ------------------------------------------------------------------ Scene

    private static void ApplyToScene(MajapahitArtDatabase db)
    {
        GameObject managers = GameObject.Find(MajapahitSceneBuilderEditor.MANAGERS_ROOT_NAME);
        if (managers != null)
        {
            MajapahitSceneBuilderEditor.Ensure<ZoneMonsterSpawner25D>(managers);
            MajapahitSceneBuilderEditor.Ensure<SkillImpactVfxManager>(managers);
        }

        GameObject spawn = GameObject.Find(MajapahitSceneBuilderEditor.TOWN_SPAWN_NAME);
        if (spawn != null)
        {
            BuildTrowulanSkyline(spawn.transform, db);
            BuildTownProps(spawn.transform, db);
        }

        if (managers != null) EditorSceneManager.MarkSceneDirty(managers.scene);
    }

    /// <summary>Places the four Trowulan buildings along the far edge of Alas Trik (seen behind the starter squad).</summary>
    private static void BuildTrowulanSkyline(Transform townSpawn, MajapahitArtDatabase db)
    {
        const string rootName = "Trowulan_Skyline";
        Transform existing = townSpawn.Find(rootName);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        GameObject skyline = new GameObject(rootName);
        Undo.RegisterCreatedObjectUndo(skyline, "Build Trowulan Skyline");
        skyline.transform.SetParent(townSpawn, false);

        // Camera looks toward +X/+Z, so the far edge of the 20x20 region is the back of the shot.
        Vector3[] spots = { new Vector3(-1f, 0f, 9f), new Vector3(9f, 0f, -1f), new Vector3(-6.5f, 0f, 8f), new Vector3(8f, 0f, -6.5f) };
        string[] names = { "GrandPendopo", "BesalenEmpu", "BalaiUsada", "PasarBubat" };

        for (int i = 0; i < 4; i++)
        {
            Sprite sprite = db.buildingSprites[i];
            if (sprite == null) continue;
            GameObject go = new GameObject("Building_" + names[i]);
            go.transform.SetParent(skyline.transform, false);
            go.transform.localPosition = spots[i];
            go.transform.rotation = Quaternion.Euler(BillboardEuler);
            go.isStatic = true;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
        }
    }

    /// <summary>Phase 8: gates, Dwarapala guardians, a banyan, lanterns, a merchant cart, paddy terraces and brick walls around Trowulan.</summary>
    private static void BuildTownProps(Transform townSpawn, MajapahitArtDatabase db)
    {
        const string rootName = "Trowulan_Props";
        Transform existing = townSpawn.Find(rootName);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        GameObject root = new GameObject(rootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Trowulan Props");
        root.transform.SetParent(townSpawn, false);

        for (int i = 0; i < PropKinds.Length && i < PropSpots.Length; i++)
        {
            Sprite sprite = db.townProps != null && (int)PropKinds[i] < db.townProps.Length ? db.townProps[(int)PropKinds[i]] : null;
            if (sprite == null) continue;
            GameObject go = new GameObject("Prop_" + PropKinds[i] + "_" + i);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = PropSpots[i];
            go.transform.rotation = Quaternion.Euler(BillboardEuler);
            go.isStatic = true;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.flipX = PropKinds[i] == TownProp.DwarapalaStatue && i % 2 == 1; // guardian pair faces each other
        }
    }
}
#endif
