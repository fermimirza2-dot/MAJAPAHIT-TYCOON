// Minimal compile-only stubs of the Unity APIs used by Majapahit Tycoon. Bodies are dummies.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public static implicit operator bool(Object o) => !ReferenceEquals(o, null);
        public static T Instantiate<T>(T original) where T : Object => original;
        public static T Instantiate<T>(T original, Transform parent) where T : Object => original;
        public static T Instantiate<T>(T original, Vector3 pos, Quaternion rot) where T : Object => original;
        public static T Instantiate<T>(T original, Transform parent, bool worldStays) where T : Object => original;
        public static void Destroy(Object o) { }
        public static void DestroyImmediate(Object o) { }
        public static T FindFirstObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object => null;
    }
    public enum FindObjectsSortMode { None, InstanceID }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject, new() => new T(); }
    public class CreateAssetMenuAttribute : Attribute { public string menuName, fileName; }
    public static class Resources { public static T Load<T>(string p) where T : Object => null; }
    public static class Time2 {}
    public class Component : Object
    {
        public GameObject gameObject; public Transform transform; public string tag;
        public T GetComponent<T>() => gameObject != null ? gameObject.GetComponent<T>() : default(T);
        public T GetComponentInParent<T>() => default(T);
    }
    public class Behaviour : Component { public bool enabled; public bool isActiveAndEnabled; }
    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator e) => null;
        public void StopCoroutine(Coroutine c) { }
    }
    public class Coroutine { }
    public class YieldInstruction { }
    public class WaitForSeconds : YieldInstruction { public WaitForSeconds(float s) { } }
    public class GameObject : Object
    {
        // QC stub: a minimal working component model (transform, AddComponent, GetComponent, SetActive).
        private readonly System.Collections.Generic.List<Component> comps = new System.Collections.Generic.List<Component>();
        public GameObject(string n) : this(n, new Type[0]) { }
        public GameObject(string n, params Type[] c)
        {
            bool rect = Array.IndexOf(c, typeof(RectTransform)) >= 0;
            transform = rect ? new RectTransform() : new Transform();
            transform.gameObject = this; transform.transform = transform; comps.Add(transform);
            activeSelf = activeInHierarchy = true;
        }
        public Transform transform; public int layer; public string tag; public bool activeSelf, activeInHierarchy; public bool isStatic;
        public SceneManagement.Scene scene;
        public void SetActive(bool b) { activeSelf = activeInHierarchy = b; }
        public T GetComponent<T>() { foreach (Component x in comps) if (x is T) return (T)(object)x; return default(T); }
        public T AddComponent<T>() where T : Component { T x = Activator.CreateInstance<T>(); x.gameObject = this; x.transform = transform; comps.Add(x); return x; }
        public static GameObject Find(string n) => null;
        public static GameObject CreatePrimitive(PrimitiveType t) => null;
    }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public class Transform : Component, IEnumerable
    {
        public void SetAsLastSibling() { } public void SetSiblingIndex(int i) { }
        public Vector3 position, localPosition, localScale, lossyScale, localEulerAngles, right, forward; public Quaternion rotation, localRotation;
        public Transform parent; public int childCount;
        public Transform Find(string n) => null; public Transform GetChild(int i) => null;
        public void SetParent(Transform p) { } public void SetParent(Transform p, bool w) { }
        public IEnumerator GetEnumerator() => null;
    }
    public class RectTransform : Transform
    {
        public Vector2 anchorMin, anchorMax, offsetMin, offsetMax, pivot, anchoredPosition, sizeDelta;
    }
    public struct Vector2
    {
        public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero, one, right; public float magnitude => 0; public float sqrMagnitude => 1; public void Normalize() { }
        public static Vector2 operator -(Vector2 a, Vector2 b) => a; public static Vector2 operator *(Vector2 a, float b) => a;
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
    }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero, one; public float magnitude => 0; public float sqrMagnitude => 0; public Vector3 normalized => this;
        public void Normalize() { }
        public static Vector3 operator +(Vector3 a, Vector3 b) => a; public static Vector3 operator -(Vector3 a, Vector3 b) => a;
        public static Vector3 operator -(Vector3 a) => a;
        public static Vector3 operator *(Vector3 a, float b) => a; public static Vector3 operator *(float b, Vector3 a) => a;
        public static Vector3 SmoothDamp(Vector3 c, Vector3 t, ref Vector3 v, float s) => c;
    }
    public struct Quaternion { public Vector3 eulerAngles; public static Quaternion identity; public static Quaternion Euler(Vector3 e) => new Quaternion { eulerAngles = e }; public static Quaternion Euler(float x, float y, float z) => new Quaternion { eulerAngles = new Vector3(x, y, z) }; }
    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static bool operator ==(Color x, Color y) => x.r == y.r && x.g == y.g && x.b == y.b && x.a == y.a; public static bool operator !=(Color x, Color y) => !(x == y);
        public override bool Equals(object o) => o is Color c && c == this; public override int GetHashCode() => 0;
        public static Color white, black, green, yellow, gray;
    }
    public struct Color32 { public Color32(byte r, byte g, byte b, byte a) { } }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } public static Vector4 zero => new Vector4(0, 0, 0, 0); }
    public static class Mathf
    {
        public const float PI = 3.14159265f;
        public static float Cos(float f) => (float)Math.Cos(f);
        public static float DeltaAngle(float a, float b) { float d = ((b - a) % 360f + 540f) % 360f - 180f; return d; }
        public static float Clamp(float v, float a, float b) => v < a ? a : (v > b ? b : v); public static int Clamp(int v, int a, int b) => v < a ? a : (v > b ? b : v);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f); public static float Max(float a, float b) => Math.Max(a, b); public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b); public static int Min(int a, int b) => Math.Min(a, b);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b); public static float Round(float a) => (float)Math.Round(a, MidpointRounding.ToEven); public static int RoundToInt(float a) => (int)Math.Round(a, MidpointRounding.ToEven);
        public static int FloorToInt(float a) => (int)Math.Floor(a); public static int CeilToInt(float a) => (int)Math.Ceiling(a); public static float Abs(float a) => Math.Abs(a);
        public static float Sqrt(float a) => (float)Math.Sqrt(a); public static float Sin(float a) => (float)Math.Sin(a); public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float MoveTowards(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d; public static bool Approximately(float a, float b) => Math.Abs(a - b) < 1e-6f;
        public static float SmoothDamp(float c, float t, ref float v, float s) => t;
    }
    public static class Random
    {
        public static System.Random rng = new System.Random(42);
        public static float ForcedValue = -1f;
        public static float value => ForcedValue >= 0f ? ForcedValue : (float)rng.NextDouble();
        public static float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a); public static int Range(int a, int b) => rng.Next(a, b);
        public static Vector2 insideUnitCircle;
    }
    public static class Debug { public static bool isDebugBuild; public static void Log(object o) { } public static void LogWarning(object o) { } public static void LogError(object o) { } }
    public static class Time { public static float deltaTime, unscaledDeltaTime, unscaledTime, realtimeSinceStartup, time; }
    public enum RuntimePlatform { Android, IPhonePlayer, WindowsEditor }
    public static class Application { public static string persistentDataPath, identifier; public static bool isEditor; public static int targetFrameRate; public static RuntimePlatform platform; }
    public static class QualitySettings { public static int vSyncCount; }
    public static class JsonUtility { public static string ToJson(object o) => ""; public static string ToJson(object o, bool p) => ""; public static T FromJson<T>(string s) => default(T); }
    public static class LayerMask { public static int NameToLayer(string n) => 0; }
    public class Camera : Behaviour { public static Camera main; public bool orthographic; public float orthographicSize, nearClipPlane, farClipPlane; }
    public class AudioListener : Behaviour { }
    public class AudioClip : Object { }
    public class AudioSource : Behaviour { public bool playOnAwake, loop; public float spatialBlend; public void PlayOneShot(AudioClip c, float v) { } }
    public enum LightType { Spot, Directional, Point }
    public class Light : Behaviour { public LightType type; public float intensity; }
    public class Renderer : Component { public Material sharedMaterial; public int sortingOrder; public bool enabled = true; }
    public class MeshRenderer : Renderer { }
    public class SpriteRenderer : Renderer { public Sprite sprite; public Color color; public bool flipX; }
    public class Collider : Component { }
    public struct Bounds { public Vector3 size; }
    public class Sprite : Object { public Bounds bounds; }
    public class Shader : Object { public static Shader Find(string n) => null; }
    public class Material : Object
    {
        public Material(Shader s) { } public Material(Material m) { }
        public bool HasProperty(string n) => true; public void SetColor(string n, Color c) { } public void SetColor(int n, Color c) { }
        public void SetFloat(string n, float f) { } public void SetFloat(int n, float f) { } public void EnableKeyword(string k) { }
    }
    public class Texture : Object { }
    public enum TextureFormat { RGBA32 }
    public enum FilterMode { Point, Bilinear }
    public enum TextureWrapMode { Repeat, Clamp }
    public class Texture2D : Texture
    {
        public Texture2D(int w, int h, TextureFormat f, bool m) { } public void SetPixels32(Color32[] p) { } public void Apply() { }
    }
    public static class ImageConversion { public static byte[] EncodeToPNG(this Texture2D t) => null; }
    public enum SpriteAlignment { Center, TopLeft, TopCenter, TopRight, LeftCenter, RightCenter, BottomLeft, BottomCenter, BottomRight, Custom }
    public enum SpriteMeshType { FullRect, Tight }
    public enum AnimatorCullingMode { AlwaysAnimate, CullUpdateTransforms, CullCompletely }
    public class RuntimeAnimatorController : Object { }
    public class Animator : Behaviour
    {
        public RuntimeAnimatorController runtimeAnimatorController; public AnimatorCullingMode cullingMode;
        public static int StringToHash(string s) => 0; public void SetBool(int id, bool b) { } public void SetTrigger(int id) { }
    }
    public enum AnimatorControllerParameterType { Float = 1, Int = 3, Bool = 4, Trigger = 9 }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public class Canvas : Behaviour { public RenderMode renderMode; public int sortingOrder; }
    public class CanvasGroup : Behaviour { public float alpha; public bool blocksRaycasts, interactable; }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public class RectOffset { public int left, right, top, bottom; public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; } }
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
    public struct Touch { public TouchPhase phase; public Vector2 position, deltaPosition; public int fingerId; }
    public static class Input
    {
        public static int touchCount; public static Vector3 mousePosition;
        public static Touch GetTouch(int i) => default(Touch);
        public static bool GetMouseButtonDown(int b) => false; public static bool GetMouseButton(int b) => false; public static bool GetMouseButtonUp(int b) => false;
        public static float GetAxis(string a) => 0;
    }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public class SerializeField : Attribute { }
    public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, SubsystemRegistration }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
}

