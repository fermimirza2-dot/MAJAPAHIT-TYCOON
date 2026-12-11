#!/usr/bin/env python3
"""Majapahit Tycoon art-pack slicer (Phase 8, 18-sheet Gemini pack).

Usage:  python3 slice_art_pack.py --sheets "<MAJAPAHIT TYCOON folder>" --out ../Assets/_Project/Art
        (the 18 PNG sheets are found recursively; promo screenshots go to <project>/Marketing, outside Assets)
Needs:  pip install pillow numpy scipy
Sheets are matched by file name in SHEETS below: rename your exports or edit the table.
Each object is assigned its detached parts sheet-wide (nearest main object), labels below objects are dropped,
the background is flood-filled from the crop border (enclosed white inside characters is kept) and edges are de-fringed.
"""
import numpy as np, json, os, sys
from PIL import Image
from scipy import ndimage as ndi

import argparse
_ap=argparse.ArgumentParser(description='Slice Majapahit Tycoon Gemini sprite sheets (white background, label banners under each object) into transparent PNGs.')
_ap.add_argument('--sheets',default='.',help='root folder containing the 18 source sheets (searched recursively)')
_ap.add_argument('--out',default='../Assets/_Project/Art',help='Unity Art folder to write into')
_ap.add_argument('--marketing',default=None,help='where store promo panels go (default: <out>/../../../Marketing, outside Assets)')
_args=_ap.parse_args()
U=_args.sheets.rstrip('/')+'/'
OUT=_args.out
MARKETING=_args.marketing or os.path.normpath(os.path.join(OUT,'..','..','..','Marketing'))
# sheet file, grid (cols, rows), output folder, names in reading order
# sheet file (searched recursively under --sheets), grid (cols, rows), output folder, names in reading order.
# NOTE: in the Gemini export the files 01_hero_jobs_2x5.png and 01_trowulan_buildings_2x2.png have swapped contents;
# the table follows the pixels, not the file names.
# grid None = full-bleed image copied whole (optionally split into vertical panels with 'panels').
SHEETS=[
 ('00a_earlier_region_sheet_1.png',(5,2),'Characters/Bosses',['Boss_T1_ButoIjo','Boss_T2_BaruKlinthing','Boss_T3_GajahMungkur','Boss_T4_NagaGeni','Boss_T5_RatuLeakPurwo','Boss_T6_KalaRau','Boss_T7_GiantKumbakarna','Boss_T8_HyangAgni','Boss_T9_NyiRoroKidul','Boss_T10_GarudaWisnuKala']),
 ('00b_earlier_region_sheet_2.png',(5,2),'Environment/Regions',['Region_T1_AlasTrik','Region_T2_RawaPening','Region_T3_KendengCliffs','Region_T4_MountBromo','Region_T5_AlasPurwo','Region_T6_SegaraAnakan','Region_T7_UluwatuFortress','Region_T8_PeakOfMahameru','Region_T9_SouthernAbyss','Region_T10_KahyanganRealm']),
 ('01_trowulan_buildings_2x2.png',(5,2),'Characters/Heroes',['Hero_Bhayangkara','Hero_Pemanah','Hero_Brahmana','Hero_Tabib','Hero_PendekarSilat','Hero_TelikSandi','Hero_EmpuKeris','Hero_Pawang','Hero_Resi','Hero_Senopati']),
 ('02_trash_mobs_t1_t10_2x5.png',(5,2),'Characters/Monsters',['Monster_T1_ForestTuyul','Monster_T2_MarshLeech','Monster_T3_LimestoneGolem','Monster_T4_BromoFireSpirit','Monster_T5_PurwoBanaspati','Monster_T6_MangroveCrab','Monster_T7_UluwatuSentinel','Monster_T8_LavaSalamander','Monster_T9_SeaSiluman','Monster_T10_KahyanganGuardian']),
 ('03_npc_dialogue_portraits_1x4.png',(4,1),'Characters/NPC',['NPC_PatihTrowulan','NPC_EmpuBesalen','NPC_TabibBalaiUsada','NPC_SaudagarPasar']),
 ('01_hero_jobs_2x5.png',(2,2),'Buildings',['Building_GrandPendopo','Building_BesalenEmpu','Building_BalaiUsada','Building_PasarBubat']),
 ('02_town_architecture_props_2x4.png',(4,2),'Environment/Props',['Prop_CandiBentar','Prop_GapuraBajangRatu','Prop_DwarapalaStatue','Prop_BanyanTree','Prop_MerchantCart','Prop_StoneLantern','Prop_TerracePaddy','Prop_BrickWall']),
 ('03_nusantara_world_map.png',None,'UI/Backgrounds',['BG_NusantaraWorldMap']),
 ('01_legendary_equipment_2x5.png',(5,2),'Icons/Equipment',['Equip_T1_IronwoodBuckler','Equip_T2_DragonfangKris','Equip_T3_RujakpoloMace','Equip_T4_MagmaPearlAmulet','Equip_T5_PurwoMantraRobe','Equip_T6_PasopatiGreatbow','Equip_T7_MajapahitRoyalPlate','Equip_T8_KrisOfMpuGandring','Equip_T9_SignetOfTheSouthSea','Equip_T10_CrownOfSuryaMajapahit']),
 ('02_currencies_materials_hazards_2x5.png',(5,2),'Icons/Currency',['Currency_Gobog','Currency_MonsterMaterials','Currency_PamorDust','Currency_RajahCharm','Currency_SuryaSeals','Hazard_PoisonSwamp','Hazard_MagmaBurn','Hazard_HeavyArmor','Hazard_UndeadCurse','Icon_RoyalChest']),
 ('03_nusantara_relics_3x4.png',(4,3),'Icons/Relics',['Relic_GoldenGong','Relic_SacredKrisSheath','Relic_MajapahitSeal','Relic_RoyalSpiceBox','Relic_TerracottaUrn','Relic_JadeGarudaPendant','Relic_MeteoricPamorOre','Relic_SpiritLotus','Relic_JamuElixir','Relic_BronzeTempleKey','Relic_SummoningBell','Relic_SacredWaterVessel']),
 ('01_status_hazard_buff_icons_2x5.png',(5,2),'Icons/Status',['Status_ToxicSwamp','Status_MagmaBurn','Status_HeavyArmor','Status_UndeadCurse','Status_ForestPoison','Buff_SquadAttack','Buff_SquadDefense','Buff_Haste','Buff_ExpBoost','Buff_GoldTax']),
 ('02_navigation_feature_icons_2x5.png',(5,2),'Icons/Navigation',['Nav_WorldMap','Nav_TavernRecruit','Nav_BesalenForge','Nav_TownUpgrades','Nav_RoyalShop','Nav_HeroRoster','Nav_RoyalDecrees','Nav_SumpahPalapa','Nav_ReforgeStats','Nav_Settings']),
 ('03_rarity_card_frames_2x4.png',(4,2),'UI/Frames',['Frame_Hero_Common','Frame_Hero_Rare','Frame_Hero_Heroic','Frame_Hero_Legendary','Frame_Item_Common','Frame_Item_Rare','Frame_Item_Heroic','Frame_Item_Legendary']),
 ('04_vfx_skill_impacts_3x4.png',(4,3),'VFX',['VFX_KrisSlash','VFX_PiercingThrust','VFX_HeavyImpact','VFX_CriticalFlash','VFX_SuryaNova','VFX_BlackMistHex','VFX_WhiteTigerFlurry','VFX_ArrowRainBurst','VFX_TirtaAmertaHeal','VFX_PamorShield','VFX_BesalenForgeSparks','VFX_AscensionRadiance']),
 ('05_quest_achievement_badges_3x4.png',(4,3),'Icons/Quests',['Quest_HuntMonsters','Quest_DefeatBoss','Quest_RecruitHeroes','Quest_SquadTraining','Quest_ForgeGear','Quest_EnhanceItems','Quest_TradeGoods','Quest_CollectTaxes','Quest_UpgradeBuildings','Quest_DiscoverRegion','Quest_SumpahPalapa','Quest_RoyalBounty']),
 ('01_splash_screen_title_logo.png',None,'UI/Backgrounds',['BG_SplashTitle']),
 ('02_store_promo_screenshots_1x4.png',None,'Marketing',['Promo_1_RecruitHeroes','Promo_2_ForgeGear','Promo_3_BossRaids','Promo_4_ExpandKingdom']),
 # ---- Priority Pack 1 (UI kit, app icon, gear, rigs) ----
 ('ui_panels_2x3.png',(3,2),'UI/Kit',['Kit_MainPanel','Kit_PopupWindow','Kit_CardFrame','Kit_TitleBar','Kit_TooltipBox','Kit_ToastBanner']),
 ('ui_buttons_3x4.png',(4,3),'UI/Kit',['Kit_Btn_Primary','Kit_Btn_Secondary','Kit_Btn_Premium','Kit_Btn_Neutral','Kit_Btn_Primary_Pressed','Kit_Btn_Secondary_Pressed','Kit_Btn_Premium_Pressed','Kit_Btn_Neutral_Pressed','Kit_Btn_Primary_Disabled','Kit_Btn_Secondary_Disabled','Kit_Btn_Premium_Disabled','Kit_Btn_Neutral_Disabled']),
 ('ui_bars_widgets_2x5.png',(5,2),'UI/Kit',['Kit_BarFrame','Kit_BarFill_HP','Kit_BarFill_Heal','Kit_BarFill_EXP','Kit_BossGauge','Kit_SliderKnob','Kit_ToggleOn','Kit_ToggleOff','Kit_TabActive','Kit_AlertBadge']),
 ('ui_small_icons_2x5.png',(5,2),'UI/Kit',['Kit_Icon_Close','Kit_Icon_Back','Kit_Icon_Info','Kit_Icon_Plus','Kit_Icon_Lock','Kit_Icon_Check','Kit_Icon_Star','Kit_ResourceChip','Kit_Icon_Timer','Kit_Icon_AdReward']),
 ('app_icon_candidates_2x2.png',(2,2),'Marketing/Icon',['AppIcon_CandidateA','AppIcon_CandidateB','AppIcon_CandidateC','AppIcon_CandidateD'],'tiles'),
 ('app_icon_layers_1x2.png',(2,1),'Marketing/Icon',['AppIcon_Foreground','AppIcon_Background'],'icon_layers'),
 ('gear_weapons_t1_t10_2x5.png',(5,2),'Icons/Gear',['Gear_Weapon_T1_VillageIronKris', 'Gear_Weapon_T2_BambooTombak', 'Gear_Weapon_T3_HuntersShortbow', 'Gear_Weapon_T4_LimestoneWarClub', 'Gear_Weapon_T5_BronzePedang', 'Gear_Weapon_T6_MangroveTrisula', 'Gear_Weapon_T7_FortressHalberd', 'Gear_Weapon_T8_VolcanicGlaive', 'Gear_Weapon_T9_AbyssalCoralKris', 'Gear_Weapon_T10_CelestialSunSpear']),
 ('gear_armor_t1_t10_2x5.png',(5,2),'Icons/Gear',['Gear_Armor_T1_WovenRattanVest', 'Gear_Armor_T2_LeatherJerkin', 'Gear_Armor_T3_StuddedHideArmor', 'Gear_Armor_T4_BronzeScaleVest', 'Gear_Armor_T5_BatikWarriorRobe', 'Gear_Armor_T6_SeaTurtleShellPlate', 'Gear_Armor_T7_BhayangkaraLamellar', 'Gear_Armor_T8_LavaForgedCuirass', 'Gear_Armor_T9_PearlTideMail', 'Gear_Armor_T10_KahyanganCelestialPlate']),
 ('gear_accessories_t1_t10_2x5.png',(5,2),'Icons/Gear',['Gear_Accessory_T1_WoodenPrayerBeads', 'Gear_Accessory_T2_CopperBangle', 'Gear_Accessory_T3_JadeEarring', 'Gear_Accessory_T4_EmberStoneRing', 'Gear_Accessory_T5_BoneTalisman', 'Gear_Accessory_T6_CoralAnklet', 'Gear_Accessory_T7_SilverKelatBahu', 'Gear_Accessory_T8_FireOpalPendant', 'Gear_Accessory_T9_MoonpearlNecklace', 'Gear_Accessory_T10_GarudaWingBrooch']),
 ('rig_hero_bhayangkara.png',(5, 3),'Characters/Rigs/Bhayangkara',['Rig_Bhayangkara_Head', 'Rig_Bhayangkara_HeadBlink', 'Rig_Bhayangkara_Torso', 'Rig_Bhayangkara_Pelvis', 'Rig_Bhayangkara_Weapon', 'Rig_Bhayangkara_UpperArmL', 'Rig_Bhayangkara_LowerArmL', 'Rig_Bhayangkara_HandL', 'Rig_Bhayangkara_UpperArmR', 'Rig_Bhayangkara_LowerArmR', 'Rig_Bhayangkara_HandR', 'Rig_Bhayangkara_ThighL', 'Rig_Bhayangkara_ShinFootL', 'Rig_Bhayangkara_ThighR', 'Rig_Bhayangkara_ShinFootR']),
 ('rig_hero_pemanah.png',(5, 3),'Characters/Rigs/Pemanah',['Rig_Pemanah_Head', 'Rig_Pemanah_HeadBlink', 'Rig_Pemanah_Torso', 'Rig_Pemanah_Pelvis', 'Rig_Pemanah_Weapon', 'Rig_Pemanah_UpperArmL', 'Rig_Pemanah_LowerArmL', 'Rig_Pemanah_HandL', 'Rig_Pemanah_UpperArmR', 'Rig_Pemanah_LowerArmR', 'Rig_Pemanah_HandR', 'Rig_Pemanah_ThighL', 'Rig_Pemanah_ShinFootL', 'Rig_Pemanah_ThighR', 'Rig_Pemanah_ShinFootR']),
 ('rig_hero_brahmana.png',(5, 3),'Characters/Rigs/Brahmana',['Rig_Brahmana_Head', 'Rig_Brahmana_HeadBlink', 'Rig_Brahmana_Torso', 'Rig_Brahmana_Pelvis', 'Rig_Brahmana_Weapon', 'Rig_Brahmana_UpperArmL', 'Rig_Brahmana_LowerArmL', 'Rig_Brahmana_HandL', 'Rig_Brahmana_UpperArmR', 'Rig_Brahmana_LowerArmR', 'Rig_Brahmana_HandR', 'Rig_Brahmana_ThighL', 'Rig_Brahmana_ShinFootL', 'Rig_Brahmana_ThighR', 'Rig_Brahmana_ShinFootR']),
 ('rig_hero_tabib.png',(5, 3),'Characters/Rigs/Tabib',['Rig_Tabib_Head', 'Rig_Tabib_HeadBlink', 'Rig_Tabib_Torso', 'Rig_Tabib_Pelvis', 'Rig_Tabib_Weapon', 'Rig_Tabib_UpperArmL', 'Rig_Tabib_LowerArmL', 'Rig_Tabib_HandL', 'Rig_Tabib_UpperArmR', 'Rig_Tabib_LowerArmR', 'Rig_Tabib_HandR', 'Rig_Tabib_ThighL', 'Rig_Tabib_ShinFootL', 'Rig_Tabib_ThighR', 'Rig_Tabib_ShinFootR']),
 ('rig_monster_t1_tuyul.png',(5, 3),'Characters/Rigs/ForestTuyul',['Rig_ForestTuyul_Head', 'Rig_ForestTuyul_HeadBlink', 'Rig_ForestTuyul_Torso', 'Rig_ForestTuyul_Pelvis', 'Rig_ForestTuyul_Weapon', 'Rig_ForestTuyul_UpperArmL', 'Rig_ForestTuyul_LowerArmL', 'Rig_ForestTuyul_HandL', 'Rig_ForestTuyul_UpperArmR', 'Rig_ForestTuyul_LowerArmR', 'Rig_ForestTuyul_HandR', 'Rig_ForestTuyul_ThighL', 'Rig_ForestTuyul_ShinFootL', 'Rig_ForestTuyul_ThighR', 'Rig_ForestTuyul_ShinFootR']),
 ('rig_monster_t2_leech.png',(5, 2),'Characters/Rigs/MarshLeech',['Rig_MarshLeech_Head', 'Rig_MarshLeech_HeadBlink', 'Rig_MarshLeech_Segment1', 'Rig_MarshLeech_Segment2', 'Rig_MarshLeech_Segment3', 'Rig_MarshLeech_Segment4', 'Rig_MarshLeech_Segment5', 'Rig_MarshLeech_Segment6', 'Rig_MarshLeech_Tail', 'Rig_MarshLeech_MouthOpen']),
 ('rig_monster_t3_golem.png',(5, 3),'Characters/Rigs/LimestoneGolem',['Rig_LimestoneGolem_Head', 'Rig_LimestoneGolem_HeadBlink', 'Rig_LimestoneGolem_Torso', 'Rig_LimestoneGolem_Pelvis', None, 'Rig_LimestoneGolem_UpperArmL', 'Rig_LimestoneGolem_LowerArmL', 'Rig_LimestoneGolem_HandL', 'Rig_LimestoneGolem_UpperArmR', 'Rig_LimestoneGolem_LowerArmR', 'Rig_LimestoneGolem_HandR', 'Rig_LimestoneGolem_ThighL', 'Rig_LimestoneGolem_ShinFootL', 'Rig_LimestoneGolem_ThighR', 'Rig_LimestoneGolem_ShinFootR']),
]
OBJ_T=26      # "not background" threshold (max channel distance from white)
BG_T=14       # flood-fill tolerance for background
MIN_MAIN_AREA=1500   # px; smaller 'main objects' are lone labels in an empty grid cell

