#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public class MajapahitDataPopulatorEditor : EditorWindow
{
    public const string ANCHOR_ROOT_NAME = "WorldTeleportAnchors";
    public const float ANCHOR_SPACING = 200f;

    private struct RegionDef
    {
        public int tier; public string id; public string name; public MapHazard hazard;
        public string bossName; public int kills;
        public string bpId; public string bpName; public EquipSlot slot; public ItemRarity minRarity;
        public EquipmentPassive passive;

        public RegionDef(int tier, string id, string name, MapHazard hazard, string bossName, int kills,
            string bpId, string bpName, EquipSlot slot, ItemRarity minRarity, EquipmentPassive passive)
        {
            this.tier = tier; this.id = id; this.name = name; this.hazard = hazard; this.bossName = bossName; this.kills = kills;
            this.bpId = bpId; this.bpName = bpName; this.slot = slot; this.minRarity = minRarity;
            this.passive = passive;
        }
    }

    private static readonly RegionDef[] Regions =
    {
        new RegionDef(1, "zone_t1", "Alas Trik (Trowulan Outskirts)", MapHazard.None, "Buto Ijo", 30, "bp_t1", "Ironwood Buckler", EquipSlot.Armor, ItemRarity.Rare, EquipmentPassive.LivingRoots),
        new RegionDef(2, "zone_t2", "Rawa Pening Marsh", MapHazard.PoisonSwamp, "Baru Klinthing", 40, "bp_t2", "Dragonfang Kris", EquipSlot.Weapon, ItemRarity.Rare, EquipmentPassive.SwampVenom),
        new RegionDef(3, "zone_t3", "Kendeng Limestone Cliffs", MapHazard.HeavyArmor, "Gajah Mungkur", 50, "bp_t3", "Rujakpolo Mace", EquipSlot.Weapon, ItemRarity.Rare, EquipmentPassive.CragBreaker),
        new RegionDef(4, "zone_t4", "Mount Bromo Caldera", MapHazard.MagmaBurn, "Naga Geni", 60, "bp_t4", "Magma Pearl Amulet", EquipSlot.Accessory, ItemRarity.Epic, EquipmentPassive.VolcanicHeart),
        new RegionDef(5, "zone_t5", "Cursed Ruins of Alas Purwo", MapHazard.UndeadCurse, "Ratu Leak Purwo", 75, "bp_t5", "Purwo Mantra Robe", EquipSlot.Armor, ItemRarity.Epic, EquipmentPassive.SacredWard),
        new RegionDef(6, "zone_t6", "Segara Anakan Mangroves", MapHazard.PoisonSwamp, "Kala Rau", 90, "bp_t6", "Pasopati Greatbow", EquipSlot.Weapon, ItemRarity.Epic, EquipmentPassive.OceanGale),
        new RegionDef(7, "zone_t7", "Uluwatu Sea Fortress", MapHazard.HeavyArmor, "Giant Kumbakarna", 110, "bp_t7", "Majapahit Royal Plate", EquipSlot.Armor, ItemRarity.Epic, EquipmentPassive.NusantaraBastion),
        new RegionDef(8, "zone_t8", "Peak of Mahameru", MapHazard.MagmaBurn, "Hyang Agni", 130, "bp_t8", "Kris of Mpu Gandring", EquipSlot.Weapon, ItemRarity.Legendary, EquipmentPassive.SmithsOath),
        new RegionDef(9, "zone_t9", "Southern Abyssal Sea", MapHazard.UndeadCurse, "Nyi Roro Kidul", 150, "bp_t9", "Signet of the South Sea", EquipSlot.Accessory, ItemRarity.Legendary, EquipmentPassive.TidalBlessing),
        new RegionDef(10, "zone_t10", "Kahyangan Celestial Realm", MapHazard.MagmaBurn, "Garuda Wisnu Kala", 200, "bp_t10", "Crown of Surya Majapahit", EquipSlot.Accessory, ItemRarity.Legendary, EquipmentPassive.WilwatiktaRadiance)
    };

    public static string GetAnchorName(int tier, string zoneId) => $"Anchor_T{tier}_{zoneId}";

    [MenuItem("Majapahit Tycoon/Populate 10 Tiers World & Boss Data")]
    public static void PopulateAllMajapahitData()
    {
        WorldMapManager worldManager = Object.FindFirstObjectByType<WorldMapManager>();
        RegionBossManager bossManager = Object.FindFirstObjectByType<RegionBossManager>();

        if (worldManager == null || bossManager == null)
        {
            EditorUtility.DisplayDialog("Managers Not Found",
                "Make sure the scene contains WorldMapManager and RegionBossManager.\nRun 'Majapahit Tycoon/1. Build Main Scene Hierarchy' first.", "OK");
            return;
        }

        Undo.RecordObject(worldManager, "Populate Majapahit World Zones");
        Undo.RecordObject(bossManager, "Populate Majapahit Region Bosses");

        worldManager.allZones.Clear();
        bossManager.regionBosses.Clear();

        GameObject anchorRoot = GameObject.Find(ANCHOR_ROOT_NAME);
        if (anchorRoot == null)
        {
            anchorRoot = new GameObject(ANCHOR_ROOT_NAME);
            Undo.RegisterCreatedObjectUndo(anchorRoot, "Create World Anchors");
        }

        foreach (var def in Regions)
        {
            int recCP = Mathf.RoundToInt(400f * Mathf.Pow(1.65f, def.tier - 1));
            string anchorName = GetAnchorName(def.tier, def.id);
            Transform anchor = anchorRoot.transform.Find(anchorName);
            if (anchor == null)
            {
                GameObject anchorObj = new GameObject(anchorName);
                Undo.RegisterCreatedObjectUndo(anchorObj, "Create Region Anchor");
                anchorObj.transform.SetParent(anchorRoot.transform, false);
                anchorObj.transform.position = new Vector3((def.tier - 1) * ANCHOR_SPACING, 0f, 0f);
                anchor = anchorObj.transform;
            }

            worldManager.allZones.Add(new MapZoneData
            {
                zoneId = def.id,
                zoneName = def.name,
                mapTier = def.tier,
                recommendedCP = recCP,
                hazard = def.hazard,
                cameraAnchorPoint = anchor,
                assignedHeroes = new List<HeroAgent>()
            });

            bossManager.regionBosses.Add(new RegionBossData
            {
                bossName = def.bossName,
                targetZoneId = def.id,
                maxHP = Mathf.Round(recCP * 4.5f),
                currentHP = Mathf.Round(recCP * 4.5f),
                baseAttack = Mathf.Round(recCP * 0.18f),
                recommendedBossCP = Mathf.RoundToInt(recCP * 1.25f),
                killsRequiredToSummon = def.kills,
                dropBlueprint = new EquipmentBlueprint
                {
                    blueprintId = def.bpId,
                    blueprintName = def.bpName,
                    slot = def.slot,
                    tier = def.tier,
                    guaranteedMinRarity = def.minRarity,
                    passive = def.passive,
                    specialPassiveName = PassiveLibrary.GetDisplayName(def.passive),
                    specialPassiveDesc = PassiveLibrary.Get(def.passive).description
                }
            });
        }

        EditorUtility.SetDirty(worldManager);
        EditorUtility.SetDirty(bossManager);
        EditorSceneManager.MarkSceneDirty(worldManager.gameObject.scene);
        Debug.Log("[Majapahit Tycoon] Populated 10 Nusantara Regions, Region Bosses & Blueprints.");
    }
}

[CustomEditor(typeof(WorldMapManager))]
public class WorldMapManagerInspectorButton : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);
        if (GUILayout.Button("Auto-Populate 10 Majapahit Regions & Bosses", GUILayout.Height(35)))
            MajapahitDataPopulatorEditor.PopulateAllMajapahitData();
    }
}
#endif