namespace UnityEngine.SceneManagement { public struct Scene { } }
namespace UnityEngine.Rendering { public class SortingGroup : UnityEngine.Behaviour { } }

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T0>(T0 a);
    public class UnityEventBase { public void RemoveAllListeners() { } }
    public class UnityEvent : UnityEventBase { private UnityAction calls; public void AddListener(UnityAction a) { calls += a; } public void RemoveListener(UnityAction a) { calls -= a; } public void Invoke() { if (calls != null) calls(); } }
    public class UnityEvent<T0> : UnityEventBase { public void AddListener(UnityAction<T0> a) { } }
}

namespace UnityEngine.EventSystems
{
    public class UIBehaviour : MonoBehaviour { }
    public class EventSystem : UIBehaviour { public static EventSystem current; public bool IsPointerOverGameObject() => false; public bool IsPointerOverGameObject(int id) => false; }
    public class StandaloneInputModule : UIBehaviour { }
}

namespace UnityEngine.UI
{
    using UnityEngine.Events;
    using UnityEngine.EventSystems;
    public struct Navigation { public enum Mode { None, Horizontal, Vertical, Automatic, Explicit } public Mode mode; }
    public struct SpriteState { public Sprite highlightedSprite, pressedSprite, selectedSprite, disabledSprite; }
    public struct ColorBlock { public Color normalColor, highlightedColor, pressedColor, disabledColor; }
    public class Graphic : UIBehaviour { public Color color; public bool raycastTarget; }
    public class Image : Graphic { public enum Type { Simple, Sliced } public Sprite sprite; public Type type; public bool preserveAspect; }
    public class Selectable : UIBehaviour
    {
        public enum Transition { None, ColorTint, SpriteSwap } public bool interactable; public Graphic targetGraphic;
        public Transition transition; public Navigation navigation; public ColorBlock colors; public SpriteState spriteState;
    }
    public class Button : Selectable { public class ButtonClickedEvent : UnityEvent { } public ButtonClickedEvent onClick; }
    public class Toggle : Selectable { public class ToggleEvent : UnityEvent<bool> { } public bool isOn; public Graphic graphic; public ToggleEvent onValueChanged; }
    public class Slider : Selectable { public enum Direction { LeftToRight } public float value, minValue, maxValue; public RectTransform fillRect; public Direction direction; }
    public class ScrollRect : UIBehaviour
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public bool horizontal, vertical; public MovementType movementType; public float scrollSensitivity; public RectTransform viewport, content;
    }
    public class RectMask2D : UIBehaviour { }
    public class GraphicRaycaster : UIBehaviour { }
    public class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize } public enum ScreenMatchMode { MatchWidthOrHeight }
        public ScaleMode uiScaleMode; public Vector2 referenceResolution; public ScreenMatchMode screenMatchMode; public float matchWidthOrHeight;
    }
    public class LayoutElement : UIBehaviour { public float preferredHeight, minHeight, preferredWidth, minWidth, flexibleWidth, flexibleHeight; public bool ignoreLayout; }
    public class HorizontalOrVerticalLayoutGroup : UIBehaviour
    {
        public RectOffset padding; public float spacing; public TextAnchor childAlignment;
        public bool childControlWidth, childControlHeight, childForceExpandWidth, childForceExpandHeight;
    }
    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class ContentSizeFitter : UIBehaviour { public enum FitMode { Unconstrained, MinSize, PreferredSize } public FitMode verticalFit; }
}

