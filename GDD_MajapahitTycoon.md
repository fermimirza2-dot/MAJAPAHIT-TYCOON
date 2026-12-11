# GAME DESIGN DOCUMENT: MAJAPAHIT TYCOON
**Genre:** 2.5D Isometric Idle RPG / Hero Management & Guild Tycoon
**Platform:** Android (Global Market, English UI)
**Engine & Architecture:** Unity 2022.3 LTS / Unity 6 (C#), Orthographic 2.5D, chunk teleportation + background simulation

## 1. Core Gameplay Loop
1. **Recruit & Compose (Grand Pendopo):** Hire heroes from 10 Nusantara Jobs with 4 Grades (Normal, Rare, Heroic, Legendary) and random Traits.
2. **Deploy & Teleport (Soft-Gate World Map):** All 10 regions are open with no level locks. Combine Jobs, Squad Synergies and gear sub-stats to beat Recommended CP and counter Map Hazards (-30% CP if uncountered).
3. **Closed-Loop Town Economy:** Heroes auto-hunt for Gobog and Monster Materials, pay a 30% guild tax, then return to Trowulan to buy Jamu at Balai Usada and gear at Pasar Bubat.
4. **Forge, Enhance +15 & Raid Bosses:** Auto-salvage low drops into Pamor Dust, forge at Besalen Empu, enhance +0 to +15 (Rajah Charms protect from +7), and summon Region Bosses to unlock Blueprints.

## 2. Jobs
- **Starter (Pendopo Lv.1):** Bhayangkara (Tank), Pemanah (Crit DPS), Brahmana (Magic AoE), Tabib (Healer).
- **Unlockable:** PendekarSilat (Lv.3), TelikSandi (Lv.4), EmpuKeris (Lv.5), Pawang (Lv.7), Resi (Lv.9), Senopati (Lv.12).

## 3. Editor Setup Order (run once per new scene)
1. `Majapahit Tycoon/1. Build Main Scene Hierarchy`
2. `Majapahit Tycoon/2. Build 2.5D Prefabs & Region Chunks (All)`
3. `Majapahit Tycoon/3. Build & Wire Complete HUD Canvas`
4. `Majapahit Tycoon/4. Configure Android Release Settings`
5. `Majapahit Tycoon/6. Build Cut-out Rig Prefabs` (7 animated rigs; also rebuilds the art database)
6. `Majapahit Tycoon/5. Build Art Database & Apply Art` (210 sprites + rigs; answer "Rebuild HUD" so every panel picks up the UI kit)
7. Run `4. Configure Android Release Settings` again after switching to Android so the adaptive app icon is applied.
8. Save the scene and press Play.

## 4. Art Pack (Gemini, 18 + 16 sheets → 210 sprites + 7 rigs)
Re-slice with `python3 Tools/slice_art_pack.py --sheets "<MAJAPAHIT TYCOON folder>" --out Assets/_Project/Art`.
- **World:** 10 heroes, 10 monsters, 10 bosses, 10 region tiles, 4 Trowulan buildings, 8 town props (gates, Dwarapala, banyan, lanterns, cart, paddy, walls).
- **Combat VFX:** 12 pooled skill impacts (`SkillImpactVfxManager`): one signature effect per job, Critical Flash on crits, Ascension Radiance on boss kills.
- **UI:** 10 navigation medallions, 12 quest badges (Royal Decrees), 4 hero + 4 item rarity frames, 4 NPC portraits (FTUE hosts, Spice Merchant), 12 relic icons (reserved for a future Relic system), currencies, hazards, buffs, equipment.
- **Full-screen:** Nusantara sea chart (World Map background) and the title screen (shown once per launch).
- **Store:** `Marketing/` holds the 4 promo panels; `Marketing/PlayStore/` has 2:1 padded versions and a 1024x500 feature graphic.

### Priority Pack 1 (16 sheets)
- **UI kit:** 6 nine-slice panels, 4 button styles × 3 states (sprite swap), bars, boss gauge, toggles, slider knob, 10 small icons. The HUD builder skins every panel, button, chip, toast, popup, toggle and progress bar with it.
- **Gear:** 30 generic gear icons (weapon / armour / accessory × tier 1-10); boss blueprint gear keeps its own art.
- **App icon:** Senopati adaptive icon (432 px layers), legacy 192 px, Play Store 512 px, white notification icon (96 px).
- **Cut-out rigs:** Bhayangkara, Pemanah, Brahmana, Tabib, Forest Tuyul, Marsh Leech, Limestone Golem. `Tools/assemble_rigs.py` builds each rest pose into `<Name>_Rig.json`; menu 6 turns them into prefabs animated procedurally by `CutoutRig25D` (idle, walk, attack, hit, knock-out, blink; worm ripple and bite). Jobs and tiers without a rig keep their flat sprite.
