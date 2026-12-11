using UnityEngine;

public enum CurrencyIcon { Gobog, MonsterMaterials, PamorDust, RajahCharm, SuryaSeals, RoyalChest }
public enum BuffIcon { SquadAttack, SquadDefense, Haste, ExpBoost, GoldTax, ForestPoison }
public enum NavIcon { WorldMap, TavernRecruit, BesalenForge, TownUpgrades, RoyalShop, HeroRoster, RoyalDecrees, SumpahPalapa, ReforgeStats, Settings }
public enum NpcPortrait { PatihTrowulan, EmpuBesalen, TabibBalaiUsada, SaudagarPasar }
public enum QuestBadge { HuntMonsters, DefeatBoss, RecruitHeroes, SquadTraining, ForgeGear, EnhanceItems, TradeGoods, CollectTaxes, UpgradeBuildings, DiscoverRegion, SumpahPalapa, RoyalBounty }
public enum RelicIcon { GoldenGong, SacredKrisSheath, MajapahitSeal, RoyalSpiceBox, TerracottaUrn, JadeGarudaPendant, MeteoricPamorOre, SpiritLotus, JamuElixir, BronzeTempleKey, SummoningBell, SacredWaterVessel }
public enum TownProp { CandiBentar, GapuraBajangRatu, DwarapalaStatue, BanyanTree, MerchantCart, StoneLantern, TerracePaddy, BrickWall }
public enum SkillVfx { KrisSlash, PiercingThrust, HeavyImpact, CriticalFlash, SuryaNova, BlackMistHex, WhiteTigerFlurry, ArrowRainBurst, TirtaAmertaHeal, PamorShield, BesalenForgeSparks, AscensionRadiance }
public enum FrameTier { Common, Rare, Heroic, Legendary }
public enum UIKitSprite
{
    MainPanel, PopupWindow, CardFrame, TitleBar, TooltipBox, ToastBanner,
    BarFrame, BarFillHP, BarFillHeal, BarFillEXP, BossGauge, SliderKnob, ToggleOn, ToggleOff, TabActive, AlertBadge,
    ResourceChip, IconClose, IconBack, IconInfo, IconPlus, IconLock, IconCheck, IconStar, IconTimer, IconAdReward
}
public enum ButtonStyle { Primary, Secondary, Premium, Neutral }
public enum ButtonState { Normal, Pressed, Disabled }

/// <summary>
/// Central sprite registry for the Majapahit art pack. Built by "Majapahit Tycoon/5. Build Art Database"
/// and stored at Resources/MajapahitArtDatabase.asset so any system can look sprites up without scene wiring.
/// Every getter is null-safe: callers hide their Image/SpriteRenderer when a sprite is missing.
/// </summary>
[CreateAssetMenu(menuName = "Majapahit Tycoon/Art Database", fileName = "MajapahitArtDatabase")]
public class MajapahitArtDatabase : ScriptableObject
{
    public const string RESOURCES_PATH = "MajapahitArtDatabase";

    /// <summary>English in-game names of the regular monster of each tier (index 0 = T1).</summary>
    public static readonly string[] MonsterNames =
    {
        "Forest Tuyul", "Marsh Leech", "Limestone Golem", "Bromo Fire Spirit", "Purwo Banaspati",
        "Mangrove Crab", "Uluwatu Sentinel", "Lava Salamander", "Sea Siluman", "Kahyangan Guardian"
    };

    [Header("Heroes (indexed by HeroJob)")]
    public Sprite[] heroJobSprites = new Sprite[10];

    [Header("Per tier (index 0 = T1)")]
    public Sprite[] monsterSprites = new Sprite[10];
    public Sprite[] bossSprites = new Sprite[10];
    public Sprite[] regionSprites = new Sprite[10];
    public Sprite[] blueprintIcons = new Sprite[10];

    [Header("Town (indexed by TownBuildingType)")]
    public Sprite[] buildingSprites = new Sprite[4];

    [Header("Icons")]
    public Sprite[] currencyIcons = new Sprite[6];      // CurrencyIcon
    public Sprite[] hazardIcons = new Sprite[5];        // MapHazard (index 0 = None, unused)
    public Sprite[] hazardBadgeIcons = new Sprite[5];   // round-frame variant (index 0 unused)
    public Sprite[] buffIcons = new Sprite[6];          // BuffIcon