def whiteness_dist(a):
    return (255 - a[...,:3].min(axis=2)).astype(np.int32)

def bbox_dist(a,b):
    # a,b = (y0,y1,x0,x1)
    dy=max(0,max(a[0],b[0])-min(a[1],b[1])); dx=max(0,max(a[2],b[2])-min(a[3],b[3]))
    return (dx*dx+dy*dy)**0.5

def extract_sheet(a, cols, rows):
    H,W=a.shape[:2]
    d=whiteness_dist(a)
    mask=ndi.binary_closing(d>OBJ_T,iterations=2)
    lab,n=ndi.label(mask)
    sizes=ndi.sum(mask,lab,range(1,n+1))
    objs=ndi.find_objects(lab)
    bb=[(sl[0].start,sl[0].stop,sl[1].start,sl[1].stop) for sl in objs]
    cents=ndi.center_of_mass(mask,lab,range(1,n+1))
    # main object per cell = largest component whose centroid lies in the cell
    mains=[]
    for r in range(rows):
        for c in range(cols):
            cx0,cx1=c*W/cols,(c+1)*W/cols; cy0,cy1=r*H/rows,(r+1)*H/rows
            best=-1
            for i in range(n):
                cy,cx=cents[i]
                if cx0<=cx<cx1 and cy0<=cy<cy1 and (best<0 or sizes[i]>sizes[best]): best=i
            if best>=0 and sizes[best]<MIN_MAIN_AREA: best=-1     # empty cell (only a label or specks)
            mains.append(best)
    owner=np.full(n,-1)
    valid=[(k,m) for k,m in enumerate(mains) if m>=0]
    for k,m in valid: owner[m]=k
    for i in range(n):
        if owner[i]>=0 or sizes[i]<12: continue
        dists=[bbox_dist(bb[i],bb[m]) for _,m in valid]
        j=int(np.argmin(dists))
        k,m=valid[j]
        top,bot,x0,x1=bb[i]
        if top<=bb[m][0] and bot>=bb[m][1] and x0<=bb[m][2] and x1>=bb[m][3]: continue   # encloses the object: tile shadow/frame
        if top>=bb[m][1]-3: continue                       # below the object: label text/banner
        if bot>bb[m][1]+6 and (x1-x0)>3*(bot-top): continue
        if dists[j]>40: continue                           # far stray speck
        owner[i]=k
    results=[]
    for k,m in enumerate(mains):
        if m<0: results.append(None); continue
        ids=np.where(owner==k)[0]+1
        sel=np.isin(lab,ids)
        ys,xs=np.where(sel)
        pad=6
        y0,y1=max(0,ys.min()-pad),min(H,ys.max()+1+pad); x0,x1=max(0,xs.min()-pad),min(W,xs.max()+1+pad)
        crop=a[y0:y1,x0:x1].astype(np.float32)
        own=ndi.binary_dilation(sel[y0:y1,x0:x1],iterations=3)
        dd=whiteness_dist(crop.astype(np.uint8))
        nearwhite=dd<=BG_T
        bl,bn=ndi.label(nearwhite)
        border=set(np.unique(np.concatenate([bl[0],bl[-1],bl[:,0],bl[:,-1]])))-{0}
        bg=np.isin(bl,list(border))
        for i,sl in enumerate(ndi.find_objects(bl)):
            if sl is None or (i+1) in border: continue
            comp=bl[sl]==(i+1)
            if comp.sum()<40: continue
            px=crop[sl][comp]
            if (px.min(axis=1)>=249).mean()>=0.9: bg[sl][comp]=True   # enclosed see-through hole
        bg|=~own                                                       # neighbours' pixels never leak in
        alpha=np.where(bg,0.0,1.0)
        band=ndi.binary_dilation(bg,iterations=2)&~bg
        alpha=np.where(band,np.clip(dd/60.0,0,1),alpha)
        rgb=crop[...,:3]
        with np.errstate(divide='ignore',invalid='ignore'):
            un=(rgb-255.0*(1-alpha[...,None]))/np.maximum(alpha[...,None],1e-3)
        rgb=np.where(band[...,None],np.clip(un,0,255),rgb)
        out=np.dstack([rgb,alpha*255]).astype(np.uint8)
        ys,xs=np.where(out[...,3]>8); t=4
        out=out[max(0,ys.min()-t):ys.max()+1+t, max(0,xs.min()-t):xs.max()+1+t]
        results.append(out)
    return results

