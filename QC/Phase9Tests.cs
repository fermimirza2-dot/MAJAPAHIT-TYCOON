using System; using System.Collections.Generic; using System.Reflection; using System.IO; using System.Text.RegularExpressions;
public static class Phase9Tests {
  static int pass=0, fail=0;
  static void Check(string n,bool ok,string d=""){ if(ok){pass++;Console.WriteLine("PASS "+n);} else {fail++;Console.WriteLine("FAIL "+n+" "+d);} }
  static UnityEngine.Sprite[] Fill(int n){ var a=new UnityEngine.Sprite[n]; for(int i=0;i<n;i++) a[i]=new UnityEngine.Sprite(); return a; }
  static void Awake(object o){ var m=o.GetType().GetMethod("Awake",BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public); if(m!=null) m.Invoke(o,null); }
  static int[] PngSize(string f){ var b=File.ReadAllBytes(f); return new[]{(b[16]<<24)|(b[17]<<16)|(b[18]<<8)|b[19],(b[20]<<24)|(b[21]<<16)|(b[22]<<8)|b[23]}; }

  static CutoutRig25D Humanoid(out UnityEngine.SpriteRenderer head){
    var root=new UnityEngine.GameObject("Rig"); var rig=root.AddComponent<CutoutRig25D>();
    rig.poseRoot=new UnityEngine.GameObject("Pose").transform;
    string[] names={"Head","Torso","UpperArmL","LowerArmL","UpperArmR","LowerArmR","ThighL","ShinFootL","ThighR","ShinFootR"};
    rig.joints=new UnityEngine.Transform[names.Length]; rig.restAngles=new float[names.Length]; rig.renderers=new UnityEngine.SpriteRenderer[names.Length]; rig.roleJoint=new int[CutoutRig25D.ROLE_COUNT];
    for(int i=0;i<names.Length;i++){ var g=new UnityEngine.GameObject(names[i]); rig.joints[i]=g.transform; rig.restAngles[i]=i==2?-10f:0f; rig.renderers[i]=g.AddComponent<UnityEngine.SpriteRenderer>(); rig.roleJoint[i]=i; }
    head=rig.renderers[0]; rig.headRenderer=head; rig.headSprite=new UnityEngine.Sprite(); rig.blinkSprite=new UnityEngine.Sprite(); head.sprite=rig.headSprite;
    Awake(rig); return rig;
  }

