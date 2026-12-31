using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Showdown.Game
{
    /// <summary>Kodla üretilen basit şekiller: yatay dörtgen, disk, halka ve kutu.</summary>
    public static class Shapes
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => Cache.Clear();

        public static GameObject Make(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Yüzü yukarı bakan dörtgen; dokunun üstü +Z yönündedir.</summary>
        public static Mesh Quad(float width, float depth, bool faceDown = false)
        {
            return Get($"quad {width} {depth} {faceDown}", () =>
            {
                float x = width / 2, z = depth / 2, u = faceDown ? 1 : 0;
                Vector3 n = faceDown ? Vector3.down : Vector3.up;
                return Build(
                    new[] { new Vector3(-x, 0, -z), new Vector3(-x, 0, z), new Vector3(x, 0, z), new Vector3(x, 0, -z) },
                    new[] { n, n, n, n },
                    new[] { new Vector2(u, 0), new Vector2(u, 1), new Vector2(1 - u, 1), new Vector2(1 - u, 0) },
                    faceDown ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 });
            });
        }

        public static Mesh Ring(float inner, float outer, int segments = 48)
        {
            return Get($"ring {inner} {outer} {segments}", () =>
            {
                var v = new List<Vector3>();
                var n = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                for (int i = 0; i <= segments; i++)
                {
                    float a = Mathf.PI * 2 * i / segments;
                    var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    v.Add(dir * inner); v.Add(dir * outer);
                    n.Add(Vector3.up); n.Add(Vector3.up);
                    uv.Add(new Vector2((float)i / segments, 0)); uv.Add(new Vector2((float)i / segments, 1));
                    if (i == segments) break;
                    int k = i * 2;
                    t.Add(k); t.Add(k + 1); t.Add(k + 3);
                    t.Add(k); t.Add(k + 3); t.Add(k + 2);
                }
                return Build(v.ToArray(), n.ToArray(), uv.ToArray(), t.ToArray());
            });
        }

        public static Mesh Disc(float radius, int segments = 24) => Ring(0, radius, segments);

        /// <summary>Tabanı y = 0'da olan kutu.</summary>
        public static Mesh Box(float width, float height, float depth)
        {
            return Get($"box {width} {height} {depth}", () =>
            {
                var v = new List<Vector3>();
                var n = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                var half = new Vector3(width / 2, height / 2, depth / 2);
                foreach (Vector3 normal in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    Vector3 up = Mathf.Abs(normal.y) > 0.5f ? Vector3.forward : Vector3.up;
                    Vector3 right = Vector3.Cross(up, normal);
                    int k = v.Count;
                    for (int c = 0; c < 4; c++)
                    {
                        float sx = c == 0 || c == 1 ? -1 : 1, sy = c == 1 || c == 2 ? 1 : -1;
                        Vector3 p = normal + right * sx + up * sy;
                        v.Add(new Vector3(p.x * half.x, p.y * half.y + half.y, p.z * half.z));
                        n.Add(normal);
                        uv.Add(new Vector2((sx + 1) / 2, (sy + 1) / 2));
                    }
                    t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
                }
                return Build(v.ToArray(), n.ToArray(), uv.ToArray(), t.ToArray());
            });
        }

        static Mesh Get(string key, System.Func<Mesh> build)
        {
            if (Cache.TryGetValue(key, out Mesh mesh) && mesh != null) return mesh;
            mesh = build();
            mesh.name = key;
            Cache[key] = mesh;
            return mesh;
        }

        static Mesh Build(Vector3[] vertices, Vector3[] normals, Vector2[] uv, int[] triangles)
        {
            var mesh = new Mesh { vertices = vertices, normals = normals, uv = uv, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