    [Header("Phase 8: UI, characters, VFX")]
    public Sprite[] navIcons = new Sprite[10];          // NavIcon
    public Sprite[] npcPortraits = new Sprite[4];       // NpcPortrait
    public Sprite[] questBadges = new Sprite[12];       // QuestBadge
    public Sprite[] relicIcons = new Sprite[12];        // RelicIcon
    public Sprite[] townProps = new Sprite[8];          // TownProp
    public Sprite[] skillVfx = new Sprite[12];          // SkillVfx
    public Sprite[] heroFrames = new Sprite[4];         // FrameTier
    public Sprite[] itemFrames = new Sprite[4];         // FrameTier
    public Sprite worldMapBackground;
    public Sprite splashBackground;

    [Header("Priority Pack 1: gear, UI kit, rigs")]
    public Sprite[] gearWeapons = new Sprite[10];       // tier 1-10
    public Sprite[] gearArmor = new Sprite[10];
    public Sprite[] gearAccessories = new Sprite[10];
    public Sprite[] uiKit = new Sprite[26];             // UIKitSprite
    public Sprite[] buttonSprites = new Sprite[12];     // ButtonStyle * 3 + ButtonState
    [Tooltip("Cut-out rig prefab per HeroJob (null = flat sprite).")]
    public GameObject[] heroRigs = new GameObject[10];
    [Tooltip("Cut-out rig prefab per regular-monster tier, index 0 = T1 (null = flat sprite).")]
    public GameObject[] monsterRigs = new GameObject[10];

    /// <summary>English in-game names of the Nusantara relics (index = RelicIcon).</summary>
    public static readonly string[] RelicNames =
    {
        "Golden Gong", "Sacred Kris Sheath", "Majapahit Seal", "Royal Spice Box", "Terracotta Urn", "Jade Garuda Pendant",
        "Meteoric Pamor Ore", "Spirit Lotus", "Jamu Elixir", "Bronze Temple Key", "Summoning Bell", "Sacred Water Vessel"
    };

    /// <summary>English display names of the town NPCs (index = NpcPortrait).</summary>
    public static readonly string[] NpcNames = { "Patih of Trowulan", "Empu of the Besalen", "Tabib of Balai Usada", "Saudagar of Pasar Bubat" };

    private static MajapahitArtDatabase cached;
    private static bool loadAttempted;

    /// <summary>The project's art database, loaded once from Resources. Null if it hasn't been built yet.</summary>
    public static MajapahitArtDatabase Get()
    {
        if (cached == null && !loadAttempted)
        {
            loadAttempted = true;
            cached = Resources.Load<MajapahitArtDatabase>(RESOURCES_PATH);
        }
        return cached;
    }

    /// <summary>Editor / tests: replace the active database.</summary>
    public static void SetActive(MajapahitArtDatabase db)
    {
        cached = db;
        loadAttempted = true;
    }

    private static Sprite At(Sprite[] arr, int index) => arr != null && index >= 0 && index < arr.Length ? arr[index] : null;
    private static int TierIndex(int tier) => tier - 1;

    // ------------------------------------------------------------------ Static lookups (null-safe)

    public static Sprite Hero(HeroJob job) { MajapahitArtDatabase db = Get(); return db != null ? At(db.heroJobSprites, (int)job) : null; }
    public static Sprite Monster(int tier) { MajapahitArtDatabase db = Get(); return db != null ? At(db.monsterSprites, TierIndex(tier)) : null; }
    public static Sprite Boss(int tier) { MajapahitArtDatabase db = Get(); return db != null ? At(db.bossSprites, TierIndex(tier)) : null; }
    public static Sprite Region(int tier) { MajapahitArtDatabase db = Get(); return db != null ? At(db.regionSprites, TierIndex(tier)) : null; }
    public static Sprite Building(TownBuildingType type) { MajapahitArtDatabase db = Get(); return db != null ? At(db.buildingSprites, (int)type) : null; }
    public static Sprite Currency(CurrencyIcon icon) { MajapahitArtDatabase db = Get(); return db != null ? At(db.currencyIcons, (int)icon) : null; }
    public static Sprite Buff(BuffIcon icon) { MajapahitArtDatabase db = Get(); return db != null ? At(db.buffIcons, (int)icon) : null; }
    public static Sprite BlueprintIcon(int tier) { MajapahitArtDatabase db = Get(); return db != null ? At(db.blueprintIcons, TierIndex(tier)) : null; }