  static bool AttackBlocked(CutoutRig25D r){ r.PlayAttack(); return !r.IsAttacking; }
  public static int Run(string artRoot, string projectRoot){
    Console.WriteLine("\n=== Priority Pack 1 tests (gear, UI kit, rigs, icons) ===");
    var db=UnityEngine.ScriptableObject.CreateInstance<MajapahitArtDatabase>();
    db.blueprintIcons=Fill(10); db.gearWeapons=Fill(10); db.gearArmor=Fill(10); db.gearAccessories=Fill(10); db.uiKit=Fill(26); db.buttonSprites=Fill(12);
    MajapahitArtDatabase.SetActive(db);
    Check("Generic gear shows slot + tier art", MajapahitArtDatabase.Equipment(new EquipmentItem{slot=EquipSlot.Weapon,tier=3})==db.gearWeapons[2] && MajapahitArtDatabase.Equipment(new EquipmentItem{slot=EquipSlot.Armor,tier=10})==db.gearArmor[9] && MajapahitArtDatabase.Equipment(new EquipmentItem{slot=EquipSlot.Accessory,tier=1})==db.gearAccessories[0]);
    Check("Gear tier clamps to 1-10", MajapahitArtDatabase.Gear(EquipSlot.Weapon,0)==db.gearWeapons[0] && MajapahitArtDatabase.Gear(EquipSlot.Weapon,15)==db.gearWeapons[9]);
    Check("Blueprint gear keeps its boss art", MajapahitArtDatabase.Equipment(new EquipmentItem{slot=EquipSlot.Weapon,tier=3,passive=EquipmentPassive.SmithsOath})==db.blueprintIcons[7]);
    db.gearWeapons=new UnityEngine.Sprite[10];
    Check("Without the gear pack, generic gear falls back to slot art", MajapahitArtDatabase.Equipment(new EquipmentItem{slot=EquipSlot.Weapon,tier=3})==db.blueprintIcons[1]);
    Check("UI kit lookup by enum (26 sprites)", Enum.GetValues(typeof(UIKitSprite)).Length==26 && MajapahitArtDatabase.Kit(UIKitSprite.IconAdReward)==db.uiKit[25] && MajapahitArtDatabase.Kit(UIKitSprite.MainPanel)==db.uiKit[0]);
    Check("Button sprites: style * 3 + state", MajapahitArtDatabase.Button(ButtonStyle.Premium,ButtonState.Pressed)==db.buttonSprites[7] && MajapahitArtDatabase.Button(ButtonStyle.Neutral,ButtonState.Disabled)==db.buttonSprites[11]);
    Check("Rig lookups are null-safe without prefabs", MajapahitArtDatabase.HeroRig(HeroJob.Senopati)==null && MajapahitArtDatabase.MonsterRig(0)==null && MajapahitArtDatabase.MonsterRig(11)==null && db.CountRigs()==0);
    MajapahitArtDatabase.SetActive(null);

    // ---- CutoutRig25D procedural animation
    Check("Attack swing: rest, wind-up back, strike forward, recover", CutoutRig25D.AttackSwing(0f)==0f && Math.Abs(CutoutRig25D.AttackSwing(0.3f)+60f)<0.01f && Math.Abs(CutoutRig25D.AttackSwing(0.5f)-100f)<0.01f && Math.Abs(CutoutRig25D.AttackSwing(1f))<0.01f);
    UnityEngine.SpriteRenderer head; var rig=Humanoid(out head);
    rig.Tick(0.016f);
    Check("Idle keeps legs still", Math.Abs(rig.GetRoleAngle(CutoutRig25D.THIGH_L))<0.01f && Math.Abs(rig.GetRoleAngle(CutoutRig25D.THIGH_R))<0.01f);
    rig.SetMoving(true); float maxL=0; bool opposite=true;
    for(int i=0;i<40;i++){ rig.Tick(0.02f); float l=rig.GetRoleAngle(CutoutRig25D.THIGH_L), r=rig.GetRoleAngle(CutoutRig25D.THIGH_R); maxL=Math.Max(maxL,Math.Abs(l)); if(Math.Abs(l+r)>0.05f) opposite=false; }
    Check("Walk swings the legs in opposite phase", opposite && maxL>15f, maxL.ToString());
    rig.SetMoving(false); rig.PlayAttack(); rig.Tick(rig.attackDuration*0.25f);
    float wind=rig.GetRoleAngle(CutoutRig25D.UPPER_ARM_R); rig.Tick(rig.attackDuration*0.2f); float strike=rig.GetRoleAngle(CutoutRig25D.UPPER_ARM_R);
    Check("Attack winds the weapon arm back, then strikes forward", wind<-30f && strike>20f, wind+" / "+strike);
    rig.Tick(rig.attackDuration);
    Check("Attack ends by itself", !rig.IsAttacking);
    rig.weaponInLeftHand=true; rig.PlayAttack(); rig.Tick(rig.attackDuration*0.25f);
    Check("Archers swing the left (bow) arm", rig.GetRoleAngle(CutoutRig25D.UPPER_ARM_L)<-30f);
    rig.Tick(1f);
    rig.PlayHit(); rig.Tick(0.01f);
    bool tinted=rig.renderers[3].color==rig.hitTint; rig.Tick(rig.hitDuration+0.01f);
    Check("Hit flashes every part red, then restores", tinted && rig.renderers[3].color==UnityEngine.Color.white);
    rig.SetKnockedOut(true); for(int i=0;i<30;i++) rig.Tick(0.02f);
    Check("Knock-out tips the body over and blocks attacks", Math.Abs(rig.poseRoot.localRotation.eulerAngles.z-82f)<0.5f && AttackBlocked(rig));
    rig.ResetPose();
    Check("ResetPose restores rest angles and upright body", !rig.IsKnockedOut && rig.poseRoot.localRotation.eulerAngles.z==0f && Math.Abs(rig.GetRoleAngle(CutoutRig25D.UPPER_ARM_L))<0.01f);
    bool blinked=false; for(int i=0;i<400 && !blinked;i++){ rig.Tick(0.02f); if(head.sprite==rig.blinkSprite) blinked=true; }
    bool reopened=false; for(int i=0;i<20 && blinked && !reopened;i++){ rig.Tick(0.02f); if(head.sprite==rig.headSprite) reopened=true; }
    Check("Eyes blink within 5 s and reopen", blinked && reopened);

    var wgo=new UnityEngine.GameObject("Leech"); var worm=wgo.AddComponent<CutoutRig25D>(); worm.kind=CutoutRig25D.RigKind.Worm; worm.poseRoot=new UnityEngine.GameObject("Pose").transform;
    worm.joints=new UnityEngine.Transform[4]; worm.restAngles=new float[4]; worm.renderers=new UnityEngine.SpriteRenderer[4];
    for(int i=0;i<4;i++){ var g=new UnityEngine.GameObject("S"+i); worm.joints[i]=g.transform; worm.renderers[i]=g.AddComponent<UnityEngine.SpriteRenderer>(); }
    worm.headRenderer=worm.renderers[0]; worm.headSprite=new UnityEngine.Sprite(); worm.attackSprite=new UnityEngine.Sprite(); worm.headRenderer.sprite=worm.headSprite; Awake(worm);
    worm.Tick(0.1f); bool ripple=Math.Abs(worm.joints[2].localRotation.eulerAngles.z)>0.01f || Math.Abs(worm.joints[3].localRotation.eulerAngles.z)>0.01f;
    worm.PlayAttack(); bool mouth=worm.headRenderer.sprite==worm.attackSprite; worm.Tick(worm.attackDuration+0.01f);
    Check("Worm ripples its segments and opens its mouth to bite", ripple && mouth && worm.headRenderer.sprite==worm.headSprite);

    // ---- Rig layouts on disk
    string rigRoot=Path.Combine(artRoot,"Characters","Rigs"); int layouts=0; var problems=new List<string>();
    string[] roles={"Head","Torso","UpperArmL","LowerArmL","UpperArmR","LowerArmR","ThighL","ShinFootL","ThighR","ShinFootR"};
    foreach(var dir in Directory.GetDirectories(rigRoot)){
      string name=Path.GetFileName(dir), json=Path.Combine(dir,name+"_Rig.json");
      if(!File.Exists(json)){ problems.Add(name+": no json"); continue; } layouts++;
      string t=File.ReadAllText(json);
      foreach(Match m in Regex.Matches(t,"\"(sprite|blinkSprite|attackSprite)\": \"([^\"]+)\"")) if(!File.Exists(Path.Combine(dir,m.Groups[2].Value+".png"))) problems.Add(name+": missing "+m.Groups[2].Value);
      var seen=new HashSet<string>(); 
      foreach(Match m in Regex.Matches(t,"\"name\": \"([^\"]+)\",\\s*\"parent\": \"([^\"]*)\"")){ if(m.Groups[2].Value!="" && !seen.Contains(m.Groups[2].Value)) problems.Add(name+": parent after child "+m.Groups[1].Value); seen.Add(m.Groups[1].Value); }
      if(t.Contains("\"kind\": \"humanoid\"")) foreach(var r in roles) if(!seen.Contains(r)) problems.Add(name+": missing joint "+r);
      var th=Regex.Match(t,"\"targetHeight\": ([0-9.]+)"); var rh=Regex.Match(t,"\"restHeight\": ([0-9.]+)");
      if(!th.Success||!rh.Success||double.Parse(rh.Groups[1].Value)<=0||double.Parse(th.Groups[1].Value)<0.5||double.Parse(th.Groups[1].Value)>2.5) problems.Add(name+": bad heights");
      if(!MajapahitRigBuilderEditor.HeroRigs.ContainsKey(name) && !MajapahitRigBuilderEditor.MonsterTiers.ContainsKey(name)) problems.Add(name+": not mapped to a job or tier");
    }
    foreach(var p in problems) Console.WriteLine("  "+p);
    Check("7 rig layouts valid (sprites exist, parents first, all limbs, heights, mapped)", layouts==7 && problems.Count==0, layouts+" layouts, "+problems.Count+" problems");

    // ---- 9-slice borders
    int kits=0; var badBorders=new List<string>();
    foreach(var f in Directory.GetFiles(Path.Combine(artRoot,"UI","Kit"),"Kit_*.png")){
      var sz=PngSize(f); var b=MajapahitArtImportPostprocessor.GetSpriteBorder(f.Replace('\\','/'),sz[0],sz[1]); kits++;
      if(b.x+b.z>=sz[0]||b.y+b.w>=sz[1]) badBorders.Add(Path.GetFileName(f));
    }
    var btn=MajapahitArtImportPostprocessor.GetSpriteBorder("Assets/_Project/Art/UI/Kit/Kit_Btn_Primary.png",276,111);
    var none=MajapahitArtImportPostprocessor.GetSpriteBorder("Assets/_Project/Art/Icons/Gear/Gear_Weapon_T1_VillageIronKris.png",200,200);
    Check("9-slice borders leave a stretchable centre on all 38 kit sprites", kits==38 && badBorders.Count==0, string.Join(",",badBorders));
    Check("Buttons are sliced, gear icons are not", btn.x>40 && btn.y>40 && none.x==0 && none.w==0);
    Check("Rig parts keep centre pivots (not bottom)", !MajapahitArtImportPostprocessor.UsesBottomPivot("Assets/_Project/Art/Characters/Rigs/Tabib/Rig_Tabib_Head.png") && MajapahitArtImportPostprocessor.UsesBottomPivot("Assets/_Project/Art/Characters/Heroes/Hero_Tabib.png"));

    // ---- App icons
    string ic=Path.Combine(projectRoot,"Assets","_Project","AppIcon");
    bool iconsOk=PngSize(Path.Combine(ic,"AppIcon_Adaptive_Background.png"))[0]==432 && PngSize(Path.Combine(ic,"AppIcon_Adaptive_Foreground.png"))[0]==432 && PngSize(Path.Combine(ic,"AppIcon_Legacy_192.png"))[0]==192 && PngSize(Path.Combine(ic,"AppIcon_Notification_96.png"))[0]==96 && PngSize(Path.Combine(projectRoot,"Marketing","PlayStore","AppIcon_PlayStore_512.png"))[0]==512;
    Check("App icon set: adaptive 432 x2, legacy 192, notification 96, Play Store 512", iconsOk);

    Console.WriteLine($"\nPRIORITY PACK RESULT {pass}/{pass+fail} passed");
    return fail;
  }
}
