#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using System;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// Priority Pack 1: turns the rig layouts written by Tools/assemble_rigs.py (Art/Characters/Rigs/&lt;Name&gt;/&lt;Name&gt;_Rig.json)
/// into prefabs under Prefabs/Rigs, animated at runtime by CutoutRig25D, and registers them in the art database.
/// Safe to run repeatedly; prefabs are overwritten.
/// </summary>
public static class MajapahitRigBuilderEditor
{
    public const string RIG_ART_ROOT = MajapahitArtDatabaseEditor.ART_ROOT + "/Characters/Rigs";
    public const string RIG_PREFAB_DIR = "Assets/_Project/Prefabs/Rigs";

    /// <summary>Rig folder name → hero job. Every other rig must be listed in MonsterTiers.</summary>
    public static readonly Dictionary<string, HeroJob> HeroRigs = new Dictionary<string, HeroJob>
    {
        { "Bhayangkara", HeroJob.Bhayangkara }, { "Pemanah", HeroJob.Pemanah },
        { "Brahmana", HeroJob.Brahmana }, { "Tabib", HeroJob.Tabib },
    };

    /// <summary>Rig folder name → regular-monster tier.</summary>
    public static readonly Dictionary<string, int> MonsterTiers = new Dictionary<string, int>
    {
        { "ForestTuyul", 1 }, { "MarshLeech", 2 }, { "LimestoneGolem", 3 },
    };

    [Serializable]
    public class RigJoint
    {
        public string name;
        public string parent;
        public string sprite;
        public float[] localPosition;
        public float restAngle;
        public float[] spriteOffset;
        public float spriteScale = 1f;
        public int order;
    }

    [Serializable]
    public class RigLayout
    {
        public string character;
        public string kind;
        public float targetHeight;
        public float restHeight;
        public string blinkSprite;
        public string attackSprite;
        public string weaponHand;
        public RigJoint[] joints;
    }

    private static readonly string[] RoleNames = { "Head", "Torso", "UpperArmL", "LowerArmL", "UpperArmR", "LowerArmR", "ThighL", "ShinFootL", "ThighR", "ShinFootR" };

    [MenuItem("Majapahit Tycoon/6. Build Cut-out Rig Prefabs", priority = 40)]
    public static void BuildAllRigsMenu()
    {
        List<string> report = new List<string>();
        int built = BuildAllRigs(report);
        MajapahitArtDatabase db = MajapahitArtDatabaseEditor.BuildDatabase(out List<string> missing);
        string msg = $"Built {built} rig prefab(s) in {RIG_PREFAB_DIR}.";
        if (db != null) msg += $"\nArt database now has {db.CountRigs()} rig(s) assigned.";
        if (report.Count > 0) msg += "\n\n" + string.Join("\n", report);
        Debug.Log("[Majapahit Tycoon] " + msg);
        EditorUtility.DisplayDialog("Majapahit Tycoon - Rigs", msg, "OK");
    }

    public static int BuildAllRigs(List<string> report)
    {
        if (!AssetDatabase.IsValidFolder(RIG_ART_ROOT)) { report.Add($"No rigs found in {RIG_ART_ROOT}."); return 0; }
        MajapahitPrefabBuilderEditor.EnsureFolder(RIG_PREFAB_DIR);
        int built = 0;
        foreach (string dir in Directory.GetDirectories(RIG_ART_ROOT))
        {
            string name = Path.GetFileName(dir);
            string json = Path.Combine(dir, name + "_Rig.json").Replace('\\', '/');
            if (!File.Exists(json)) { report.Add($"{name}: no {name}_Rig.json (run Tools/assemble_rigs.py)."); continue; }
            RigLayout layout = JsonUtility.FromJson<RigLayout>(File.ReadAllText(json));
            if (layout == null || layout.joints == null || layout.joints.Length == 0) { report.Add($"{name}: empty layout."); continue; }
            if (BuildRigPrefab(layout, dir.Replace('\\', '/'), report) != null) built++;
        }
        AssetDatabase.SaveAssets();
        return built;
    }