def find_sheet(name):
    for root,_,files in os.walk(U):
        if name in files: return os.path.join(root,name)
    return None

def label_ribbon_bands(a, margin=8):
    """Row bands holding label ribbons that touch the objects. A ribbon is a thin (14-45 px) band whose cream fill
    covers a large share of the sheet width (every object in a grid row has one); tall cream areas are glows and are kept."""
    f=a.astype(np.int32); r,g,b=f[...,0],f[...,1],f[...,2]
    cream=(r>225)&(g>205)&(b>150)&(b<225)&(r-b>25)
    frac=cream.mean(axis=1); H=len(frac)
    bands=[];y=0
    while y<H:
        if frac[y]>0.12:
            s0=y;gap=0
            while y<H and gap<=3:
                gap=0 if frac[y]>0.06 else gap+1
                y+=1
            s1=y-gap
            if 14<=s1-s0<=45: bands.append((max(0,s0-margin),min(H,s1+12)))
        y+=1
    return bands

def find_promo_panels(a, n):
    """Split a full-bleed promo sheet into n vertical panels separated by light gutters."""
    col=a.astype(np.int32).min(axis=2).mean(axis=0)
    light=col>225
    runs=[];x=0;W=len(col)
    while x<W:
        if not light[x]:
            s=x
            while x<W and not light[x]: x+=1
            runs.append((s,x))
        x+=1
    runs=sorted(sorted(runs,key=lambda r:r[1]-r[0])[-n:])
    out=[]
    for x0,x1 in runs:
        rows=np.where(a[:,x0:x1].astype(np.int32).min(axis=2).mean(axis=1)<225)[0]
        out.append(a[rows.min():rows.max()+1,x0:x1])
    return out