namespace TMPro
{
    using UnityEngine;
    using UnityEngine.UI;
    using UnityEngine.Events;
    public enum TextAlignmentOptions { Center, MidlineLeft, MidlineRight, TopLeft, Bottom }
    public enum FontStyles { Normal, Bold }
    public enum TextOverflowModes { Overflow, Ellipsis }
    public class TMP_FontAsset : Object { public Material material; }
    public static class TMP_Settings { public static TMP_FontAsset defaultFontAsset; }
    public static class ShaderUtilities { public static string Keyword_Outline; public static int ID_OutlineWidth, ID_OutlineColor, ID_FaceDilate; }
    public class TMP_Text : Graphic
    {
        public string text; public float fontSize, fontSizeMin, fontSizeMax; public TextAlignmentOptions alignment; public FontStyles fontStyle;
        public TextOverflowModes overflowMode; public bool enableAutoSizing; public TMP_FontAsset font; public Material fontSharedMaterial;
    }
    public class TextMeshProUGUI : TMP_Text { }
    public class TextMeshPro : TMP_Text { public int sortingOrder; }
    public class TMP_Dropdown : Selectable
    {
        public class DropdownEvent : UnityEvent<int> { }
        public int value; public DropdownEvent onValueChanged; public TMP_Text captionText, itemText; public RectTransform template;
        public void ClearOptions() { } public void AddOptions(System.Collections.Generic.List<string> o) { }
    }
    public static class TMP_DefaultControls
    {
        public struct Resources { public Sprite standard, background, inputField, knob, checkmark, dropdown, mask; }
        public static GameObject CreateDropdown(Resources r) => null;
    }
}
