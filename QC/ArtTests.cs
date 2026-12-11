using System; using System.Collections.Generic;
public static class ArtTests {
  static int pass=0, fail=0;
  static void Check(string n,bool ok,string d=""){ if(ok){pass++;Console.WriteLine("PASS "+n);} else {fail++;Console.WriteLine("FAIL "+n+" "+d);} }
  static UnityEngine.Sprite[] Fill(int n){ var a=new UnityEngine.Sprite[n]; for(int i=0;i<n;i++) a[i]=new UnityEngine.Sprite(); return a; }
  public static int Run(){
    Console.WriteLine("\n=== Phase 7 art tests ===");
    MajapahitArtDatabase.SetActive(null);
    Check("No database: every lookup is null-safe", MajapahitArtDatabase.Hero(HeroJob.Resi)==null && MajapahitArtDatabase.Boss(10)==null && MajapahitArtDatabase.Equipment(new EquipmentItem())==null && MajapahitArtDatabase.Decree(DecreeType.ForgeItems)==null);
    Check("Monster English names (no DB needed)", MajapahitArtDatabase.MonsterName(1)=="Forest Tuyul" && MajapahitArtDatabase.MonsterName(10)=="Kahyangan Guardian" && MajapahitArtDatabase.MonsterName(99)=="Monster");
    var db=UnityEngine.ScriptableObject.CreateInstance<MajapahitArtDatabase>();
    db.heroJobSprites=Fill(10); db.monsterSprites=Fill(10); db.bossSprites=Fill(10); db.regionSprites=Fill(10); db.blueprintIcons=Fill(10);
    db.buildingSprites=Fill(4); db.currencyIcons=Fill(6); db.hazardIcons=Fill(5); db.hazardIcons[0]=null; db.hazardBadgeIcons=Fill(5); db.hazardBadgeIcons[0]=null; db.buffIcons=Fill(6);
    MajapahitArtDatabase.SetActive(db);
    Check("Full art pack = 74 sprites", db.CountAssigned()==74, db.CountAssigned().ToString());
    Check("Hero sprite indexed by HeroJob", MajapahitArtDatabase.Hero(HeroJob.Senopati)==db.heroJobSprites[9] && MajapahitArtDatabase.Hero(HeroJob.Bhayangkara)==db.heroJobSprites[0]);
    Check("Tier lookups: T1 = index 0, T10 = index 9", MajapahitArtDatabase.Monster(1)==db.monsterSprites[0] && MajapahitArtDatabase.Boss(10)==db.bossSprites[9] && MajapahitArtDatabase.Region(5)==db.regionSprites[4]);
    Check("Out-of-range tiers return null (no exception)", MajapahitArtDatabase.Boss(0)==null && MajapahitArtDatabase.Monster(11)==null);
    Check("Hazard None has no icon; MagmaBurn = slot 2", MajapahitArtDatabase.Hazard(MapHazard.None)==null && MajapahitArtDatabase.Hazard(MapHazard.MagmaBurn)==db.hazardIcons[2]);
    Check("Building by type", MajapahitArtDatabase.Building(TownBuildingType.Market)==db.buildingSprites[3]);
    var gandring=new EquipmentItem{slot=EquipSlot.Weapon,passive=EquipmentPassive.SmithsOath};
    var crown=new EquipmentItem{slot=EquipSlot.Accessory,passive=EquipmentPassive.WilwatiktaRadiance};
    Check("Blueprint gear shows its own art (Smith's Oath -> Kris of Mpu Gandring, Radiance -> Crown)", MajapahitArtDatabase.Equipment(gandring)==db.blueprintIcons[7] && MajapahitArtDatabase.Equipment(crown)==db.blueprintIcons[9]);
    Check("Generic gear uses slot art (Weapon/Armor/Accessory)", MajapahitArtDatabase.Equipment(new EquipmentItem{slot=EquipSlot.Weapon})==db.blueprintIcons[1] && MajapahitArtDatabase.Equipment(new EquipmentItem{slot=EquipSlot.Armor})==db.blueprintIcons[4] && MajapahitArtDatabase.Equipment(new EquipmentItem{slot=EquipSlot.Accessory})==db.blueprintIcons[8]);
    Check("Legendary loot (Pamor Radiance) falls back to slot art", MajapahitArtDatabase.Equipment(new EquipmentItem{slot=EquipSlot.Armor,passive=EquipmentPassive.PamorRadiance})==db.blueprintIcons[4]);
    db.questBadges=Fill(12); // Phase 8: decrees use the quest badge art
    bool allDecrees=true; foreach(DecreeType t in Enum.GetValues(typeof(DecreeType))) if(MajapahitArtDatabase.Decree(t)==null) allDecrees=false;
    Check("Every Royal Decree type has an icon", allDecrees);
    bool allNodes=true; foreach(PrestigeNode n in Enum.GetValues(typeof(PrestigeNode))) if(MajapahitArtDatabase.PrestigeNodeIcon(n)==null) allNodes=false;
    Check("Every Sumpah Palapa node has an icon", allNodes);
    bool allPassives=true; foreach(EquipmentPassive p in Enum.GetValues(typeof(EquipmentPassive))) if(p!=EquipmentPassive.None && MajapahitArtDatabase.Passive(p)==null) allPassives=false;
    Check("Every equipment passive has an icon", allPassives);
    Check("Merchant offers map to currency icons", MajapahitArtDatabase.MerchantOfferIcon(new MerchantOffer{type=MerchantOfferType.RajahCharms})==db.currencyIcons[3]);
    db.questBadges=new UnityEngine.Sprite[12];
    var img=new UnityEngine.UI.Image(); UIArt.Set(img,null);
    Check("UIArt hides an Image with no sprite (no white squares)", !img.enabled);
    UIArt.Set(img,db.currencyIcons[0]);
    Check("UIArt shows + preserves aspect when art exists", img.enabled && img.preserveAspect && img.sprite==db.currencyIcons[0]);
    MajapahitArtDatabase.SetActive(null);
    Console.WriteLine($"\nPHASE 7 RESULT {pass}/{pass+fail} passed");
    return fail;
  }
}