# sheets whose label ribbons touch the object -> blank the ribbon band first (value = extra rows above the cream fill)
LABEL_OVERLAP={'02_navigation_feature_icons_2x5.png':8,'05_quest_achievement_badges_3x4.png':16,'03_rarity_card_frames_2x4.png':6,
               '04_vfx_skill_impacts_3x4.png':6,'03_npc_dialogue_portraits_1x4.png':6,
               'rig_hero_bhayangkara.png':4,'rig_hero_pemanah.png':4,'rig_hero_brahmana.png':4,'rig_hero_tabib.png':4,
               'rig_monster_t1_tuyul.png':4,'rig_monster_t2_leech.png':4,'rig_monster_t3_golem.png':4}
def strip_bottom_label(img):
    """Rig parts: a label ribbon fused to a thin part (spear, bow) sits at the crop bottom as a wide cream band - cut it off."""
    f=img.astype(np.int32); r,g,b,al=f[...,0],f[...,1],f[...,2],f[...,3]
    cream=(r>200)&(g>180)&(b>120)&(b<225)&(r-b>25)&(al>128)
    h=img.shape[0]; cut=None
    for y in range(h-1,int(h*0.7),-1):
        row=al[y]>128
        if row.sum()==0: continue
        if cream[y].sum()>=0.35*row.sum() and row.sum()>=20: cut=y
        elif cut is not None and y<cut-4: break
    if cut is None or cut<8: return img
    widths=[(al[y]>128).sum() for y in range(0,cut-4)]
    widths=[w for w in widths if w>0]
    band=max((al[y]>128).sum() for y in range(cut,h))
    if not widths or band<1.4*float(np.median(widths)): return img   # cream cloth/sleeves, not a label: keep
    out=img[:max(1,cut-3)].copy()
    ys,xs=np.where(out[...,3]>8)
    return out[:ys.max()+1+4, max(0,xs.min()-4):xs.max()+1+4] if len(ys) else img