    public static Sprite Nav(NavIcon icon) { MajapahitArtDatabase db = Get(); return db != null ? At(db.navIcons, (int)icon) : null; }
    public static Sprite Npc(NpcPortrait npc) { MajapahitArtDatabase db = Get(); return db != null ? At(db.npcPortraits, (int)npc) : null; }
    public static Sprite Quest(QuestBadge badge) { MajapahitArtDatabase db = Get(); return db != null ? At(db.questBadges, (int)badge) : null; }
    public static Sprite Relic(RelicIcon relic) { MajapahitArtDatabase db = Get(); return db != null ? At(db.relicIcons, (int)relic) : null; }
    public static Sprite Prop(TownProp prop) { MajapahitArtDatabase db = Get(); return db != null ? At(db.townProps, (int)prop) : null; }
    public static Sprite Vfx(SkillVfx vfx) { MajapahitArtDatabase db = Get(); return db != null ? At(db.skillVfx, (int)vfx) : null; }
    public static Sprite Kit(UIKitSprite sprite) { MajapahitArtDatabase db = Get(); return db != null ? At(db.uiKit, (int)sprite) : null; }
    public static Sprite Button(ButtonStyle style, ButtonState state) { MajapahitArtDatabase db = Get(); return db != null ? At(db.buttonSprites, (int)style * 3 + (int)state) : null; }
    public static GameObject HeroRig(HeroJob job) { MajapahitArtDatabase db = Get(); return db != null && db.heroRigs != null && (int)job < db.heroRigs.Length ? db.heroRigs[(int)job] : null; }
    public static GameObject MonsterRig(int tier) { MajapahitArtDatabase db = Get(); int i = TierIndex(tier); return db != null && db.monsterRigs != null && i >= 0 && i < db.monsterRigs.Length ? db.monsterRigs[i] : null; }

    /// <summary>Generic (non-blueprint) gear art for a slot and tier 1-10; null when the gear pack is missing.</summary>
    public static Sprite Gear(EquipSlot slot, int tier)
    {
        MajapahitArtDatabase db = Get();
        if (db == null) return null;
        int i = Mathf.Clamp(tier, 1, 10) - 1;
        switch (slot)
        {
            case EquipSlot.Weapon: return At(db.gearWeapons, i);
            case EquipSlot.Armor: return At(db.gearArmor, i);
            default: return At(db.gearAccessories, i);
        }
    }

    public static Sprite WorldMapBackground() { MajapahitArtDatabase db = Get(); return db != null ? db.worldMapBackground : null; }
    public static Sprite SplashBackground() { MajapahitArtDatabase db = Get(); return db != null ? db.splashBackground : null; }

    public static string RelicName(RelicIcon relic) => RelicNames[(int)relic];
    public static string NpcName(NpcPortrait npc) => NpcNames[(int)npc];

