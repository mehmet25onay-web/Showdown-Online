// UnityEngine'in oyunda kullanılan kısmının taklidi: nesneler, coroutine'ler, zaman ve kaynaklar.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace UnityEngine
{
    public class MissingReferenceException : Exception { public MissingReferenceException(string m) : base(m) { } }
    [AttributeUsage(AttributeTargets.Field)] public class SerializeField : Attribute { }
    public enum RuntimeInitializeLoadType { SubsystemRegistration }
    [AttributeUsage(AttributeTargets.Method)] public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum Space { World, Self }

    public class Object
    {
        public string name = "";
        internal bool Destroyed;
        internal void Alive() { if (Destroyed) throw new MissingReferenceException($"Silinmiş nesne kullanıldı: {GetType().Name} {name}"); }
        public static implicit operator bool(Object o) => !(o == null);
        public static bool operator ==(Object a, Object b) => (a is null || a.Destroyed) ? (b is null || b.Destroyed) : ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        public static GameObject Instantiate(GameObject source) => source.Clone();
        public static void Destroy(Object o) { if (!(o is null)) World.ToDestroy.Add(o); }
    }

    public class Component : Object
    {
        internal GameObject Owner;
        public GameObject gameObject { get { Alive(); return Owner; } }
        public Transform transform { get { Alive(); return Owner.transform; } }
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool inactive = false) where T : Component => gameObject.GetComponentsInChildren<T>(inactive);
    }

    public class Behaviour : Component { public bool enabled = true; }

    public class Transform : Component
    {
        internal readonly List<Transform> Kids = new List<Transform>();
        Transform _parent;
        Vector3 _pos, _scale = Vector3.one;
        Quaternion _rot = Quaternion.identity;
        public Transform parent => _parent;
        public Vector3 localPosition { get { Alive(); return _pos; } set { Alive(); Check(value); _pos = value; } }
        public Quaternion localRotation { get { Alive(); return _rot; } set { Alive(); Check(new Vector3(value.x, value.y, value.z)); _rot = value; } }
        public Vector3 localScale { get { Alive(); return _scale; } set { Alive(); Check(value); _scale = value; } }
        void Check(Vector3 v) { if (float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z)) throw new ArithmeticException($"{name}: geçersiz sayı {v}"); }
        public Quaternion rotation { get => _parent is null ? localRotation : _parent.rotation * localRotation; set => localRotation = _parent is null ? value : Quaternion.Inverse(_parent.rotation) * value; }
        public Vector3 position { get => _parent is null ? localPosition : _parent.TransformPoint(localPosition); set => localPosition = _parent is null ? value : _parent.InverseTransformPoint(value); }
        public Vector3 lossyScale { get { if (_parent is null) return _scale; Vector3 p = _parent.lossyScale; return new Vector3(p.x * _scale.x, p.y * _scale.y, p.z * _scale.z); } }
        public Vector3 eulerAngles => rotation.eulerAngles;
        public Vector3 forward => rotation * Vector3.forward;
        static float Inv(float s) => MathF.Abs(s) < 1e-9f ? 0 : 1 / s;
        public Vector3 TransformPoint(Vector3 p)
        {
            Alive();
            p = _pos + _rot * new Vector3(p.x * _scale.x, p.y * _scale.y, p.z * _scale.z);
            return _parent is null ? p : _parent.TransformPoint(p);
        }
        public Vector3 InverseTransformPoint(Vector3 p)
        {
            if (!(_parent is null)) p = _parent.InverseTransformPoint(p);
            p = Quaternion.Inverse(_rot) * (p - _pos);
            return new Vector3(p.x * Inv(_scale.x), p.y * Inv(_scale.y), p.z * Inv(_scale.z));
        }
        public void SetParent(Transform parent, bool worldPositionStays = true)
        {
            Alive();
            Vector3 p = position; Quaternion r = rotation; Vector3 s = lossyScale;
            _parent?.Kids.Remove(this);
            _parent = parent;
            if (!(parent is null)) { parent.Alive(); parent.Kids.Add(this); }
            if (!worldPositionStays) return;
            position = p; rotation = r;
            Vector3 ps = parent is null ? Vector3.one : parent.lossyScale;
            localScale = new Vector3(s.x * Inv(ps.x), s.y * Inv(ps.y), s.z * Inv(ps.z));
        }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; }
        public void Rotate(Vector3 euler, Space space) => rotation = Quaternion.Euler(euler.x, euler.y, euler.z) * rotation;
    }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> Parts = new List<Component>();
        internal bool Active = true;
        /// <summary>FBX parçası ise model ve parça adı (sahne dökümü için).</summary>
        internal string Model, Part;
        public Transform transform { get { Alive(); return (Transform)Parts[0]; } }
        public bool activeSelf => Active;
        public bool activeInHierarchy { get { for (Transform t = transform; !(t is null); t = t.parent) if (!t.Owner.Active) return false; return true; } }

        public GameObject(string name = "New Game Object")
        {
            this.name = name;
            Parts.Add(new Transform { Owner = this, name = name });
            World.Objects.Add(this);
        }
        public T AddComponent<T>() where T : Component, new()
        {
            Alive();
            var c = new T { Owner = this, name = name };
            Parts.Add(c);
            if (c is MonoBehaviour m) World.Register(m);
            return c;
        }
        public T GetComponent<T>() where T : Component => Parts.OfType<T>().FirstOrDefault();
        public T GetComponentInChildren<T>() where T : Component => GetComponentsInChildren<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool inactive = false) where T : Component
        {
            var list = new List<T>();
            void Walk(Transform t) { if (!inactive && !t.Owner.Active) return; list.AddRange(t.Owner.Parts.OfType<T>()); foreach (Transform k in t.Kids) Walk(k); }
            Walk(transform);
            return list.ToArray();
        }
        public void SetActive(bool active)
        {
            Alive();
            Active = active;
            if (!active) foreach (MonoBehaviour m in GetAll()) World.StopRoutines(m);
        }
        IEnumerable<MonoBehaviour> GetAll()
        {
            var list = new List<MonoBehaviour>();
            void Walk(Transform t) { list.AddRange(t.Owner.Parts.OfType<MonoBehaviour>()); foreach (Transform k in t.Kids) Walk(k); }
            Walk(transform);
            return list;
        }
        internal GameObject Clone()
        {
            var copy = new GameObject(name + "(Clone)") { Model = Model, Part = Part };
            copy.transform.localPosition = transform.localPosition;
            copy.transform.localRotation = transform.localRotation;
            copy.transform.localScale = transform.localScale;
            foreach (Transform k in transform.Kids) { GameObject c = k.Owner.Clone(); c.name = c.transform.name = k.name; c.transform.SetParent(copy.transform, false); }
            return copy;
        }
    }

    public class Coroutine { }
    public class YieldInstruction { }
    public sealed class WaitForSeconds : YieldInstruction { public readonly float Seconds; public WaitForSeconds(float s) { Seconds = s; } }

    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator routine)
        {
            if (!gameObject.activeInHierarchy) throw new InvalidOperationException($"Kapalı nesnede coroutine: {name}");
            return World.StartRoutine(this, routine);
        }
    }

    /// <summary>Taklit motorun kendisi: nesne listesi, güncelleme döngüsü ve coroutine'ler.</summary>
    public static class World
    {
        sealed class Routine : Coroutine { public MonoBehaviour Owner; public Stack<IEnumerator> Stack = new Stack<IEnumerator>(); public float Wait; public bool Done; }

        internal static readonly List<GameObject> Objects = new List<GameObject>();
        internal static readonly List<Object> ToDestroy = new List<Object>();
        static readonly List<MonoBehaviour> Fresh = new List<MonoBehaviour>(), Live = new List<MonoBehaviour>();
        static readonly List<Routine> Routines = new List<Routine>();
        internal static string PendingScene;
        public static int Frame;

        internal static void Register(MonoBehaviour m) { Call(m, "Awake"); Fresh.Add(m); }

        static object Call(MonoBehaviour m, string method)
        {
            MethodInfo info = m.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (info == null) return null;
            try { return info.Invoke(m, null); }
            catch (TargetInvocationException e) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw(); return null; }
        }

        internal static Coroutine StartRoutine(MonoBehaviour owner, IEnumerator routine)
        {
            var r = new Routine { Owner = owner };
            r.Stack.Push(routine);
            Routines.Add(r);
            Advance(r);
            return r;
        }

        internal static void StopRoutines(MonoBehaviour m) { foreach (Routine r in Routines) if (ReferenceEquals(r.Owner, m)) r.Done = true; }

        static void Advance(Routine r)
        {
            while (!r.Done)
            {
                if (r.Stack.Count == 0) { r.Done = true; return; }
                IEnumerator top = r.Stack.Peek();
                if (!top.MoveNext()) { r.Stack.Pop(); continue; }
                switch (top.Current)
                {
                    case null: return;
                    case WaitForSeconds w: r.Wait = w.Seconds; return;
                    case IEnumerator nested: r.Stack.Push(nested); continue;
                    default: throw new NotSupportedException("yield " + top.Current.GetType());
                }
            }
        }

        public static void Step(float unscaled)
        {
            Frame++;
            Time.unscaledDeltaTime = unscaled;
            Time.deltaTime = unscaled * Time.timeScale;
            Time.time += Time.deltaTime;

            foreach (MonoBehaviour m in Fresh.ToArray())
            {
                Fresh.Remove(m);
                if (m.Destroyed) continue;
                Live.Add(m);
                if (Call(m, "Start") is IEnumerator start) StartRoutine(m, start);
            }
            foreach (MonoBehaviour m in Live.ToArray()) if (!m.Destroyed && m.Owner.activeInHierarchy) Call(m, "Update");
            foreach (Routine r in Routines.ToArray())
            {
                if (r.Done) continue;
                if (r.Owner.Destroyed) { r.Done = true; continue; }
                if (r.Wait > 0 && (r.Wait -= Time.deltaTime) > 0) continue;
                if (Time.timeScale == 0 && r.Wait > 0) continue;
                Advance(r);
            }
            Routines.RemoveAll(r => r.Done);
            UIElements.UiClock.Tick(unscaled);
            foreach (MonoBehaviour m in Live.ToArray()) if (!m.Destroyed && m.Owner.activeInHierarchy) Call(m, "LateUpdate");
            Flush();
            if (PendingScene != null) Reload();
        }

        static void Flush()
        {
            foreach (Object o in ToDestroy.ToArray())
            {
                if (o is GameObject g && !g.Destroyed) Kill(g);
                else o.Destroyed = true;
            }
            ToDestroy.Clear();
            Live.RemoveAll(m => m.Destroyed);
            Objects.RemoveAll(o => o.Destroyed);
        }

        static void Kill(GameObject g)
        {
            Transform t = g.transform;
            foreach (Transform k in t.Kids.ToArray()) Kill(k.Owner);
            t.parent?.Kids.Remove(t);
            foreach (Component c in g.Parts) c.Destroyed = true;
            g.Destroyed = true;
        }

        public static Action BuildScene;
        static void Reload()
        {
            PendingScene = null;
            foreach (GameObject g in Objects.ToArray()) if (!g.Destroyed) Kill(g);
            Objects.Clear(); Live.Clear(); Fresh.Clear(); Routines.Clear(); ToDestroy.Clear();
            BuildScene();
        }
    }

    public static class Time { public static float deltaTime, unscaledDeltaTime, time, timeScale = 1; }

    public static class Random
    {
        static readonly System.Random R = new System.Random(5);
        public static float Range(float a, float b) => a + (float)R.NextDouble() * (b - a);
        public static int Range(int a, int b) => R.Next(a, b);
        public static Vector3 insideUnitSphere { get { while (true) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1) return v; } } }
        public static Vector2 insideUnitCircle { get { while (true) { var v = new Vector2(Range(-1f, 1f), Range(-1f, 1f)); if (v.x * v.x + v.y * v.y <= 1) return v; } } }
        public static Quaternion rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
    }

    public static class Debug
    {
        public static int Errors;
        public static void LogError(object o) { Errors++; Console.WriteLine("HATA " + o); }
        public static void Log(object o) => Console.WriteLine(o);
    }

    public class Texture2D : Object { public string Path; }
    public class Font : Object { }
    public class AudioClip : Object { }
    public class Mesh : Object
    {
        public Vector3[] vertices, normals; public Vector2[] uv; public int[] triangles;
        public void RecalculateBounds()
        {
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]], n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude > 1e-9f && Vector3.Dot(n, normals[triangles[i]]) <= 0) throw new Exception("Ters üçgen: " + i);
            }
        }
    }
    public static class Shader { static readonly List<string> Names = new List<string>(); public static int PropertyToID(string n) { int i = Names.IndexOf(n); if (i < 0) { i = Names.Count; Names.Add(n); } return i; } internal static string Name(int id) => Names[id]; }
    public class Material : Object
    {
        internal string Base; internal Texture2D Texture; internal Color? Color;
        internal Material() { }
        public Material(Material m) { if (m == null) throw new ArgumentNullException("Material"); Base = m.Base; Texture = m.Texture; Color = m.Color; }
        public void SetTexture(int id, Texture2D t) { Alive(); Texture = t; }
        public void SetColor(int id, Color c) { Alive(); if (Shader.Name(id) == "_BaseColor") Color = c; }
    }
    public class Renderer : Component { public Material sharedMaterial; public Rendering.ShadowCastingMode shadowCastingMode; public Bounds bounds => new Bounds(transform.position, Vector3.one); }
    public class MeshRenderer : Renderer { }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public enum HumanBodyBones { Spine, Head, LeftUpperArm, RightUpperArm, LeftLowerArm, RightLowerArm, LeftUpperLeg, RightUpperLeg, LeftLowerLeg, RightLowerLeg }
    public class Animator : Behaviour { public bool applyRootMotion, isHuman; public Transform GetBoneTransform(HumanBodyBones b) => null; }
    public class AudioSource : Behaviour { public static readonly HashSet<string> Played = new HashSet<string>(); public AudioClip clip; public bool loop, playOnAwake; public float volume; public void Play() { if (clip == null) Debug.LogError("Klip yok"); } public void PlayOneShot(AudioClip c, float v) => Played.Add(c.name); }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public class Light : Behaviour { public LightType type; public Color color; public float intensity, range, spotAngle, innerSpotAngle; public LightShadows shadows; }
    public class ReflectionProbe : Behaviour { public Rendering.ReflectionProbeMode mode; public Rendering.ReflectionProbeRefreshMode refreshMode; public Rendering.ReflectionProbeClearFlags clearFlags; public int cullingMask, resolution; public bool hdr; public Vector3 size; public float intensity; public int RenderProbe() => 0; }

    public class Camera : Behaviour
    {
        public static Camera main;
        public float fieldOfView = 55;
        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            Vector3 l = Quaternion.Inverse(transform.rotation) * (p - transform.position);
            float h = MathF.Tan(fieldOfView * Mathf.Deg2Rad / 2) * l.z, aspect = (float)Screen.width / Screen.height;
            return new Vector3(0.5f + l.x / (2 * h * aspect), 0.5f + l.y / (2 * h), l.z);
        }
        public Ray ScreenPointToRay(Vector2 s)
        {
            float h = MathF.Tan(fieldOfView * Mathf.Deg2Rad / 2), aspect = (float)Screen.width / Screen.height;
            var d = new Vector3((s.x / Screen.width * 2 - 1) * h * aspect, (s.y / Screen.height * 2 - 1) * h, 1);
            return new Ray(transform.position, transform.rotation * d);
        }
    }

    public static class Screen { public static int width = 1920, height = 1080; public static bool fullScreen = true; }
    public static class QualitySettings { public static int vSyncCount; }
    public static class Application { public static void Quit() => throw new Exception("Quit"); }
    public static class PlayerPrefs
    {
        static readonly Dictionary<string, object> D = new Dictionary<string, object>();
        public static float GetFloat(string k, float f) => D.TryGetValue(k, out object v) ? (float)v : f;
        public static void SetFloat(string k, float v) => D[k] = v;
        public static int GetInt(string k, int f) => D.TryGetValue(k, out object v) ? (int)v : f;
        public static void SetInt(string k, int v) => D[k] = v;
        public static void Save() { }
    }

    /// <summary>Dosyanın gerçekten Resources altında olup olmadığına bakar; içeriği yüklemez.</summary>
    public static class Resources
    {
        public static string Root;
        static readonly Dictionary<Type, string[]> Extensions = new Dictionary<Type, string[]>
        {
            [typeof(GameObject)] = new[] { ".fbx", ".prefab" }, [typeof(Texture2D)] = new[] { ".png" }, [typeof(AudioClip)] = new[] { ".wav", ".mp3" },
            [typeof(Font)] = new[] { ".ttf" }, [typeof(Material)] = new[] { ".mat" }, [typeof(UIElements.PanelSettings)] = new[] { ".asset" }, [typeof(UIElements.StyleSheet)] = new[] { ".uss" }, [typeof(UIElements.ThemeStyleSheet)] = new[] { ".tss" }
        };
        public static T Load<T>(string path) where T : Object
        {
            string file = Extensions[typeof(T)].Select(e => System.IO.Path.Combine(Root, path + e)).FirstOrDefault(File.Exists);
            if (file == null || !System.IO.Path.GetFileName(file).Equals(System.IO.Path.GetFileName(Exact(file)))) return null;
            string name = System.IO.Path.GetFileNameWithoutExtension(file);
            if (typeof(T) == typeof(GameObject)) return (T)(Object)Model(name);
            var asset = (T)Activator.CreateInstance(typeof(T), true);
            asset.name = name;
            if (asset is Texture2D t) t.Path = file;
            if (asset is Material m) m.Base = name;
            return asset;
        }
        static string Exact(string f) => Directory.GetFiles(System.IO.Path.GetDirectoryName(f), "*").First(x => string.Equals(x, f, StringComparison.OrdinalIgnoreCase));

        static GameObject Model(string name)
        {
            var root = new GameObject(name);
            World.Objects.Remove(root);
            if (!name.StartsWith("Pawn_")) { root.Model = root.Part = name; return root; }
            void Part(string part, float x, float y)
            {
                var p = new GameObject(part) { Model = name, Part = part };
                World.Objects.Remove(p);
                p.transform.SetParent(root.transform, false);
                p.transform.localPosition = new Vector3(x, y, 0);
            }
            Part("Body", 0, 0.55f); Part("Head", 0, 1.4f); Part("ArmL", -0.5f, 1.2f); Part("ArmR", 0.5f, 1.2f); Part("LegL", -0.2f, 0.55f); Part("LegR", 0.2f, 0.55f);
            return root;
        }
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On }
    public enum ReflectionProbeMode { Baked, Realtime, Custom }
    public enum ReflectionProbeRefreshMode { OnAwake, EveryFrame, ViaScripting }
    public enum ReflectionProbeClearFlags { Skybox, SolidColor }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { public string path; }
    public static class SceneManager
    {
        public static Scene GetActiveScene() => new Scene { path = "Assets/Showdown/Showdown.unity" };
        public static void LoadScene(string path) => World.PendingScene = path;
    }
}