def tile_crops(a, cols, rows, inset=6):
    """Full-bleed square tiles (app icons): bbox of the largest component per cell, cropped opaque."""
    H,W=a.shape[:2]; d=whiteness_dist(a); out=[]
    for r in range(rows):
        for c in range(cols):
            y0,y1,x0,x1=int(r*H/rows),int((r+1)*H/rows),int(c*W/cols),int((c+1)*W/cols)
            lab,n=ndi.label(d[y0:y1,x0:x1]>OBJ_T)
            if n==0: out.append(None); continue
            k=int(np.argmax(ndi.sum(np.ones_like(lab),lab,range(1,n+1))))+1
            sl=ndi.find_objects(lab)[k-1]
            t=a[y0+sl[0].start+inset:y0+sl[0].stop-inset, x0+sl[1].start+inset:x0+sl[1].stop-inset]
            br=lambda v: v.astype(np.int32).min(axis=-1).mean()>200       # leftover white/shadow edge lines
            T,B,L,Rt=0,t.shape[0],0,t.shape[1]
            while T<B-1 and br(t[T]): T+=1
            while B>T+1 and br(t[B-1]): B-=1
            while L<Rt-1 and br(t[:,L]): L+=1
            while Rt>L+1 and br(t[:,Rt-1]): Rt-=1
            m=3 if (T,B,L,Rt)!=(0,t.shape[0],0,t.shape[1]) else 0
            out.append(t[T+m:B-m, L+m:Rt-m])
    return out

