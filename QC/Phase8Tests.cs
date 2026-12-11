using System; using System.Collections.Generic; using System.Reflection; using System.IO;
public static class Phase8Tests {
  static int pass=0, fail=0;
  static void Check(string n,bool ok,string d=""){ if(ok){pass++;Console.WriteLine("PASS "+n);} else {fail++;Console.WriteLine("FAIL "+n+" "+d);} }
  static UnityEngine.Sprite Spr(float w=2f,float h=1f){ var s=new UnityEngine.Sprite(); s.bounds=new UnityEngine.Bounds{size=new UnityEngine.Vector3(w,h,0f)}; return s; }
  static UnityEngine.Sprite[] Fill(int n){ var a=new UnityEngine.Sprite[n]; for(int i=0;i<n;i++) a[i]=Spr(); return a; }
  static void Awake(object o){ var m=o.GetType().GetMethod("Awake",BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public); if(m!=null) m.Invoke(o,null); }
  static MajapahitArtDatabase FullDb(){
    var db=UnityEngine.ScriptableObject.CreateInstance<MajapahitArtDatabase>();
    db.heroJobSprites=Fill(10); db.monsterSprites=Fill(10); db.bossSprites=Fill(10); db.regionSprites=Fill(10); db.blueprintIcons=Fill(10);
    db.buildingSprites=Fill(4); db.currencyIcons=Fill(6); db.hazardIcons=Fill(5); db.hazardIcons[0]=null; db.hazardBadgeIcons=Fill(5); db.hazardBadgeIcons[0]=null; db.buffIcons=Fill(6);
    db.navIcons=Fill(10); db.npcPortraits=Fill(4); db.questBadges=Fill(12); db.relicIcons=Fill(12); db.townProps=Fill(8); db.skillVfx=Fill(12);
    db.heroFrames=Fill(4); db.itemFrames=Fill(4); db.worldMapBackground=Spr(); db.splashBackground=Spr();
    return db;
  }
  public static int Run(string artRoot){
    Console.WriteLine("\n=== Phase 8 art pack tests ===");
    MajapahitArtDatabase.SetActive(null);
    Check("No database: Phase 8 lookups are null-safe", MajapahitArtDatabase.Nav(NavIcon.WorldMap)==null && MajapahitArtDatabase.Vfx(SkillVfx.KrisSlash)==null && MajapahitArtDatabase.ItemFrame(ItemRarity.Legendary)==null && MajapahitArtDatabase.SplashBackground()==null);
    var db=FullDb(); MajapahitArtDatabase.SetActive(db);
    Check("Full 18-sheet pack = 142 sprites", db.CountAssigned()==142, db.CountAssigned().ToString());
    Check("Enum sizes match art arrays", Enum.GetValues(typeof(NavIcon)).Length==10 && Enum.GetValues(typeof(NpcPortrait)).Length==4 && Enum.GetValues(typeof(QuestBadge)).Length==12 && Enum.GetValues(typeof(RelicIcon)).Length==12 && Enum.GetValues(typeof(TownProp)).Length==8 && Enum.GetValues(typeof(SkillVfx)).Length==12);
    Check("Nav / NPC / relic / prop lookups by enum", MajapahitArtDatabase.Nav(NavIcon.Settings)==db.navIcons[9] && MajapahitArtDatabase.Npc(NpcPortrait.SaudagarPasar)==db.npcPortraits[3] && MajapahitArtDatabase.Relic(RelicIcon.SacredWaterVessel)==db.relicIcons[11] && MajapahitArtDatabase.Prop(TownProp.BrickWall)==db.townProps[7]);
    Check("Item rarity -> frame (Common+Uncommon=Common, Epic=Heroic)", MajapahitArtDatabase.ItemFrame(ItemRarity.Common)==db.itemFrames[0] && MajapahitArtDatabase.ItemFrame(ItemRarity.Uncommon)==db.itemFrames[0] && MajapahitArtDatabase.ItemFrame(ItemRarity.Rare)==db.itemFrames[1] && MajapahitArtDatabase.ItemFrame(ItemRarity.Epic)==db.itemFrames[2] && MajapahitArtDatabase.ItemFrame(ItemRarity.Legendary)==db.itemFrames[3]);
    Check("Hero grade -> frame", MajapahitArtDatabase.HeroFrame(HeroGrade.Normal)==db.heroFrames[0] && MajapahitArtDatabase.HeroFrame(HeroGrade.Heroic)==db.heroFrames[2] && MajapahitArtDatabase.HeroFrame(HeroGrade.Legendary)==db.heroFrames[3]);
    var decreeBadges=new HashSet<QuestBadge>(); bool allDecrees=true;
    foreach(DecreeType t in Enum.GetValues(typeof(DecreeType))){ decreeBadges.Add(MajapahitArtDatabase.DecreeBadge(t)); if(MajapahitArtDatabase.Decree(t)!=db.questBadges[(int)MajapahitArtDatabase.DecreeBadge(t)]) allDecrees=false; }
    Check("Every decree type uses a distinct quest badge", allDecrees && decreeBadges.Count==Enum.GetValues(typeof(DecreeType)).Length, decreeBadges.Count.ToString());
    var jobVfx=new HashSet<SkillVfx>(); foreach(HeroJob j in Enum.GetValues(typeof(HeroJob))) jobVfx.Add(MajapahitArtDatabase.JobSkillVfx(j));
    Check("All 10 jobs have a distinct signature skill VFX", jobVfx.Count==10 && !jobVfx.Contains(SkillVfx.CriticalFlash) && !jobVfx.Contains(SkillVfx.AscensionRadiance), jobVfx.Count.ToString());
    Check("Skill VFX fit the skills (Tabib heal, Resi hex, Pemanah arrows)", MajapahitArtDatabase.JobSkillVfx(HeroJob.Tabib)==SkillVfx.TirtaAmertaHeal && MajapahitArtDatabase.JobSkillVfx(HeroJob.Resi)==SkillVfx.BlackMistHex && MajapahitArtDatabase.JobSkillVfx(HeroJob.Pemanah)==SkillVfx.ArrowRainBurst && MajapahitArtDatabase.JobSkillVfx(HeroJob.PendekarSilat)==SkillVfx.WhiteTigerFlurry);
    Check("Building hosts: Empu runs the forge, Saudagar the market", MajapahitArtDatabase.BuildingHost(TownBuildingType.Blacksmith)==NpcPortrait.EmpuBesalen && MajapahitArtDatabase.BuildingHost(TownBuildingType.Market)==NpcPortrait.SaudagarPasar && MajapahitArtDatabase.BuildingHost(TownBuildingType.Clinic)==NpcPortrait.TabibBalaiUsada);
    bool namesOk=MajapahitArtDatabase.RelicNames.Length==12 && MajapahitArtDatabase.NpcNames.Length==4;
    foreach(string n in MajapahitArtDatabase.RelicNames) if(string.IsNullOrEmpty(n)) namesOk=false;
    Check("Relic and NPC English names complete", namesOk && MajapahitArtDatabase.RelicName(RelicIcon.JamuElixir)=="Jamu Elixir");
    Check("FTUE hosts: tax=Saudagar, forge=Empu, out of range clamps", FTUETutorialController.GetStepHost(0)==NpcPortrait.SaudagarPasar && FTUETutorialController.GetStepHost(1)==NpcPortrait.EmpuBesalen && FTUETutorialController.GetStepHost(99)==NpcPortrait.PatihTrowulan);

    // ---- SkillImpactVfxManager pool
    var go=new UnityEngine.GameObject("VFX_Root"); var mgr=go.AddComponent<SkillImpactVfxManager>(); mgr.initialPoolSize=4; mgr.maxActive=6; Awake(mgr);
    Check("VFX manager registers its singleton", SkillImpactVfxManager.Instance==mgr);
    bool played=mgr.PlaySkill(HeroJob.Brahmana, UnityEngine.Vector3.zero);
    Check("Skill VFX plays from the pool", played && mgr.ActiveCount==1);
    for(int i=0;i<10;i++) mgr.PlayHit(HeroJob.Pemanah, UnityEngine.Vector3.zero, i%2==0);
    Check("Active effects capped at Max Active", mgr.ActiveCount==6, mgr.ActiveCount.ToString());
    mgr.Tick(0.1f);
    Check("Effects still alive mid-animation", mgr.ActiveCount==6);
    mgr.Tick(5f);
    Check("Finished effects return to the pool", mgr.ActiveCount==0);
    int poolSize=((System.Collections.ICollection)typeof(SkillImpactVfxManager).GetField("pool",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(mgr)).Count;
    Check("Pool reuses objects (grew only to the cap)", poolSize==6, poolSize.ToString());
    mgr.vfxEnabled=false;
    Check("VFX toggle off -> nothing plays", !mgr.Play(SkillVfx.KrisSlash, UnityEngine.Vector3.zero) && mgr.ActiveCount==0);
    mgr.vfxEnabled=true; db.skillVfx[(int)SkillVfx.SuryaNova]=null;
    Check("Missing VFX sprite is skipped safely", !mgr.Play(SkillVfx.SuryaNova, UnityEngine.Vector3.zero));
    db.skillVfx[(int)SkillVfx.SuryaNova]=Spr();

    // ---- UIVfxPop
    var ugo=new UnityEngine.GameObject("Pop", typeof(UnityEngine.RectTransform)); ugo.AddComponent<UnityEngine.UI.Image>(); var pop=ugo.AddComponent<UIVfxPop>(); Awake(pop);
    Check("UI VFX starts hidden", !pop.IsPlaying);
    pop.Play(SkillVfx.BesalenForgeSparks);
    Check("UI VFX plays forge sparks", pop.IsPlaying && ugo.GetComponent<UnityEngine.UI.Image>().sprite==db.skillVfx[(int)SkillVfx.BesalenForgeSparks]);
    pop.Tick(pop.duration*0.75f);
    float a=ugo.GetComponent<UnityEngine.UI.Image>().color.a;
    Check("UI VFX fades in its second half", a>0.3f && a<0.7f, a.ToString());
    pop.Tick(pop.duration);
    Check("UI VFX hides itself and stops ticking", !pop.IsPlaying && !pop.enabled);

    // ---- Splash title
    var sgo=new UnityEngine.GameObject("Splash", typeof(UnityEngine.RectTransform)); sgo.AddComponent<UnityEngine.CanvasGroup>();
    var sImg=sgo.AddComponent<UnityEngine.UI.Image>(); var btn=sgo.AddComponent<UnityEngine.UI.Button>(); btn.onClick=new UnityEngine.UI.Button.ButtonClickedEvent();
    var splash=sgo.AddComponent<SplashTitleController>(); splash.backgroundImage=sImg; splash.touchToStartButton=btn;
    typeof(SplashTitleController).GetMethod("ResetStatics",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
    Awake(splash);
    Check("Title screen shows the key art and blocks input", sgo.activeSelf && sImg.sprite==db.splashBackground && sgo.GetComponent<UnityEngine.CanvasGroup>().blocksRaycasts);
    btn.onClick.Invoke(); splash.Tick(10f);
    Check("Tap fades the title screen out", !sgo.activeSelf && !sgo.GetComponent<UnityEngine.CanvasGroup>().blocksRaycasts);
    var sgo2=new UnityEngine.GameObject("Splash2", typeof(UnityEngine.RectTransform)); sgo2.AddComponent<UnityEngine.CanvasGroup>();
    var splash2=sgo2.AddComponent<SplashTitleController>(); Awake(splash2);
    Check("Title screen shows only once per launch", !sgo2.activeSelf);

    // ---- Tavern card frame
    var card=new TavernCandidateCardUI(); card.gradeFrameImage=new UnityEngine.UI.Image(); card.gradeBorderImage=new UnityEngine.UI.Image();
    card.Setup(new HeroCandidate{heroName="Arya",job=HeroJob.Senopati,grade=HeroGrade.Legendary,traits=new List<HeroTrait>()}, false, null);
    Check("Tavern card shows the Legendary frame", card.gradeFrameImage.enabled && card.gradeFrameImage.sprite==db.heroFrames[3] && card.gradeBorderImage.color.a==0f);

    // ---- Art files on disk vs editor lists
    var expected=(IEnumerable<string>)typeof(MajapahitArtDatabaseEditor).GetMethod("AllExpectedFiles").Invoke(null,null);
    var onDisk=new HashSet<string>(); foreach(var f in Directory.GetFiles(artRoot,"*.png",SearchOption.AllDirectories)) onDisk.Add(Path.GetFileNameWithoutExtension(f));
    int exp=0, missing=0; foreach(var n in expected){ exp++; if(!onDisk.Contains(n)) { missing++; Console.WriteLine("  missing "+n); } }
    int nonRig=0; foreach(var f in Directory.GetFiles(artRoot,"*.png",SearchOption.AllDirectories)) if(!f.Replace('\\','/').Contains("/Characters/Rigs/")) nonRig++;
    Check("Editor file lists match the art folder (every listed sprite exists; no stray sprites)", missing==0 && exp==MajapahitArtDatabaseEditor.EXPECTED_SPRITE_COUNT && nonRig==exp, $"{exp} expected, {missing} missing, {nonRig} non-rig on disk");

    MajapahitArtDatabase.SetActive(null);
    Console.WriteLine($"\nPHASE 8 RESULT {pass}/{pass+fail} passed");
    return fail;
  }
}
