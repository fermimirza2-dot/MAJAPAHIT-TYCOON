# Majapahit Tycoon

2.5D isometric idle RPG and kingdom guild tycoon set in the 14th-century Majapahit Kingdom, built in Unity for the global Android market (Google Play). All in-game text is English; Nusantara terms (Gobog, Pamor, Bhayangkara, Besalen, Trowulan) are kept as cultural flavour.

## What is in this repository

| Folder | Contents |
| --- | --- |
| `Assets/_Project/Scripts/Core` | Game logic, data models, singleton managers, save system (v4), economy formulas |
| `Assets/_Project/Scripts/Visuals` | 2.5D billboards, camera, pooled floating text and skill VFX, cut-out rig animator (`CutoutRig25D`) |
| `Assets/_Project/Scripts/UI` | Event-driven HUD and panel controllers (TextMeshPro) |
| `Assets/_Project/Scripts/Editor` | One-click Editor builders (menu `Majapahit Tycoon/`) |
| `Assets/_Project/Art` | 309 PNGs from the Gemini art pack (210 database sprites + 99 rig parts) and 7 rig layouts (JSON) |
| `Assets/_Project/AppIcon` | Android adaptive icon layers, legacy and notification icons |
| `Marketing` | Store promo panels, icon candidates, Play Store icon and feature graphic |
| `Tools` | `slice_art_pack.py` (cuts Gemini sheets into sprites), `assemble_rigs.py` (builds rig rest poses) |
| `QC` | Offline test harness (Mono + Unity API stubs) |
| `GDD_MajapahitTycoon.md` | Game design document and Editor setup order |

This repository holds the `Assets/_Project` folder and its tools, not a full Unity project. Copy `Assets/_Project` into a Unity 2022.3 LTS or Unity 6 project (URP) with TextMeshPro installed.

## Setup in Unity

1. `Majapahit Tycoon/1. Build Main Scene Hierarchy`
2. `Majapahit Tycoon/2. Build 2.5D Prefabs & Region Chunks (All)`
3. `Majapahit Tycoon/3. Build & Wire Complete HUD Canvas`
4. `Majapahit Tycoon/4. Configure Android Release Settings` (run again after switching to Android to apply the adaptive icon)
5. `Majapahit Tycoon/6. Build Cut-out Rig Prefabs`
6. `Majapahit Tycoon/5. Build Art Database & Apply Art`, then answer "Rebuild HUD"
7. Save the scene and press Play.

Optional SDKs: Unity IAP (`UNITY_PURCHASING`) and Google Mobile Ads (`GOOGLE_MOBILE_ADS`) are detected automatically by `Editor/Defines`.

## Art pipeline

```bash
pip install pillow numpy scipy
python3 Tools/slice_art_pack.py --sheets "<folder with the Gemini sheets>" --out Assets/_Project/Art
python3 Tools/assemble_rigs.py --art Assets/_Project/Art --preview /tmp/rig_previews
```

## Offline QC

```bash
./QC/run_qc.sh
```

Compiles the scripts against Unity API stubs in six configurations (runtime, IAP + Ads, receipt validation, Editor, Editor + Android, Defines) and runs the 205 behavioural tests. The stubs only stand in for Unity; always confirm in the Unity Editor and on a device.