report=[];missing=[]
for entry in SHEETS:
    f,grid,folder,names=entry[:4]; mode=entry[4] if len(entry)>4 else None
    path=find_sheet(f)
    if path is None: missing.append(f); continue
    a=np.asarray(Image.open(path).convert('RGB'))
    dest=os.path.join(MARKETING,folder[len('Marketing/'):]) if folder.startswith('Marketing/') else (MARKETING if folder=='Marketing' else os.path.join(OUT,folder))
    os.makedirs(dest,exist_ok=True)
    if grid is None:
        imgs=[a] if len(names)==1 else find_promo_panels(a,len(names))
        for k,img in enumerate(imgs):
            Image.fromarray(np.ascontiguousarray(img),'RGB').save(os.path.join(dest,names[k]+'.png'))
            report.append((folder,names[k],img.shape[1],img.shape[0]))
        continue
    cols,rows=grid
    if mode=='tiles':
        imgs=[(t,'RGB') for t in tile_crops(a,cols,rows)]
    elif mode=='icon_layers':
        fg=extract_sheet(a,cols,rows)[0]; bgt=tile_crops(a,cols,rows)[1]
        al,an=ndi.label(fg[...,3]>8)                      # drop the tile's shadow edges: keep the artwork's own blobs
        if an>1:
            sz=ndi.sum(np.ones_like(al),al,range(1,an+1))
            for i,v in enumerate(sz):
                if v<0.05*sz.max(): fg[...,3][al==i+1]=0
            ys,xs=np.where(fg[...,3]>8); fg=fg[ys.min():ys.max()+1,xs.min():xs.max()+1]
        imgs=[(fg,'RGBA'),(bgt,'RGB')]
    else:
        if f in LABEL_OVERLAP:
            a=a.copy()
            for y0,y1 in label_ribbon_bands(a,LABEL_OVERLAP[f]):
                a[y0:y1]=255                               # blank the ribbon band so it is not sliced
        imgs=[(t,'RGBA') for t in extract_sheet(a,cols,rows)]
        if f.startswith('rig_'): imgs=[(strip_bottom_label(t) if t is not None else None,m) for t,m in imgs]
    for k,(img,m) in enumerate(imgs):
        if k>=len(names) or names[k] is None: continue
        if img is None: print('EMPTY CELL',f,names[k]); continue
        Image.fromarray(np.ascontiguousarray(img),m).save(os.path.join(dest,names[k]+'.png'))
        report.append((folder,names[k],img.shape[1],img.shape[0]))
for r in report: print(*r)
if missing: print('MISSING sheets:',', '.join(missing)); sys.exit(1)