    public static string PrefabPath(string character) => $"{RIG_PREFAB_DIR}/Rig_{character}.prefab";

    private static GameObject BuildRigPrefab(RigLayout layout, string folder, List<string> report)
    {
        GameObject root = new GameObject("Rig_" + layout.character);
        try
        {
            root.AddComponent<SortingGroup>();           // the rig sorts as one character against the world
            float scale = layout.restHeight > 0.0001f ? layout.targetHeight / layout.restHeight : 1f;
            root.transform.localScale = Vector3.one * scale;

            Transform pose = new GameObject("Pose").transform;
            pose.SetParent(root.transform, false);

            CutoutRig25D rig = root.AddComponent<CutoutRig25D>();
            rig.kind = layout.kind == "worm" ? CutoutRig25D.RigKind.Worm : CutoutRig25D.RigKind.Humanoid;
            rig.poseRoot = pose;
            rig.weaponInLeftHand = layout.weaponHand == "L";

            int n = layout.joints.Length;
            Transform[] joints = new Transform[n];
            float[] rest = new float[n];
            SpriteRenderer[] renderers = new SpriteRenderer[n];
            Dictionary<string, int> index = new Dictionary<string, int>();

            for (int i = 0; i < n; i++)
            {
                RigJoint j = layout.joints[i];
                Transform parent = string.IsNullOrEmpty(j.parent) ? pose : joints[index[j.parent]];
                Transform t = new GameObject(j.name).transform;
                t.SetParent(parent, false);
                t.localPosition = V(j.localPosition);
                t.localRotation = Quaternion.Euler(0f, 0f, j.restAngle);
                joints[i] = t; rest[i] = j.restAngle; index[j.name] = i;

                GameObject spriteGo = new GameObject("Sprite");
                spriteGo.transform.SetParent(t, false);
                spriteGo.transform.localPosition = V(j.spriteOffset);
                spriteGo.transform.localScale = Vector3.one * (j.spriteScale > 0f ? j.spriteScale : 1f);
                SpriteRenderer sr = spriteGo.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite(folder, j.sprite, report);
                sr.sortingOrder = j.order;
                renderers[i] = sr;
                if (j.name == "Head") { rig.headRenderer = sr; rig.headSprite = sr.sprite; }
            }

            int[] roles = new int[CutoutRig25D.ROLE_COUNT];
            for (int r = 0; r < roles.Length; r++) roles[r] = index.TryGetValue(RoleNames[r], out int k) ? k : -1;

            rig.joints = joints;
            rig.restAngles = rest;
            rig.renderers = renderers;
            rig.roleJoint = roles;
            rig.blinkSprite = string.IsNullOrEmpty(layout.blinkSprite) ? null : LoadSprite(folder, layout.blinkSprite, report);
            rig.attackSprite = string.IsNullOrEmpty(layout.attackSprite) ? null : LoadSprite(folder, layout.attackSprite, report);

            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(layout.character));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static Vector3 V(float[] a) => a != null && a.Length >= 2 ? new Vector3(a[0], a[1], 0f) : Vector3.zero;

    private static Sprite LoadSprite(string folder, string file, List<string> report)
    {
        string path = $"{folder}/{file}.png";
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                MajapahitArtImportPostprocessor.ApplyRules(importer, path);
                importer.SaveAndReimport();
                s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
        }
        if (s == null) report.Add("Missing rig sprite " + path);
        return s;
    }

    /// <summary>Loads the built rig prefabs into the database arrays (called by the art database builder).</summary>
    public static void AssignRigs(MajapahitArtDatabase db)
    {
        db.heroRigs = new GameObject[10];
        db.monsterRigs = new GameObject[10];
        foreach (KeyValuePair<string, HeroJob> kv in HeroRigs)
            db.heroRigs[(int)kv.Value] = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(kv.Key));
        foreach (KeyValuePair<string, int> kv in MonsterTiers)
            db.monsterRigs[kv.Value - 1] = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(kv.Key));
    }
}
#endif