    /// <summary>Item rarity → card frame tier (five rarities share the pack's four frames).</summary>
    public static FrameTier FrameTierFor(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Rare: return FrameTier.Rare;
            case ItemRarity.Epic: return FrameTier.Heroic;
            case ItemRarity.Legendary: return FrameTier.Legendary;
            default: return FrameTier.Common;
        }
    }

    /// <summary>Hero grade → card frame tier.</summary>
    public static FrameTier FrameTierFor(HeroGrade grade)
    {
        switch (grade)
        {
            case HeroGrade.Rare: return FrameTier.Rare;
            case HeroGrade.Heroic: return FrameTier.Heroic;
            case HeroGrade.Legendary: return FrameTier.Legendary;
            default: return FrameTier.Common;
        }
    }

    public static Sprite ItemFrame(ItemRarity rarity) { MajapahitArtDatabase db = Get(); return db != null ? At(db.itemFrames, (int)FrameTierFor(rarity)) : null; }
    public static Sprite HeroFrame(HeroGrade grade) { MajapahitArtDatabase db = Get(); return db != null ? At(db.heroFrames, (int)FrameTierFor(grade)) : null; }

    /// <summary>Signature skill impact of each job (index = HeroJob).</summary>
    public static SkillVfx JobSkillVfx(HeroJob job)
    {
        switch (job)
        {
            case HeroJob.Bhayangkara: return SkillVfx.PamorShield;
            case HeroJob.Pemanah: return SkillVfx.ArrowRainBurst;
            case HeroJob.Brahmana: return SkillVfx.SuryaNova;
            case HeroJob.Tabib: return SkillVfx.TirtaAmertaHeal;
            case HeroJob.PendekarSilat: return SkillVfx.WhiteTigerFlurry;
            case HeroJob.TelikSandi: return SkillVfx.KrisSlash;
            case HeroJob.EmpuKeris: return SkillVfx.BesalenForgeSparks;
            case HeroJob.Pawang: return SkillVfx.HeavyImpact;
            case HeroJob.Resi: return SkillVfx.BlackMistHex;
            default: return SkillVfx.PiercingThrust;
        }
    }

    /// <summary>Basic-attack impact by job: blades slash, archers pierce, everyone else lands a heavy blow.</summary>
    public static SkillVfx JobBasicHitVfx(HeroJob job)
    {
        switch (job)
        {
            case HeroJob.TelikSandi:
            case HeroJob.PendekarSilat:
            case HeroJob.EmpuKeris: return SkillVfx.KrisSlash;
            case HeroJob.Pemanah:
            case HeroJob.Senopati: return SkillVfx.PiercingThrust;
            default: return SkillVfx.HeavyImpact;
        }
    }

    /// <summary>The NPC who presents each building's panel (FTUE banners, dialogue headers).</summary>
    public static NpcPortrait BuildingHost(TownBuildingType type)
    {
        switch (type)
        {
            case TownBuildingType.Blacksmith: return NpcPortrait.EmpuBesalen;
            case TownBuildingType.Clinic: return NpcPortrait.TabibBalaiUsada;
            case TownBuildingType.Market: return NpcPortrait.SaudagarPasar;
            default: return NpcPortrait.PatihTrowulan;
        }
    }

    public static Sprite Hazard(MapHazard hazard)
    {
        if (hazard == MapHazard.None) return null;
        MajapahitArtDatabase db = Get();
        return db != null ? At(db.hazardIcons, (int)hazard) : null;
    }

    public static string MonsterName(int tier)
    {
        int i = TierIndex(tier);
        return i >= 0 && i < MonsterNames.Length ? MonsterNames[i] : "Monster";
    }

    /// <summary>
    /// Icon for any equipment item. Boss-blueprint gear (passives T1-T10) shows its own artwork; other gear shows the
    /// slot + tier art from the gear pack, or (without it) a representative piece of its slot
    /// (Weapon = Dragonfang Kris, Armor = Purwo Mantra Robe, Accessory = Signet).
    /// </summary>
    public static Sprite Equipment(EquipmentItem item)
    {
        if (item == null) return null;
        int passiveTier = (int)item.passive;
        if (passiveTier >= 1 && passiveTier <= 10) return BlueprintIcon(passiveTier);
        Sprite gear = Gear(item.slot, item.tier);
        if (gear != null) return gear;

        switch (item.slot)
        {
            case EquipSlot.Weapon: return BlueprintIcon(2);
            case EquipSlot.Armor: return BlueprintIcon(5);
            default: return BlueprintIcon(9);
        }
    }

    public static Sprite Blueprint(EquipmentBlueprint bp) => bp != null ? BlueprintIcon(bp.tier) : null;

    /// <summary>Royal Decree badge (quest/achievement art).</summary>
    public static QuestBadge DecreeBadge(DecreeType type)
    {
        switch (type)
        {
            case DecreeType.ForgeItems: return QuestBadge.ForgeGear;
            case DecreeType.EnhanceEquipment: return QuestBadge.EnhanceItems;
            case DecreeType.DefeatRegionBoss: return QuestBadge.DefeatBoss;
            case DecreeType.SellItemsAtMarket: return QuestBadge.TradeGoods;
            case DecreeType.RecruitHeroes: return QuestBadge.RecruitHeroes;
            case DecreeType.SlayMonsters: return QuestBadge.HuntMonsters;
            case DecreeType.ReforgeSubStats: return QuestBadge.SquadTraining;
            case DecreeType.UpgradeBuilding: return QuestBadge.UpgradeBuildings;
            default: return QuestBadge.CollectTaxes;
        }
    }

    public static Sprite Decree(DecreeType type) => Quest(DecreeBadge(type));

    public static Sprite MerchantOfferIcon(MerchantOffer offer)
    {
        if (offer == null) return null;
        switch (offer.type)
        {
            case MerchantOfferType.RajahCharms: return Currency(CurrencyIcon.RajahCharm);
            case MerchantOfferType.MonsterMaterials: return Currency(CurrencyIcon.MonsterMaterials);
            case MerchantOfferType.PamorDust: return Currency(CurrencyIcon.PamorDust);
            default:
                EquipmentBlueprint bp = RegionBossManager.Instance != null
                    ? RegionBossManager.Instance.unlockedBlueprints.Find(b => b.blueprintId == offer.blueprintId)
                    : null;
                return bp != null ? Blueprint(bp) : Currency(CurrencyIcon.MonsterMaterials);
        }
    }

    public static Sprite PrestigeNodeIcon(PrestigeNode node)
    {
        switch (node)
        {
            case PrestigeNode.WilwatiktaTreasury: return Buff(BuffIcon.GoldTax);
            case PrestigeNode.EmpuMastery: return BlueprintIcon(8);
            case PrestigeNode.NusantaraVanguard: return Buff(BuffIcon.SquadAttack);
            default: return Currency(CurrencyIcon.RajahCharm);
        }
    }

    /// <summary>Icon for an equipment passive: status icons for immunities, buff icons for stat passives.</summary>
    public static Sprite Passive(EquipmentPassive passive)
    {
        switch (passive)
        {
            case EquipmentPassive.SwampVenom: return Buff(BuffIcon.ForestPoison);
            case EquipmentPassive.CragBreaker: return Hazard(MapHazard.HeavyArmor);
            case EquipmentPassive.VolcanicHeart: return Hazard(MapHazard.MagmaBurn);
            case EquipmentPassive.SacredWard: return Hazard(MapHazard.UndeadCurse);
            case EquipmentPassive.OceanGale:
            case EquipmentPassive.GrandPamor: return Buff(BuffIcon.Haste);
            case EquipmentPassive.NusantaraBastion: return Buff(BuffIcon.SquadDefense);
            case EquipmentPassive.LivingRoots:
            case EquipmentPassive.TidalBlessing: return Buff(BuffIcon.SquadDefense);
            case EquipmentPassive.WilwatiktaRadiance: return Buff(BuffIcon.GoldTax);
            case EquipmentPassive.SmithsOath:
            case EquipmentPassive.PamorRadiance: return Buff(BuffIcon.SquadAttack);
            default: return null;
        }
    }

    /// <summary>Counts assigned rig prefabs (heroes + monsters).</summary>
    public int CountRigs()
    {
        int n = 0;
        if (heroRigs != null) foreach (GameObject g in heroRigs) if (g != null) n++;
        if (monsterRigs != null) foreach (GameObject g in monsterRigs) if (g != null) n++;
        return n;
    }

    /// <summary>Counts filled sprite slots (Editor validation and QC).</summary>
    public int CountAssigned()
    {
        int n = 0;
        Sprite[][] all = { heroJobSprites, monsterSprites, bossSprites, regionSprites, blueprintIcons, buildingSprites, currencyIcons, hazardIcons, hazardBadgeIcons, buffIcons,
                           navIcons, npcPortraits, questBadges, relicIcons, townProps, skillVfx, heroFrames, itemFrames,
                           gearWeapons, gearArmor, gearAccessories, uiKit, buttonSprites };
        foreach (Sprite[] arr in all)
        {
            if (arr == null) continue;
            foreach (Sprite s in arr) if (s != null) n++;
        }
        if (worldMapBackground != null) n++;
        if (splashBackground != null) n++;
        return n;
    }
}
