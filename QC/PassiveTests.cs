using System; using System.Collections.Generic; using System.Reflection;
public static class PassiveTests {
  static int pass=0, fail=0;
  static void Check(string n,bool ok,string d=""){ if(ok){pass++;Console.WriteLine("PASS "+n);} else {fail++;Console.WriteLine("FAIL "+n+" "+d);} }
  static HeroAgent Hero(HeroJob j){ var h=new HeroAgent(); h.job=j; h.maxHP=100; h.currentHP=100; h.baseAttack=20; return h; }
  static EquipmentItem Item(EquipSlot s, EquipmentPassive p, float power=10){ return new EquipmentItem{slot=s,tier=1,baseMainStat=power,passive=p,uniquePassive=PassiveLibrary.GetDisplayText(p)}; }
  public static int Run(){
    Console.WriteLine("\n=== Phase 5 passive tests ===");
    // cache rebuild on equipment change
    var h=Hero(HeroJob.Pemanah); h.equippedItems[EquipSlot.Weapon]=Item(EquipSlot.Weapon,EquipmentPassive.OceanGale);
    Check("Ocean Gale cached: +20% attack speed, 25% twin", Math.Abs(h.Passives.attackSpeedMultiplier-1.2f)<1e-5 && Math.Abs(h.Passives.twinStrikeChance-0.25f)<1e-5);
    h.equippedItems[EquipSlot.Weapon]=Item(EquipSlot.Weapon,EquipmentPassive.None);
    Check("Cache rebuilds when item reference changes", h.Passives.attackSpeedMultiplier==1f && h.Passives.twinStrikeChance==0f);
    // Wilwatikta Radiance
    var r=Hero(HeroJob.Bhayangkara); int cp0=r.CalculateCombatPower();
    r.equippedItems[EquipSlot.Accessory]=Item(EquipSlot.Accessory,EquipmentPassive.WilwatiktaRadiance,0f);
    Check("Wilwatikta Radiance: CP x1.2", r.CalculateCombatPower()==(int)Math.Round(cp0*1.2f), r.CalculateCombatPower()+" vs "+cp0);
    Check("Wilwatikta Radiance: Max HP 120", Math.Abs(r.EffectiveMaxHP-120f)<1e-4);
    r.HealFull(); r.equippedItems.Remove(EquipSlot.Accessory);
    Check("Unequip clamps HP to new max (120 -> 100)", Math.Abs(r.HealthRatio-1f)<1e-5 && r.currentHP==100f, r.currentHP.ToString());
    float d,dr;
    var sqR=new List<HeroAgent>{Hero(HeroJob.Pemanah)}; sqR[0].equippedItems[EquipSlot.Accessory]=Item(EquipSlot.Accessory,EquipmentPassive.WilwatiktaRadiance,0f);
    SquadSynergyCalculator.CalculateEffectiveSquadCP(sqR,MapHazard.None,out d,out dr);
    Check("Wilwatikta Radiance: +25% squad drop rate", Math.Abs(d-0.25f)<1e-5, d.ToString());
    // immunities
    Func<EquipmentPassive,MapHazard,bool> immune=(p,hz)=>{ var s=new List<HeroAgent>{Hero(HeroJob.Pemanah)}; int c0=SquadSynergyCalculator.CalculateEffectiveSquadCP(s,MapHazard.None,out d,out dr); s[0].equippedItems[EquipSlot.Armor]=Item(EquipSlot.Armor,p,0f); int c1=SquadSynergyCalculator.CalculateEffectiveSquadCP(s,hz,out d,out dr); int c2=SquadSynergyCalculator.CalculateEffectiveSquadCP(s,MapHazard.None,out d,out dr); return c1==c2; };
    Check("Volcanic Heart counters Magma Burn", immune(EquipmentPassive.VolcanicHeart,MapHazard.MagmaBurn));
    Check("Sacred Ward counters Undead Curse", immune(EquipmentPassive.SacredWard,MapHazard.UndeadCurse));
    Check("Crag Breaker counters Heavy Armor", immune(EquipmentPassive.CragBreaker,MapHazard.HeavyArmor));
    Check("Living Roots does NOT counter Magma", !immune(EquipmentPassive.LivingRoots,MapHazard.MagmaBurn));
    var vh=Hero(HeroJob.Pemanah); vh.equippedItems[EquipSlot.Accessory]=Item(EquipSlot.Accessory,EquipmentPassive.VolcanicHeart,0f);
    Check("Volcanic Heart: +18% fire damage in CP", vh.CalculateCombatPower()==(int)Math.Round(Hero(HeroJob.Pemanah).CalculateCombatPower()*1.18f));
    // Bastion max not sum
    var b=new List<HeroAgent>{Hero(HeroJob.Pemanah),Hero(HeroJob.Tabib)};
    b[0].equippedItems[EquipSlot.Armor]=Item(EquipSlot.Armor,EquipmentPassive.NusantaraBastion); b[1].equippedItems[EquipSlot.Armor]=Item(EquipSlot.Armor,EquipmentPassive.NusantaraBastion);
    SquadSynergyCalculator.CalculateEffectiveSquadCP(b,MapHazard.None,out d,out dr);
    Check("Nusantara Bastion -20% (2 holders don't stack)", Math.Abs(dr-0.20f)<1e-5, dr.ToString());
    b[0].currentHP=0; b[1].currentHP=0; SquadSynergyCalculator.CalculateEffectiveSquadCP(b,MapHazard.None,out d,out dr);
    Check("KO Bastion holder gives no reduction", dr==0f);
    // Smith's Oath
    var so=Hero(HeroJob.EmpuKeris); so.equippedItems[EquipSlot.Weapon]=Item(EquipSlot.Weapon,EquipmentPassive.SmithsOath);
    var procs=new List<bool>(); for(int i=0;i<8;i++) procs.Add(so.RegisterAttackForBurst());
    Check("Smith's Oath fires on every 4th attack", !procs[0]&&!procs[1]&&!procs[2]&&procs[3]&&!procs[4]&&procs[7]);
    Check("Smith's Oath burst = 150%", Math.Abs(so.Passives.burstDamageMultiplier-1.5f)<1e-5 && so.Passives.burstSource==EquipmentPassive.SmithsOath);
    Check("No burst without passive", !Hero(HeroJob.Pemanah).RegisterAttackForBurst());
    // Living Roots
    var lr=Hero(HeroJob.Bhayangkara); lr.equippedItems[EquipSlot.Armor]=Item(EquipSlot.Armor,EquipmentPassive.LivingRoots); lr.currentHP=50; lr.TickPassiveRegen(3f);
    Check("Living Roots: +2% Max HP per 3s", Math.Abs(lr.currentHP-52f)<1e-3, lr.currentHP.ToString());
    lr.currentHP=0; lr.TickPassiveRegen(30f);
    Check("Living Roots doesn't revive KO heroes", lr.currentHP==0f);
    // Tidal Blessing
    var tb=Hero(HeroJob.Resi); tb.equippedItems[EquipSlot.Accessory]=Item(EquipSlot.Accessory,EquipmentPassive.TidalBlessing); tb.currentHP=10;
    float healed=tb.ApplyLifesteal(100f);
    Check("Tidal Blessing: 15% lifesteal", Math.Abs(healed-15f)<1e-4 && Math.Abs(tb.Passives.critDamageBonus-0.25f)<1e-5);
    // Swamp Venom squad finish chance
    HeroAgent vHero; var sv=new List<HeroAgent>{Hero(HeroJob.Pemanah),Hero(HeroJob.Tabib)}; sv[1].equippedItems[EquipSlot.Weapon]=Item(EquipSlot.Weapon,EquipmentPassive.SwampVenom);
    float vc=SquadSynergyCalculator.GetSquadVenomFinishChance(sv,out vHero);
    Check("Swamp Venom: 15% finish chance, credited to holder", Math.Abs(vc-0.15f)<1e-5 && vHero==sv[1]);
    // Crag Breaker vs boss Defense
    var cb=new List<HeroAgent>{Hero(HeroJob.Bhayangkara)}; cb[0].equippedItems[EquipSlot.Weapon]=Item(EquipSlot.Weapon,EquipmentPassive.CragBreaker);
    float pen=SquadSynergyCalculator.GetSquadArmorPenetration(cb);
    float f0=(1f-RegionBossManager.BOSS_DEFENSE)/(1f-RegionBossManager.BOSS_DEFENSE), f1=(1f-RegionBossManager.BOSS_DEFENSE*(1f-pen))/(1f-RegionBossManager.BOSS_DEFENSE);
    Check("Crag Breaker: 35% pen, baseline unchanged, +8.75% boss dmg", Math.Abs(pen-0.35f)<1e-5 && f0==1f && Math.Abs(f1-1.0875f)<1e-4, f1.ToString());
    // Offline expected kills mirrors live sim
    var og=new List<HeroAgent>{Hero(HeroJob.Pemanah)}; og[0].equippedItems[EquipSlot.Weapon]=Item(EquipSlot.Weapon,EquipmentPassive.OceanGale);
    Check("Offline: Ocean Gale 1.0 win -> 1.25 kills/tick", Math.Abs(WorldMapManager.GetExpectedKillsPerTick(og,1f)-1.25f)<1e-5);
    og[0].equippedItems[EquipSlot.Accessory]=Item(EquipSlot.Accessory,EquipmentPassive.PamorRadiance);
    Check("Offline: + Pamor Radiance burst -> 1.5 kills/tick", Math.Abs(WorldMapManager.GetExpectedKillsPerTick(og,1f)-1.5f)<1e-5);
    Check("Offline: venom converts misses (0.5 win, 15% venom)", Math.Abs(WorldMapManager.GetExpectedKillsPerTick(sv,0.5f)-0.575f)<1e-5);
    // JobSkill crit & healing
    var ranger=Hero(HeroJob.Pemanah); ranger.equippedItems[EquipSlot.Accessory]=Item(EquipSlot.Accessory,EquipmentPassive.TidalBlessing,0f);
    var js=new JobSkillController(); typeof(JobSkillController).GetField("hero",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(js,ranger); js.InitializeJobSkill();
    UnityEngine.Random.ForcedValue=0f; float dmg=js.TickSkillCombat(10f,new List<HeroAgent>{ranger}); UnityEngine.Random.ForcedValue=-1f;
    float baseSkill=ranger.CalculateCombatPower()*0.25f*2.3f;
    Check("Pemanah crit x(2.0+0.25 Tidal Blessing)", Math.Abs(dmg-baseSkill*2.25f)<0.01f, dmg+" vs "+baseSkill*2.25f);
    var tabib=Hero(HeroJob.Tabib); tabib.equippedItems[EquipSlot.Armor]=Item(EquipSlot.Armor,EquipmentPassive.SacredWard,0f);
    var ally=Hero(HeroJob.Bhayangkara); ally.maxHP=10000; ally.currentHP=1;
    var jt=new JobSkillController(); typeof(JobSkillController).GetField("hero",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(jt,tabib); jt.InitializeJobSkill();
    jt.TickSkillCombat(10f,new List<HeroAgent>{ally});
    float expectHeal=tabib.CalculateCombatPower()*0.25f*1.8f*1.25f;
    Check("Sacred Ward: Tabib heal x1.25", Math.Abs((ally.currentHP-1f)-expectHeal)<0.01f, (ally.currentHP-1)+" vs "+expectHeal);
    var spd=Hero(HeroJob.Brahmana); spd.equippedItems[EquipSlot.Weapon]=Item(EquipSlot.Weapon,EquipmentPassive.OceanGale);
    var jo=new JobSkillController(); typeof(JobSkillController).GetField("hero",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(jo,spd); jo.InitializeJobSkill();
    UnityEngine.Random.ForcedValue=0.99f; jo.TickSkillCombat(0.01f,new List<HeroAgent>{spd}); // fires, cooldown 7s
    float early=jo.TickSkillCombat(5.9f,new List<HeroAgent>{spd}); // 5.9*1.2 = 7.08 >= 7 -> ready
    UnityEngine.Random.ForcedValue=-1f;
    Check("Ocean Gale: 7s cooldown ready after 5.9s (x1.2 speed)", early>0f);
    // Sub-stats
    var ss=Hero(HeroJob.TelikSandi); var gi=Item(EquipSlot.Accessory,EquipmentPassive.None); gi.subStats.Add(new SubStat{statName=SubStatNames.GoldFind,value=12}); gi.subStats.Add(new SubStat{statName=SubStatNames.CritRate,value=90}); ss.equippedItems[EquipSlot.Accessory]=gi;
    Check("GoldFind 12 -> +12% gold; CritRate capped 75%", Math.Abs(ss.Passives.goldFindBonus-0.12f)<1e-5 && Math.Abs(ss.Passives.critChance-0.75f)<1e-5);
    // Legacy migration
    var legacy=new EquipmentItem{uniquePassive="Empu's Oath: Every 4th attack triggers a 150% AoE fire blast."}; PassiveLibrary.MigrateItem(legacy);
    Check("Legacy save 'Empu's Oath' -> SmithsOath + new text", legacy.passive==EquipmentPassive.SmithsOath && legacy.uniquePassive.StartsWith("Smith's Oath:"));
    Check("All 12 passives have English name + description", AllDefined());
    // Monetization manager
    var iap=MonetizationAndIAPManager.Instance;
    Check("Only Rajah Charm pack is consumable", MonetizationAndIAPManager.IsConsumable(MonetizationAndIAPManager.SKU_SCROLL_PACK) && !MonetizationAndIAPManager.IsConsumable(MonetizationAndIAPManager.SKU_VIP_PASS));
    Check("Fallback price used when no store", iap.GetDisplayPrice(MonetizationAndIAPManager.SKU_NO_ADS,"$3.99")=="$3.99");
    var fake=new FakeStore(); iap.StoreProvider=fake;
    Check("Localized store price used when ready", iap.GetDisplayPrice(MonetizationAndIAPManager.SKU_NO_ADS,"$3.99")=="Rp 59.000");
    string failReason=null; iap.OnPurchaseFailed+=(s,rsn)=>failReason=rsn; iap.entitlements.hasNoAds=true; iap.RequestPurchase(MonetizationAndIAPManager.SKU_NO_ADS);
    Check("Owned non-consumable not re-bought", failReason=="You already own this item." && fake.purchases==0);
    int scrolls=GuildEconomyManager.Instance.protectionScrolls; iap.RequestPurchase(MonetizationAndIAPManager.SKU_SCROLL_PACK);
    Check("Store success grants 10 Rajah Charms", GuildEconomyManager.Instance.protectionScrolls==scrolls+10 && fake.purchases==1);
    bool granted=false; iap.AdProvider=new FakeAds{ready=true,earn=false}; iap.entitlements.hasNoAds=false; iap.entitlements.hasVipPass=false;
    iap.RequestRewardedBonus(()=>granted=true); Check("Skipped ad gives no reward", !granted);
    iap.AdProvider=new FakeAds{ready=true,earn=true}; iap.RequestRewardedBonus(()=>granted=true); Check("Watched ad grants reward", granted);
    iap.StoreProvider=null; iap.AdProvider=null;
    Console.WriteLine($"\nPHASE 5 RESULT {pass}/{pass+fail} passed");
    return fail;
  }
  static bool AllDefined(){ foreach(EquipmentPassive p in Enum.GetValues(typeof(EquipmentPassive))){ if(p==EquipmentPassive.None) continue; var d=PassiveLibrary.Get(p); if(d.id!=p||string.IsNullOrEmpty(d.displayName)||string.IsNullOrEmpty(d.description)) return false; } return true; }
  class FakeStore: IStorePurchaseProvider { public int purchases; public bool IsReady=>true; public void Purchase(string sku, Action<string,bool,string> cb){purchases++; cb(sku,true,null);} public void RestorePurchases(Action<string> a, Action<bool> c){c(false);} public string GetLocalizedPrice(string sku)=>"Rp 59.000"; }
  class FakeAds: IRewardedAdProvider { public bool ready, earn; public bool IsAdReady=>ready; public void ShowRewardedAd(Action<bool> cb)=>cb(earn); }
}
