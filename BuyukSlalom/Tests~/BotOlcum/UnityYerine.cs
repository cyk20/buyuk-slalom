// Bot ölçümünü Unity açmadan koşturmak için, oyun kodunun kullandığı UnityEngine/UnityEditor parçalarının küçük karşılıkları.
// Zemin: çarpışma örgüsündeki gibi 2 m aralıklı satırlar, aralarda düz. Unity'deki ölçümle farkı 24 ölçümde en çok 0,03 s.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => (float)Math.Sqrt(x * x + y * y);
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : default; } }
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float s) => new Vector2(a.x * s, a.y * s);
        public static Vector2 operator *(float s, Vector2 a) => a * s;
        public static Vector2 operator /(Vector2 a, float s) => new Vector2(a.x / s, a.y / s);
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default; public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 right => new Vector3(1, 0, 0);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => (float)Math.Sqrt(x * x + y * y + z * z);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : default; } }
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n)
        {
            float s = Dot(n, n); if (s < 1.17549435E-38f) return v;
            float d = Dot(v, n);
            return new Vector3(v.x - n.x * d / s, v.y - n.y * d / s, v.z - n.z * d / s);
        }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) => Lerp(a, b, t);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float s) => new Vector3(a.x * s, a.y * s, a.z * s);
        public static Vector3 operator *(float s, Vector3 a) => a * s;
        public static Vector3 operator /(Vector3 a, float s) => new Vector3(a.x / s, a.y / s, a.z / s);
    }
    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity => new Quaternion { w = 1 };
        public static Quaternion AngleAxis(float deg, Vector3 axis)
        {
            axis = axis.normalized; float r = deg * Mathf.Deg2Rad * 0.5f, s = (float)Math.Sin(r);
            return new Quaternion { x = axis.x * s, y = axis.y * s, z = axis.z * s, w = (float)Math.Cos(r) };
        }
        public static Quaternion LookRotation(Vector3 f, Vector3 u) => identity;
        public static Quaternion Euler(float x, float y, float z) => identity;
        public static Vector3 operator *(Quaternion q, Vector3 p)
        {
            float nx = q.x * 2f, ny = q.y * 2f, nz = q.z * 2f;
            float xx = q.x * nx, yy = q.y * ny, zz = q.z * nz, xy = q.x * ny, xz = q.x * nz, yz = q.y * nz, wx = q.w * nx, wy = q.w * ny, wz = q.w * nz;
            return new Vector3((1f - (yy + zz)) * p.x + (xy - wz) * p.y + (xz + wy) * p.z,
                (xy + wz) * p.x + (1f - (xx + zz)) * p.y + (yz - wx) * p.z,
                (xz - wy) * p.x + (yz + wx) * p.y + (1f - (xx + yy)) * p.z);
        }
    }
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180f, Rad2Deg = 57.29578f, Infinity = float.PositiveInfinity;
        public static float Abs(float a) => Math.Abs(a); public static float Max(float a, float b) => a > b ? a : b; public static float Min(float a, float b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b; public static int Min(int a, int b) => a < b ? a : b;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => a != b ? Clamp01((v - a) / (b - a)) : 0f;
        public static float Sin(float a) => (float)Math.Sin(a); public static float Cos(float a) => (float)Math.Cos(a); public static float Tan(float a) => (float)Math.Tan(a);
        public static float Atan2(float a, float b) => (float)Math.Atan2(a, b); public static float Sqrt(float a) => (float)Math.Sqrt(a); public static float Exp(float a) => (float)Math.Exp(a);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b); public static float Sign(float a) => a >= 0f ? 1f : -1f;
        public static float Round(float a) => (float)Math.Round(a); public static float Floor(float a) => (float)Math.Floor(a);
        public static int RoundToInt(float a) => (int)Math.Round(a); public static int FloorToInt(float a) => (int)Math.Floor(a); public static int CeilToInt(float a) => (int)Math.Ceiling(a);
        public static float Repeat(float t, float l) => Clamp(t - (float)Math.Floor(t / l) * l, 0f, l);
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d;
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(1E-06f * Max(Abs(a), Abs(b)), 1e-44f);
    }
    public class Object
    {
        public string name; public HideFlags hideFlags;
        public static void DestroyImmediate(Object o) { }
        public static T[] FindObjectsByType<T>() => new T[0];
        public static T FindAnyObjectByType<T>() where T : class => null;
        public static implicit operator bool(Object o) => !(o is null);
    }
    [Flags] public enum HideFlags { None = 0, HideAndDontSave = 61 }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : new() => new T(); }
    public class Transform : Object { public Vector3 position; public Quaternion rotation, localRotation; public Vector3 localScale; }
    public class Component : Object { public GameObject gameObject; public Transform transform => gameObject.transform; }
    public class MonoBehaviour : Component
    {
        static class Empty<T> { public static readonly T[] A = new T[0]; }
        public T[] GetComponentsInChildren<T>() => Empty<T>.A;
    }
    public class TrailRenderer : Component { public void Clear() { } }
    public class GameObject : Object
    {
        public readonly Transform transform = new Transform();
        public GameObject(string n = "") { name = n; }
        public T AddComponent<T>() where T : Component, new() => new T { gameObject = this };
    }
    public struct RaycastHit { public Vector3 point, normal; }
    public enum QueryTriggerInteraction { Ignore }
    public struct LayerMask { public int value; public static implicit operator LayerMask(int v) => new LayerMask { value = v }; public static implicit operator int(LayerMask m) => m.value; }
    /// Zemin: çarpışma örgüsü satırları 2 m arayla (ZStart = -100), satır arası düz. Pist içinde bank yok.
    public class Ground
    {
        const int Z0 = -100; const float Dz = 2f;
        readonly float[] h; readonly Vector3[] n;
        public Ground(Func<float, float> height, float zEnd)
        {
            int rows = Mathf.CeilToInt((zEnd + 100f) / Dz) + 1; h = new float[rows]; n = new Vector3[rows];
            for (int i = 0; i < rows; i++) h[i] = height(Z0 + i * Dz);
            for (int i = 0; i < rows - 1; i++) n[i] = new Vector3(0f, Dz, -(h[i + 1] - h[i])).normalized;
        }
        public bool Hit(Vector3 o, out RaycastHit r)
        {
            r = default; float f = (o.z - Z0) / Dz; int i = (int)f; if (f < 0 || i >= h.Length - 1) return false;
            r.point = new Vector3(o.x, h[i] + (h[i + 1] - h[i]) * (f - i), o.z); r.normal = n[i]; return true;
        }
    }
    public static class Physics
    {
        [ThreadStatic] public static Ground ground;
        public static Vector3 gravity = new Vector3(0f, -9.81f, 0f);
        public static void SyncTransforms() { }
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit h, float dist, int mask, QueryTriggerInteraction q) => ground.Hit(o, out h);
    }
    public static class Time { public static float deltaTime = 0f; }
    public static class PlayerPrefs { public static int GetInt(string k, int d) => d; public static void SetInt(string k, int v) { } public static void Save() { } }
    public static class Debug { public static void Log(object o) => Console.WriteLine(o); public static void LogWarning(object o) => Console.WriteLine(o); }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public class ContextMenuAttribute : Attribute { public ContextMenuAttribute(string s) { } }
    public class CreateAssetMenuAttribute : Attribute { public string menuName, fileName; }
}
namespace UnityEngine.InputSystem
{
    public class Btn { public bool isPressed; public float ReadValue() => 0f; }
    public class Stick { public UnityEngine.Vector2 ReadValue() => default; }
    public class Keyboard { public static Keyboard current; public Btn leftArrowKey, rightArrowKey, upArrowKey, downArrowKey, aKey, dKey, wKey, sKey; }
    public class Gamepad { public static Gamepad current; public Stick leftStick; public Btn rightTrigger, leftTrigger, buttonSouth; }
}
namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)] public class MenuItem : Attribute { public MenuItem(string s) { } }
    public static class EditorUtility
    {
        public static bool DisplayDialog(string a, string b, string c, string d = "") => false;
        public static bool DisplayCancelableProgressBar(string a, string b, float p) => false;
        public static void ClearProgressBar() { } public static void SetDirty(UnityEngine.Object o) { }
        public static void CopySerialized(object from, object to)
        {
            foreach (var f in from.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (f.Name != "gameObject" && f.Name != "name") f.SetValue(to, f.GetValue(from));
        }
    }
    public static class Undo { public static void RecordObject(UnityEngine.Object o, string s) { } }
    public static class AssetDatabase { public static void SaveAssets() { } }
}
namespace BuyukSlalom
{
    public class RaceManager : UnityEngine.MonoBehaviour { public TrackLayout track; public SkierController skier; }
}
