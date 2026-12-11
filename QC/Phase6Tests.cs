using System; using System.Collections.Generic; using System.Reflection;
public static class Phase6Tests {
  static int pass=0, fail=0;
  static void Check(string n,bool ok,string d=""){ if(ok){pass++;Console.WriteLine("PASS "+n);} else {fail++;Console.WriteLine("FAIL "+n+" "+d);} }
  static T Mk<T>() where T: new(){ var t=new T(); var aw=typeof(T).GetMethod("Awake",BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public); if(aw!=null) aw.Invoke(t,null); return t; }
  static void Start(object o){ var st=o.GetType().GetMethod("Start",BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public); if(st!=null) st.Invoke(o,null); }
  static HeroAgent Hero(HeroJob j){ var h=new HeroAgent(); h.job=j; h.maxHP=100; h.currentHP=100; h.baseAttack=20; return h; }
  static EquipmentItem RareItem(int tier){ var it=new EquipmentItem{itemName="Test Kris",slot=EquipSlot.Weapon,tier=tier,rarity=ItemRarity.Rare,baseMainStat=40};
    it.subStats.Add(new SubStat{statName=SubStatNames.GoldFind,value=12.3f}); it.subStats.Add(new SubStat{statName=SubStatNames.CritRate,value=9.9f}); return it; }

