// Unity'nin değer tiplerinin oyunda kullanılan kısmı (aynı sol elli eksenler ve Euler sırası).
using System;

namespace UnityEngine
{
    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator *(Vector2 a, float s) => new Vector2(a.x * s, a.y * s);
        public static bool operator ==(Vector2 a, Vector2 b) => MathF.Abs(a.x - b.x) + MathF.Abs(a.y - b.y) < 1e-5f;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public bool Equals(Vector2 o) => this == o;
    }

    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 left => new Vector3(-1, 0, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this * (1 / m) : zero; } }
        public void Normalize() => this = normalized;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float s) => new Vector3(a.x * s, a.y * s, a.z * s);
        public static Vector3 operator *(float s, Vector3 a) => a * s;
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public bool Equals(Vector3 o) => this == o;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) { Vector3 v = b - a; float m = v.magnitude; return m <= d || m < 1e-7f ? b : a + v * (d / m); }
        public static Vector3 SmoothDamp(Vector3 c, Vector3 t, ref Vector3 v, float time, float max, float dt) =>
            new Vector3(Mathf.SmoothDamp(c.x, t.x, ref v.x, time, max, dt), Mathf.SmoothDamp(c.y, t.y, ref v.y, time, max, dt), Mathf.SmoothDamp(c.z, t.z, ref v.z, time, max, dt));
        public override string ToString() => $"({x:0.00}, {y:0.00}, {z:0.00})";
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion AngleAxis(float degrees, Vector3 axis)
        {
            axis = axis.normalized;
            float h = degrees * Mathf.Deg2Rad / 2, s = MathF.Sin(h);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(h));
        }
        // Unity: önce z, sonra x, sonra y ekseni.
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            a = a.normalized; b = b.normalized;
            float d = Vector3.Dot(a, b);
            if (d > 0.99999f) return identity;
            if (d < -0.99999f) return AngleAxis(180, MathF.Abs(a.x) < 0.9f ? Vector3.Cross(a, Vector3.right) : Vector3.Cross(a, Vector3.up));
            return AngleAxis(MathF.Acos(d) * Mathf.Rad2Deg, Vector3.Cross(a, b));
        }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            return u * (2 * Vector3.Dot(u, v)) + v * (q.w * q.w - Vector3.Dot(u, u)) + Vector3.Cross(u, v) * (2 * q.w);
        }
        public Vector3 eulerAngles
        {
            get
            {
                Vector3 f = this * Vector3.forward;
                return new Vector3(MathF.Asin(Mathf.Clamp(-f.y, -1, 1)) * Mathf.Rad2Deg, MathF.Atan2(f.x, f.z) * Mathf.Rad2Deg, 0);
            }
        }
    }

    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180, Rad2Deg = 180 / PI, Infinity = float.PositiveInfinity;
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Abs(float a) => MathF.Abs(a);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        public static float Repeat(float t, float l) => t - MathF.Floor(t / l) * l;
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360); return d > 180 ? d - 360 : d; }
        public static float MoveTowardsAngle(float a, float b, float d) { float x = DeltaAngle(a, b); return -d < x && x < d ? b : MoveTowards(a, a + x, d); }
        public static float SmoothDampAngle(float c, float t, ref float v, float time, float max, float dt) => SmoothDamp(c, c + DeltaAngle(c, t), ref v, time, max, dt);
        public static float SmoothDamp(float current, float target, ref float velocity, float time, float max, float dt)
        {
            time = Max(0.0001f, time);
            float omega = 2 / time, x = omega * dt, exp = 1 / (1 + x + 0.48f * x * x + 0.235f * x * x * x);
            float change = current - target, temp = (velocity + omega * change) * dt;
            velocity = (velocity - omega * temp) * exp;
            float result = target + (change + temp) * exp;
            if (target - current > 0 == result > target) { result = target; velocity = (result - target) / dt; }
            return result;
        }
    }

    public struct Color : IEquatable<Color>
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1);
        static float Lin(float c) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        public Color linear => new Color(Lin(r), Lin(g), Lin(b), a);
        public static Color operator *(Color c, float s) => new Color(c.r * s, c.g * s, c.b * s, c.a * s);
        public bool Equals(Color o) => r == o.r && g == o.g && b == o.b && a == o.a;
        public override int GetHashCode() => HashCode.Combine(r, g, b, a);
        public override bool Equals(object o) => o is Color c && Equals(c);
    }

    public struct Ray
    {
        public Vector3 origin, direction;
        public Ray(Vector3 o, Vector3 d) { origin = o; direction = d.normalized; }
        public Vector3 GetPoint(float t) => origin + direction * t;
    }

    public struct Bounds
    {
        public Vector3 center, extents;
        public Bounds(Vector3 c, Vector3 size) { center = c; extents = size * 0.5f; }
        public Vector3 size => extents * 2;
        public Vector3 min => center - extents;
        public Vector3 max => center + extents;
        public void Expand(float a) => extents += new Vector3(a, a, a) * 0.5f;
        public bool Contains(Vector3 p) => MathF.Abs(p.x - center.x) <= extents.x && MathF.Abs(p.y - center.y) <= extents.y && MathF.Abs(p.z - center.z) <= extents.z;
        public void Encapsulate(Bounds b)
        {
            Vector3 lo = new Vector3(MathF.Min(min.x, b.min.x), MathF.Min(min.y, b.min.y), MathF.Min(min.z, b.min.z));
            Vector3 hi = new Vector3(MathF.Max(max.x, b.max.x), MathF.Max(max.y, b.max.y), MathF.Max(max.z, b.max.z));
            center = (lo + hi) * 0.5f; extents = (hi - lo) * 0.5f;
        }
        public bool IntersectRay(Ray r, out float distance)
        {
            float t0 = float.NegativeInfinity, t1 = float.PositiveInfinity;
            void Axis(float o, float d, float lo, float hi)
            {
                float a = (lo - o) / d, b = (hi - o) / d;
                t0 = MathF.Max(t0, MathF.Min(a, b)); t1 = MathF.Min(t1, MathF.Max(a, b));
            }
            Axis(r.origin.x, r.direction.x, min.x, max.x); Axis(r.origin.y, r.direction.y, min.y, max.y); Axis(r.origin.z, r.direction.z, min.z, max.z);
            distance = t0;
            return t1 >= MathF.Max(t0, 0);
        }
    }
}
