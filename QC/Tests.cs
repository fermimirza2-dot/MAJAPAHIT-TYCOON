using System; using System.Collections.Generic; using System.Reflection;
public static class Tests {
  static int pass=0, fail=0;
  static void Check(string name, bool ok, string detail=""){ if(ok){pass++;Console.WriteLine("PASS "+name);} else {fail++;Console.WriteLine("FAIL "+name+" "+detail);} }
  static T Mk<T>() where T: new(){ var t=new T(); var aw=typeof(T).GetMethod("Awake",BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public); if(aw!=null) aw.Invoke(t,null); return t; }
  static HeroAgent Hero(HeroJob j,int lvl=1){ var h=new HeroAgent(); h.job=j; h.level=lvl; h.maxHP=100; h.currentHP=100; h.baseAttack=20; return h; }
  public static int Main(){
    var eco=Mk<GuildEconomyManager>(); var town=Mk<TownUpgradeManager>(); var smith=Mk<BlacksmithManager>(); var shop=Mk<TownShopManager>(); var iap=Mk<MonetizationAndIAPManager>();
    // 1 NumberFormatter invariant
    Check("Format 1250->1,250", NumberFormatter.FormatCompact(1250)=="1,250");
    Check("Format 12500->12.5K", NumberFormatter.FormatCompact(12500)=="12.5K");
    Check("Format 3.4M", NumberFormatter.FormatCompact(3400000)=="3.40M");
    // 2 Synergy: KO hero excluded
    var sq=new List<HeroAgent>{Hero(HeroJob.Bhayangkara),Hero(HeroJob.Pemanah),Hero(HeroJob.Brahmana),Hero(HeroJob.Tabib)};
    float d,r; int cpAll=SquadSynergyCalculator.CalculateEffectiveSquadCP(sq,MapHazard.None,out d,out r);
    var syn=SquadSynergyCalculator.EvaluateSquadSynergies(sq);
    Check("4 jobs -> Expedition + Java Sanctifiers", syn.Count==2 && syn.Contains(SquadSynergyCalculator.NusantaraExpedition) && syn.Contains(SquadSynergyCalculator.JavaSanctifiers), "count="+syn.Count);
    int raw=0; foreach(var h in sq) raw+=h.CalculateCombatPower();
    Check("CP mult 1+0.25+0.20", cpAll==(int)Math.Round(raw*1.45f), cpAll+" vs "+raw);
    // Undead curse countered by Java Sanctifiers (secondary hazard)
    int cpUndead=SquadSynergyCalculator.CalculateEffectiveSquadCP(sq,MapHazard.UndeadCurse,out d,out r);
    Check("UndeadCurse countered (no 30% penalty)", cpUndead==cpAll);
    int cpMagma=SquadSynergyCalculator.CalculateEffectiveSquadCP(sq,MapHazard.MagmaBurn,out d,out r);
    Check("MagmaBurn uncountered -> x0.7", cpMagma==(int)Math.Round(raw*1.45f*0.7f), cpMagma.ToString());
    sq[3].currentHP=0;
    int cpKO=SquadSynergyCalculator.CalculateEffectiveSquadCP(sq,MapHazard.None,out d,out r);
    Check("KO hero removes CP and synergies", cpKO < cpAll && SquadSynergyCalculator.EvaluateSquadSynergies(sq).Count==0, cpKO.ToString());
    // Resist gear counters hazard
    sq[3].currentHP=100; var gear=new EquipmentItem{slot=EquipSlot.Armor,tier=1,baseMainStat=10}; gear.subStats.Add(new SubStat{statName=SubStatNames.FireResist,value=12});
    var sq2=new List<HeroAgent>{Hero(HeroJob.Pemanah)}; sq2[0].equippedItems[EquipSlot.Armor]=gear;
    int c1=SquadSynergyCalculator.CalculateEffectiveSquadCP(sq2,MapHazard.MagmaBurn,out d,out r), c0=SquadSynergyCalculator.CalculateEffectiveSquadCP(sq2,MapHazard.None,out d,out r);
    Check("FireResist 10+ counters MagmaBurn", c1==c0);
    // Mahapatih amplifier
    var sq3=new List<HeroAgent>{Hero(HeroJob.Senopati),Hero(HeroJob.Bhayangkara),Hero(HeroJob.EmpuKeris)};
    int rawS=0; foreach(var h in sq3) rawS+=h.CalculateCombatPower();
    int cpS=SquadSynergyCalculator.CalculateEffectiveSquadCP(sq3,MapHazard.None,out d,out r);
    Check("Mahapatih amplifies Vanguard (+30%*1.1 +25%)", cpS==(int)Math.Round(rawS*(1f+0.30f*1.1f+0.25f)), cpS+" raw "+rawS);
    Check("Damage reduction amplified 0.20*1.1", Math.Abs(r-0.22f)<1e-4);
    // 3 Economy tax
    eco.guildTreasuryGold=0; var hh=Hero(HeroJob.Pemanah); hh.personalGold=0;
    int tax=eco.AddHeroGoldAndTax(hh,100);
    Check("30% tax split", tax==30 && eco.guildTreasuryGold==30 && hh.personalGold==70);
    iap.entitlements.hasVipPass=true; tax=eco.AddHeroGoldAndTax(hh,100); iap.entitlements.hasVipPass=false;
    Check("VIP +20% tax", tax==50);
    // 4 KO + town recovery: broke hero rests at 35%
    var broke=Hero(HeroJob.Bhayangkara); broke.personalGold=0; broke.TakeDamage(500);
    Check("Broke KO hero rests to 35% HP", Math.Abs(broke.currentHP-35f)<0.01f, broke.currentHP.ToString());
    var rich=Hero(HeroJob.Bhayangkara); rich.personalGold=1000; long before=eco.guildTreasuryGold; rich.TakeDamage(500);
    Check("Rich KO hero pays & heals full", rich.currentHP==100f && rich.personalGold==970 && eco.guildTreasuryGold==before+30);
    var raid=Hero(HeroJob.Bhayangkara); raid.TakeDamage(500,false);
    Check("Raid KO stays down (no town warp)", raid.currentHP==0f && raid.IsKnockedOut);
    // 5 EXP / level
    var lv=Hero(HeroJob.Tabib); lv.AddExperience(100);
    Check("100 EXP -> Lv2", lv.level==2 && lv.experience==0, "lv="+lv.level+" exp="+lv.experience);
    var ql=Hero(HeroJob.Tabib); ql.traits.Add(TavernRecruitmentManager.CreateTraitInfo(HeroTraitType.QuickLearner)); ql.AddExperience(80);
    Check("QuickLearner +30% (80->104 -> Lv2, 4 left)", ql.level==2 && ql.experience==4);
    var cap=Hero(HeroJob.Tabib); cap.AddExperience(int.MaxValue/2);
    Check("Level capped at 50 w/o overflow", cap.level==HeroAgent.MAX_HERO_LEVEL && cap.experience==0, cap.level.ToString());
    // 6 Equip / salvage
    var eq=Hero(HeroJob.Pemanah); eco.enhancementDust=0;
    var weak=new EquipmentItem{slot=EquipSlot.Weapon,tier=1,rarity=ItemRarity.Common,baseMainStat=10};
    var strong=new EquipmentItem{slot=EquipSlot.Weapon,tier=2,rarity=ItemRarity.Rare,baseMainStat=40};
    eq.TryEquipBetterItem(weak); eq.TryEquipBetterItem(strong);
    Check("Better item replaces, old salvaged", eq.GetEquipped(EquipSlot.Weapon)==strong && eco.enhancementDust==2, "dust="+eco.enhancementDust);
    // 7 Blacksmith protection
    eco.enhancementDust=1000000; eco.guildTreasuryGold=100000000; eco.protectionScrolls=5;
    var it=new EquipmentItem{tier=1,upgradeLevel=3,baseMainStat=10};
    UnityEngine.Random.ForcedValue=0.0f; smith.TryUpgradeEquipment(it,true);
    Check("Charm NOT consumed below +7", eco.protectionScrolls==5 && it.upgradeLevel==4);
    it.upgradeLevel=8; UnityEngine.Random.ForcedValue=0.99f; smith.TryUpgradeEquipment(it,false);
    Check("+8 fail w/o charm -> +7", it.upgradeLevel==7);
    it.upgradeLevel=8; smith.TryUpgradeEquipment(it,true);
    Check("+8 fail with charm stays +8, charm used", it.upgradeLevel==8 && eco.protectionScrolls==4);
    UnityEngine.Random.ForcedValue=-1f;
    // 8 Craft tier gate
    eco.monsterMaterials=1000; var crafted=smith.CraftEquipment(EquipSlot.Weapon,5,1f);
    Check("Tier 5 blocked at Blacksmith Lv1", crafted==null);
    Check("Tier 1 craft ok", smith.CraftEquipment(EquipSlot.Weapon,1,1f)!=null);
    // 9 Shop sells only upgrades
    shop.shopDisplayRack.Clear(); var buyer=Hero(HeroJob.Pemanah); buyer.personalGold=100000;
    shop.ListItemInShop(new EquipmentItem{slot=EquipSlot.Armor,tier=1,rarity=ItemRarity.Rare,baseMainStat=30});
    buyer.RecoverInTown();
    Check("Hero buys upgrade from Pasar Bubat", buyer.GetEquipped(EquipSlot.Armor)!=null && shop.shopDisplayRack.Count==0);
    // 10 World map assignment cap
    var world=new WorldMapManager(); world.allZones.Add(new MapZoneData{zoneId="zone_t1",mapTier=1,recommendedCP=400});
    typeof(WorldMapManager).GetMethod("Awake",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(world,null);
    int ok=0; for(int i=0;i<6;i++) if(world.TryAssignHeroToZone(Hero(HeroJob.Pemanah),"zone_t1")) ok++;
    Check("Zone capped at 4 heroes", ok==4 && world.allZones[0].assignedHeroes.Count==4);
    Check("No free zone -> empty id", world.FindFirstZoneWithFreeSlot()=="");
    Console.WriteLine($"\nRESULT {pass}/{pass+fail} passed");
    int p5=PassiveTests.Run();
    int p6=Phase6Tests.Run();
    int p7=ArtTests.Run();
    int p8=Phase8Tests.Run(Environment.GetEnvironmentVariable("ART_ROOT") ?? "Art");
    int p9=Phase9Tests.Run(Environment.GetEnvironmentVariable("ART_ROOT") ?? "Art", Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? ".");
    return (fail==0 && p5==0 && p6==0 && p7==0 && p8==0 && p9==0)?0:1;
  }
}