  public static int Run(){
    Console.WriteLine("\n=== Phase 6 tests ===");
    var eco=GuildEconomyManager.Instance; var smith=BlacksmithManager.Instance; var shop=TownShopManager.Instance; var town=TownUpgradeManager.Instance;
    System.IO.Directory.CreateDirectory("/tmp/qc/save"); foreach(var f in System.IO.Directory.GetFiles("/tmp/qc/save")) System.IO.File.Delete(f);
    UnityEngine.Application.persistentDataPath="/tmp/qc/save";
    var save=Mk<SaveAndOfflineManager>(); var bosses=Mk<RegionBossManager>(); var world=WorldMapManager.Instance;
    Start(shop); // Unity runs every Start after all Awakes: the shop subscribes to OnDailyReset here

    // ---------- 1. Reroll math
    var it=RareItem(3);
    Check("Reroll cost T3: 450 Gobog / 60 Dust", it.GetRerollGoldCost(false)==450 && it.GetRerollDustCost(false)==60);
    Check("Locked reroll costs double (900 / 120)", it.GetRerollGoldCost(true)==900 && it.GetRerollDustCost(true)==120);
    it.rerollCount=2; Check("Escalation +25% per reforge (2 uses -> 675)", it.GetRerollGoldCost(false)==675 && it.GetRerollDustCost(false)==90); it.rerollCount=0;

    eco.guildTreasuryGold=10000; eco.enhancementDust=1000;
    var h=Hero(HeroJob.TelikSandi); h.equippedItems[EquipSlot.Weapon]=it;
    float gfBefore=h.Passives.goldFindBonus;
    int ver=it.statVersion;
    bool ok=smith.TryRerollSubStats(it,0);
    Check("Locked reroll: success, exact cost charged", ok && eco.guildTreasuryGold==10000-900 && eco.enhancementDust==1000-120, eco.guildTreasuryGold+"/"+eco.enhancementDust);
    Check("Locked sub-stat kept (GoldFind 12.3)", it.subStats[0].statName==SubStatNames.GoldFind && Math.Abs(it.subStats[0].value-12.3f)<1e-4);
    Check("Sub-stat count preserved, rerollCount+1, statVersion bumped", it.subStats.Count==2 && it.rerollCount==1 && it.statVersion==ver+1);
    float min=EconomyBalanceExtensions.GetMinForgedSubStatValue(ItemRarity.Rare), max=EconomyBalanceExtensions.GetMaxForgedSubStatValue(ItemRarity.Rare);
    bool inRange=true; for(int i=0;i<200;i++){ smith.TryRerollSubStats(it,-1); eco.guildTreasuryGold=10000000; eco.enhancementDust=1000000; foreach(var s in it.subStats) if(s.value<min-0.05f||s.value>max+0.05f) inRange=false; }
    Check("200 rerolls: values within Rare forge range", inRange, min+".."+max);
    float expectGF=0f; foreach(var s in it.subStats) if(s.statName==SubStatNames.GoldFind) expectGF+=s.value/100f;
    Check("Wearer's cached modifiers rebuilt after reroll", Math.Abs(h.Passives.goldFindBonus-expectGF)<1e-5, h.Passives.goldFindBonus+" vs "+expectGF);
    var common=new EquipmentItem{tier=1,rarity=ItemRarity.Common}; long g0=eco.guildTreasuryGold;
    Check("Common item (no sub-stats) rejected, no charge", !smith.TryRerollSubStats(common) && eco.guildTreasuryGold==g0);
    Check("Invalid lock index rejected", !smith.TryRerollSubStats(it,5));
    var single=new EquipmentItem{tier=1,rarity=ItemRarity.Uncommon}; single.subStats.Add(new SubStat{statName="CritRate",value=8});
    Check("Locking the only sub-stat rejected", !smith.TryRerollSubStats(single,0));
    eco.guildTreasuryGold=10; long d0=eco.enhancementDust;
    Check("Insufficient Gobog: rejected, nothing spent", !smith.TryRerollSubStats(it) && eco.guildTreasuryGold==10 && eco.enhancementDust==d0);

    // ---------- 2. Hot Demand
    var seen=new HashSet<EquipSlot>(); for(int d=1; d<=31; d++) seen.Add(EconomyBalanceExtensions.GetHotDemandSlot(20261200+d));
    Check("Hot Demand rotates through all 3 slots in a month", seen.Count==3);
    Check("Hot Demand deterministic per day", EconomyBalanceExtensions.GetHotDemandSlot(20261209)==EconomyBalanceExtensions.GetHotDemandSlot(20261209));
    shop.RefreshHotDemand(20261209);
    var hotItem=new EquipmentItem{slot=shop.hotDemandSlot,tier=2,rarity=ItemRarity.Rare};
    var coldItem=new EquipmentItem{slot=(EquipSlot)(((int)shop.hotDemandSlot+1)%3),tier=2,rarity=ItemRarity.Rare};
    int hot=shop.GetSellPrice(hotItem), cold=shop.GetSellPrice(coldItem);
    Check("Hot Demand item sells for +50%", hot==(int)Math.Round(cold*1.5f) && hot>cold, hot+" vs "+cold);

    // ---------- 3. Expedition Rations
    var z4=new MapZoneData{zoneId="z4",mapTier=4}; z4.assignedHeroes.Add(Hero(HeroJob.Pemanah));
    eco.guildTreasuryGold=1000; Check("T4: no rations", WorldMapManager.PayExpeditionRations(z4,eco) && eco.guildTreasuryGold==1000);
    var z5=new MapZoneData{zoneId="z5",mapTier=5}; for(int i=0;i<4;i++) z5.assignedHeroes.Add(Hero(HeroJob.Pemanah));
    int per=EconomyBalanceExtensions.GetRationPerHero(5);
    Check("T5 ration = ceil(3% of kill Gobog) per hero", per==(int)Math.Ceiling(WorldMapManager.GetGoldPerKill(5)*0.03f) && per>0, per.ToString());
    Check("Supplied: pays rations for 4 living heroes", WorldMapManager.PayExpeditionRations(z5,eco) && eco.guildTreasuryGold==1000-per*4 && !z5.isUnderSupplied);
    z5.assignedHeroes[0].currentHP=0; long before=eco.guildTreasuryGold; WorldMapManager.PayExpeditionRations(z5,eco);
    Check("KO heroes eat no rations", eco.guildTreasuryGold==before-per*3);
    eco.guildTreasuryGold=1;
    Check("Treasury short: spends the rest, never negative, flags 85%", !WorldMapManager.PayExpeditionRations(z5,eco) && eco.guildTreasuryGold==0 && z5.isUnderSupplied);
    eco.guildTreasuryGold=100000; WorldMapManager.PayExpeditionRations(z5,eco);
    Check("Resupplied once gold returns", !z5.isUnderSupplied);

    // ---------- 4. Daily Decrees
    var q=Mk<RoyalDecreeQuestManager>(); Start(q);
    int day=20261209; q.GenerateDailyDecrees(day);
    var types=new HashSet<DecreeType>(); foreach(var dd in q.activeDecrees) types.Add(dd.type);
    Check("5 distinct daily decrees", q.activeDecrees.Count==5 && types.Count==5);
    var firstType=q.activeDecrees[0].type; q.GenerateDailyDecrees(day);
    Check("Same UTC day -> same decrees (reinstall safe)", q.activeDecrees[0].type==firstType);
    int fd=day; while(true){ q.GenerateDailyDecrees(fd); bool has=false; foreach(var dd in q.activeDecrees) if(dd.type==DecreeType.ForgeItems) has=true; if(has) break; fd++; }
    var forge=q.activeDecrees.Find(x=>x.type==DecreeType.ForgeItems);
    eco.guildTreasuryGold=1000000; eco.monsterMaterials=100000;
    smith.CraftEquipment(EquipSlot.Weapon,1,1f); smith.CraftEquipment(EquipSlot.Armor,1,1f);
    Check("Crafting advances 'Forge 3 Items' via OnItemCrafted (2/3)", forge.progress==2, forge.progress.ToString());
    int fi=q.activeDecrees.IndexOf(forge);
    Check("Unfinished decree can't be claimed", !q.TryClaimDecree(fi));
    smith.CraftEquipment(EquipSlot.Weapon,1,1f); smith.CraftEquipment(EquipSlot.Weapon,1,1f);
    Check("Progress clamps at target (3/3)", forge.progress==3);
    long gB=eco.guildTreasuryGold; int dB=eco.enhancementDust, cB=eco.protectionScrolls;
    Check("Claim grants the listed reward", q.TryClaimDecree(fi) && eco.guildTreasuryGold==gB+forge.rewardGold && eco.enhancementDust==dB+forge.rewardDust && eco.protectionScrolls==cB+forge.rewardCharms);
    Check("Double claim blocked", !q.TryClaimDecree(fi));
    Check("Chest locked until 5/5 claimed", !q.CanClaimChest && !q.TryClaimDailyChest());
    for(int i=0;i<q.activeDecrees.Count;i++){ var dd=q.activeDecrees[i]; dd.progress=dd.target; q.TryClaimDecree(i); }
    int charms=eco.protectionScrolls;
    Check("5/5 Daily Completion Chest opens once (+2 Rajah Charms)", q.TryClaimDailyChest() && eco.protectionScrolls==charms+2 && !q.TryClaimDailyChest());
    // enhance attempts count only real attempts
    q.GenerateDailyDecrees(fd); int ed=fd; while(!q.activeDecrees.Exists(x=>x.type==DecreeType.EnhanceEquipment)){ ed++; q.GenerateDailyDecrees(ed);} var enh=q.activeDecrees.Find(x=>x.type==DecreeType.EnhanceEquipment);
    eco.enhancementDust=0; smith.TryUpgradeEquipment(new EquipmentItem{tier=1},false);
    Check("Rejected enhance (no Pamor Dust) doesn't count", enh.progress==0);
    eco.enhancementDust=100000; eco.guildTreasuryGold=100000; smith.TryUpgradeEquipment(new EquipmentItem{tier=1},false);
    Check("Real enhance attempt counts", enh.progress==1);
    // daily rollover through SaveAndOfflineManager
    Start(save); // no-op start (LoadGame) is fine with no file? guard below
    save.lastDailyResetUtcDay=20261209;
    var resetFired=0; save.OnDailyReset+=k=>resetFired++;
    bool same=save.CheckDailyRollover(new DateTime(2026,12,9,23,59,0,DateTimeKind.Utc));
    bool next=save.CheckDailyRollover(new DateTime(2026,12,10,0,0,1,DateTimeKind.Utc));
    Check("UTC rollover: same day no reset, next day resets once", !same && next && resetFired==1 && save.lastDailyResetUtcDay==20261210);
    Check("Rollover regenerated decrees (claims cleared)", q.ClaimedCount==0 && !q.chestClaimed && q.activeDecrees.Count==5);
    Check("Rollover moved Hot Demand to the new day", shop.hotDemandDayKey==20261210);
    // save round-trip
    q.activeDecrees[1].progress=1; var dsave=q.BuildSaveData(); var q2types=q.activeDecrees[1].type;
    q.GenerateDailyDecrees(19990101); q.ApplySaveData(dsave);
    Check("Decree save round-trip", q.activeDecrees[1].type==q2types && q.activeDecrees[1].progress==1);

    // ---------- 5. Merchant
    bool open; double secs;
    EconomyBalanceExtensions.GetMerchantWindow(new DateTime(2026,12,9,0,30,0,DateTimeKind.Utc),out open,out secs);
    Check("Merchant open 00:30 UTC, leaves in 1.5h", open && Math.Abs(secs-5400)<1);
    EconomyBalanceExtensions.GetMerchantWindow(new DateTime(2026,12,9,3,0,0,DateTimeKind.Utc),out open,out secs);
    Check("Merchant closed 03:00 UTC, returns 08:00", !open && Math.Abs(secs-5*3600)<1);
    q.RefreshMerchant(new DateTime(2026,12,9,16,10,0,DateTimeKind.Utc));
    Check("3 offers at 40% off", q.IsMerchantOpen && q.merchantOffers.Count==3 && q.merchantOffers.TrueForAll(o=>o.price==(long)Math.Round(o.originalPrice*0.6)));
    eco.guildTreasuryGold=100000; long pr=q.merchantOffers[0].price;
    Check("Buy with Gobog: charged once, sold out after", q.TryBuyMerchantOfferWithGobog(0) && eco.guildTreasuryGold==100000-pr && !q.TryBuyMerchantOfferWithGobog(0));
    MonetizationAndIAPManager.Instance.AdProvider=new WatchedAd();
    bool adOk=false; q.TryBuyMerchantOfferWithAd(1,r=>adOk=r); bool ad2=true; q.TryBuyMerchantOfferWithAd(2,r=>ad2=r);
    Check("One ad purchase per visit", adOk && !ad2);
    q.RefreshMerchant(new DateTime(2026,12,9,19,0,0,DateTimeKind.Utc));
    MonetizationAndIAPManager.Instance.AdProvider=null;
    Check("Closed merchant can't sell", !q.IsMerchantOpen && !q.TryBuyMerchantOfferWithGobog(2));
    q.RefreshMerchant(new DateTime(2026,12,10,0,5,0,DateTimeKind.Utc));
    Check("Next visit restocks", q.IsMerchantOpen && !q.merchantPurchased[0] && !q.merchantAdUsed);

    // ---------- 6. Sumpah Palapa
    var p=Mk<SumpahPalapaPrestigeManager>(); Start(p);
    Check("Seal formula: 1,000,000 tax + T8 = 31 + 24 = 55", SumpahPalapaPrestigeManager.CalculateSeals(1000000,8)==55);
    Check("No seals below T8", SumpahPalapaPrestigeManager.CalculateSeals(99999999,7)==0);
    eco.guildTreasuryGold=0; var taxHero=Hero(HeroJob.Pemanah); eco.AddHeroGoldAndTax(taxHero,1000);
    Check("Run tax tracked via OnTaxCollected", p.runTaxEarned==300, p.runTaxEarned.ToString());
    eco.guildTreasuryGold=777777;
    Check("Locked before T8: Ascend refused, nothing reset", p.Ascend()==0 && eco.guildTreasuryGold==777777);
    // world state to reset
    bosses.regionBosses.Add(new RegionBossData{bossName="Buto Ijo",targetZoneId="zone_t1",maxHP=100,currentHP=40,currentZoneKills=17,isBossSpawned=true,isEnraged=true,dropBlueprint=new EquipmentBlueprint{blueprintId="bp_t1",isUnlocked=true}});
    town.SetBuildingLevel(TownBuildingType.Tavern,9); town.SetBuildingLevel(TownBuildingType.Blacksmith,7);
    eco.monsterMaterials=5555; eco.enhancementDust=4321; eco.protectionScrolls=7;
    var iap=MonetizationAndIAPManager.Instance; iap.entitlements.hasVipPass=true; iap.entitlements.hasAutoForge=true;
    var keeper=Hero(HeroJob.Senopati); keeper.level=33; keeper.equippedItems[EquipSlot.Armor]=RareItem(5);
    p.nodeRanks[3]=2; // Gajah Mada's Logistics rank 2
    p.RegisterBossClear(8); p.runTaxEarned=1000000;
    Check("T8 clear unlocks Ascension", p.CanAscend && p.PreviewSeals()==55);
    int sealsBefore=p.suryaSeals; int gained=p.Ascend();
    Check("Ascend grants preview seals", gained==55 && p.suryaSeals==sealsBefore+55 && p.totalAscensions==1);
    Check("Reset: treasury 500, materials 100", eco.guildTreasuryGold==500 && eco.monsterMaterials==100);
    Check("Reset: all buildings Lv.1", town.buildings.TrueForAll(b=>b.level==1));
    var bb=bosses.regionBosses[0];
    Check("Reset: boss kills 0, raid cleared, HP full", bb.currentZoneKills==0 && !bb.isBossSpawned && !bb.isEnraged && bb.currentHP==bb.maxHP);
    Check("Kept: Pamor Dust, Blueprint unlock", eco.enhancementDust==4321 && bb.dropBlueprint.isUnlocked);
    Check("Kept + Logistics: Rajah Charms 7 + 2x2 = 11", eco.protectionScrolls==11, eco.protectionScrolls.ToString());
    Check("Kept: IAP entitlements", iap.entitlements.hasVipPass && iap.entitlements.hasAutoForge);
    Check("Kept: heroes' levels & gear", keeper.level==33 && keeper.GetEquipped(EquipSlot.Armor)!=null);
    Check("Run stats reset; can't ascend again immediately", p.runTaxEarned==0 && p.runHighestBossTier==0 && !p.CanAscend && p.Ascend()==0);
    Check("Lifetime highest boss tier kept (decree/merchant scaling)", p.lifetimeHighestBossTier==8);
    iap.entitlements.hasVipPass=false; iap.entitlements.hasAutoForge=false;
    // Tech tree
    p.suryaSeals=1000; p.nodeRanks=new int[4];
    Check("Node cost scales with rank (8, 16, 24...)", SumpahPalapaPrestigeManager.GetNodeCost(PrestigeNode.WilwatiktaTreasury,0)==8 && SumpahPalapaPrestigeManager.GetNodeCost(PrestigeNode.WilwatiktaTreasury,2)==24);
    p.TryUpgradeNode(PrestigeNode.WilwatiktaTreasury); p.TryUpgradeNode(PrestigeNode.WilwatiktaTreasury);
    Check("Upgrade spends seals (8+16)", p.suryaSeals==1000-24 && p.nodeRanks[0]==2);
    eco.guildTreasuryGold=0; var th=Hero(HeroJob.Pemanah); th.personalGold=0; int credit=eco.AddHeroGoldAndTax(th,100);
    Check("Wilwatikta Treasury r2: treasury +30%, hero share unchanged", credit==39 && eco.guildTreasuryGold==39 && th.personalGold==70, credit+"/"+th.personalGold);
    var sq=new List<HeroAgent>{Hero(HeroJob.Pemanah)}; float dr,db; int cpBase=SquadSynergyCalculator.CalculateEffectiveSquadCP(sq,MapHazard.None,out dr,out db);
    p.TryUpgradeNode(PrestigeNode.NusantaraVanguard);
    int cpV=SquadSynergyCalculator.CalculateEffectiveSquadCP(sq,MapHazard.None,out dr,out db);
    Check("Nusantara Vanguard r1: +10% squad CP", cpV==(int)Math.Round(cpBase*1.1f), cpV+" vs "+cpBase);
    for(int i=0;i<10;i++) p.TryUpgradeNode(PrestigeNode.EmpuMastery);
    Check("Empu Mastery caps at 5 ranks (-50% forge cost floor)", p.nodeRanks[1]==5 && Math.Abs(SumpahPalapaPrestigeManager.ForgeCostMultiplier-0.5f)<1e-5 && smith.GetForgeGoldPrice(1)==50);
    Check("Pasar Bubat prices ignore the forge discount", smith.GetCraftGoldCost(1)==100);
    p.suryaSeals=0; Check("Not enough seals: upgrade refused", !p.TryUpgradeNode(PrestigeNode.GajahMadaLogistics));
    var ps=p.BuildSaveData(); p.nodeRanks=new int[4]; p.suryaSeals=0; p.ApplySaveData(ps);
    Check("Prestige save round-trip", p.nodeRanks[0]==2 && p.nodeRanks[1]==5 && p.nodeRanks[2]==1 && p.lifetimeHighestBossTier==8);
    var tampered=new PrestigeSaveData{nodeRanks=new List<int>{99,-3}}; p.ApplySaveData(tampered);
    Check("Corrupt/old prestige data clamped safely", p.nodeRanks[0]==10 && p.nodeRanks[1]==0 && p.nodeRanks[2]==0 && p.nodeRanks[3]==0);
    p.nodeRanks=new int[4];

    // ---------- 7. Save migration through the real ApplySaveData path
    var apply=typeof(SaveAndOfflineManager).GetMethod("ApplySaveData",BindingFlags.NonPublic|BindingFlags.Instance);
    var v3=new GameSaveData{saveVersion=3,guildTreasuryGold=1234,iapEntitlements=new PlayerIAPEntitlements()};
    apply.Invoke(save,new object[]{v3});
    Check("v3 save: existing player skips the new tutorial", save.tutorial.isTutorialCompleted);
    Check("v3 save: prestige defaults to zero, nothing crashes", p.suryaSeals==0 && p.nodeRanks[0]==0 && eco.guildTreasuryGold==1234);
    var v4=new GameSaveData{guildTreasuryGold=50,iapEntitlements=new PlayerIAPEntitlements(),lastDailyResetUtcDay=20261210};
    v4.tutorial.currentStep=2; v4.prestige.suryaSeals=42; v4.prestige.nodeRanks=new List<int>{1,0,3,0};
    apply.Invoke(save,new object[]{v4});
    Check("v4 save: tutorial step, seals, ranks, daily day restored", !save.tutorial.isTutorialCompleted && save.tutorial.currentStep==2 && p.suryaSeals==42 && p.nodeRanks[2]==3 && save.lastDailyResetUtcDay==20261210);
    p.nodeRanks=new int[4]; p.suryaSeals=0;

    var fresh=new GameSaveData();
    Check("v4 defaults exist for missing fields", fresh.prestige!=null && fresh.decrees!=null && fresh.tutorial!=null && fresh.lastDailyResetUtcDay==0 && fresh.saveVersion==4 && !fresh.tutorial.isTutorialCompleted);

    Console.WriteLine($"\nPHASE 6 RESULT {pass}/{pass+fail} passed");
    return fail;
  }
  class WatchedAd : IRewardedAdProvider { public bool IsAdReady=>true; public void ShowRewardedAd(Action<bool> cb)=>cb(true); }
}
