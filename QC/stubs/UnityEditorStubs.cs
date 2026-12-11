using System;
using UnityEngine;

namespace UnityEditor
{
    public class InitializeOnLoadAttribute : Attribute { }
    public static class EditorApplication { public static Action delayCall; }
    public class MenuItem : Attribute { public MenuItem(string s) { } public int priority; }
    public class CustomEditor : Attribute { public CustomEditor(Type t) { } }
    public class EditorWindow : ScriptableObjectStub { }
    public class ScriptableObjectStub : UnityEngine.Object { }
    public class Editor : ScriptableObjectStub { public virtual void OnInspectorGUI() { } public bool DrawDefaultInspector() => true; }
    public static class Undo
    {
        public static void RecordObject(UnityEngine.Object o, string n) { } public static void RegisterCreatedObjectUndo(UnityEngine.Object o, string n) { }
        public static void DestroyObjectImmediate(UnityEngine.Object o) { } public static T AddComponent<T>(GameObject g) where T : Component => null;
        public static void IncrementCurrentGroup() { } public static int GetCurrentGroup() => 0; public static void SetCurrentGroupName(string n) { }
        public static void CollapseUndoOperations(int g) { }
    }
    public static class EditorUtility { public static bool DisplayDialog(string a, string b, string c) => true; public static bool DisplayDialog(string a, string b, string c, string d) => true; public static void SetDirty(UnityEngine.Object o) { } }
    public static class Selection { public static GameObject activeGameObject; }
    public static class GUILayout { public static void Space(float f) { } public static bool Button(string s, params object[] o) => false; public static object Height(float f) => null; }
    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string p) where T : UnityEngine.Object => null; public static UnityEngine.Object[] LoadAllAssetsAtPath(string p) => null;
        public static T GetBuiltinExtraResource<T>(string p) where T : UnityEngine.Object => null; public static void CreateAsset(UnityEngine.Object o, string p) { }
        public static void SaveAssets() { } public static bool IsValidFolder(string p) => true; public static string CreateFolder(string a, string b) => "";
        public static void ImportAsset(string p, ImportAssetOptions o) { } public static string[] FindAssets(string f, string[] folders) => null;
        public static string GUIDToAssetPath(string g) => ""; public static void StartAssetEditing() { } public static void StopAssetEditing() { }
    }
    public enum ImportAssetOptions { Default, ForceUpdate }
    public static class PrefabUtility { public static GameObject SaveAsPrefabAsset(GameObject g, string p) => null; public static GameObject LoadPrefabContents(string p) => null; public static void UnloadPrefabContents(GameObject g) { } }
    public class AssetImporter : UnityEngine.Object { public static AssetImporter GetAtPath(string p) => null; public bool importSettingsMissing; public void SaveAndReimport() { } }
    public enum TextureImporterType { Default, Sprite }
    public enum SpriteImportMode { None, Single, Multiple }
    public enum TextureImporterFormat { Automatic, ASTC_6x6 }
    public class TextureImporterSettings { public int spriteAlignment; public Vector2 spritePivot; public SpriteMeshType spriteMeshType; }
    public class TextureImporterPlatformSettings { public string name; public bool overridden; public TextureImporterFormat format; public int maxTextureSize, compressionQuality; }
    public class TextureImporter : AssetImporter
    {
        public UnityEngine.Vector4 spriteBorder; public void GetSourceTextureWidthAndHeight(out int w, out int h) { w = 256; h = 128; }
        public TextureImporterType textureType; public SpriteImportMode spriteImportMode; public bool mipmapEnabled, alphaIsTransparency;
        public FilterMode filterMode; public TextureWrapMode wrapMode; public float spritePixelsPerUnit;
        public void ReadTextureSettings(TextureImporterSettings s) { } public void SetTextureSettings(TextureImporterSettings s) { }
        public TextureImporterPlatformSettings GetPlatformTextureSettings(string p) => null; public void SetPlatformTextureSettings(TextureImporterPlatformSettings s) { }
    }
    public class AssetPostprocessor { public string assetPath; public AssetImporter assetImporter; }
    public class SerializedProperty { public int intValue; }
    public class SerializedObject { public SerializedObject(UnityEngine.Object o) { } public SerializedProperty FindProperty(string n) => null; public bool ApplyModifiedPropertiesWithoutUndo() => true; }
    public enum ScriptingImplementation { Mono2x, IL2CPP }
    public enum ManagedStrippingLevel { Disabled, Low, Medium, High }
    public enum AndroidArchitecture { None, ARMv7, ARM64 }
    public enum AndroidSdkVersions { AndroidApiLevelAuto = 0, AndroidApiLevel26 = 26 }
    public enum UIOrientation { Portrait, PortraitUpsideDown, LandscapeRight, LandscapeLeft, AutoRotation }
    public enum BuildTarget { StandaloneWindows, Android }
    public enum BuildTargetGroup { Standalone, Android }
    public static class EditorUserBuildSettings { public static bool buildAppBundle; public static BuildTarget activeBuildTarget; public static bool SwitchActiveBuildTarget(BuildTargetGroup g, BuildTarget t) => true; }
    public enum IconKind { Any, Application }
    public class PlatformIconKind { }
    public class PlatformIcon { public void SetTextures(params UnityEngine.Texture2D[] t) { } }
    public static class PlayerSettings
    {
        public static void SetIcons(UnityEditor.Build.NamedBuildTarget t, UnityEngine.Texture2D[] icons, IconKind k) { }
        public static PlatformIcon[] GetPlatformIcons(UnityEditor.Build.NamedBuildTarget t, PlatformIconKind k) => new PlatformIcon[] { new PlatformIcon() };
        public static void SetPlatformIcons(UnityEditor.Build.NamedBuildTarget t, PlatformIconKind k, PlatformIcon[] icons) { }
        public static string productName; public static UIOrientation defaultInterfaceOrientation;
        public static bool allowedAutorotateToLandscapeLeft, allowedAutorotateToLandscapeRight, allowedAutorotateToPortrait, allowedAutorotateToPortraitUpsideDown;
        public static void SetScriptingBackend(Build.NamedBuildTarget t, ScriptingImplementation s) { }
        public static string GetApplicationIdentifier(Build.NamedBuildTarget t) => ""; public static void SetApplicationIdentifier(Build.NamedBuildTarget t, string id) { }
        public static string GetScriptingDefineSymbols(Build.NamedBuildTarget t) => ""; public static void SetScriptingDefineSymbols(Build.NamedBuildTarget t, string s) { }
        public static void SetManagedStrippingLevel(Build.NamedBuildTarget t, ManagedStrippingLevel l) { }
        public static class Android { public static AndroidArchitecture targetArchitectures; public static AndroidSdkVersions minSdkVersion, targetSdkVersion; }
    }
}
namespace UnityEditor.Build { public struct NamedBuildTarget { public static NamedBuildTarget Android, iOS, Standalone, Unknown; } }
namespace UnityEditor.SceneManagement { public static class EditorSceneManager { public static bool MarkSceneDirty(UnityEngine.SceneManagement.Scene s) => true; } }
namespace UnityEditor.Events
{
    public static class UnityEventTools { public static void AddPersistentListener(UnityEngine.Events.UnityEvent e, UnityEngine.Events.UnityAction a) { } }
}
namespace UnityEditor.Animations
{
    using UnityEngine;
    public enum AnimatorConditionMode { If = 1, IfNot = 2 }
    public class AnimatorStateTransition { public bool hasExitTime; public float duration, exitTime; public void AddCondition(AnimatorConditionMode m, float t, string p) { } }
    public class AnimatorState : UnityEngine.Object { public AnimatorStateTransition AddTransition(AnimatorState s) => null; }
    public class AnimatorStateMachine : UnityEngine.Object { public AnimatorState defaultState; public AnimatorState AddState(string n) => null; public AnimatorStateTransition AddAnyStateTransition(AnimatorState s) => null; }
    public class AnimatorControllerLayer { public AnimatorStateMachine stateMachine; }
    public class AnimatorController : RuntimeAnimatorController
    {
        public AnimatorControllerLayer[] layers;
        public static AnimatorController CreateAnimatorControllerAtPath(string p) => null;
        public void AddParameter(string n, AnimatorControllerParameterType t) { }
    }
}

namespace UnityEditor.Android { public static class AndroidPlatformIconKind { public static UnityEditor.PlatformIconKind Adaptive = new UnityEditor.PlatformIconKind(), Round = new UnityEditor.PlatformIconKind(), Legacy = new UnityEditor.PlatformIconKind(); } }
