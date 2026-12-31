using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Showdown.Game
{
    /// <summary>Masadaki yaşayan piyon: yürür, zıplar, sevinir, üzülür.</summary>
    public sealed class PawnView : MonoBehaviour
    {
        const float TurnSpeed = 420f;

        public PawnBody Body { get; private set; }
        /// <summary>Gövdenin şu anki yönü (derece). Kamera bunun arkasına geçer.</summary>
        public float Yaw { get; private set; }
        /// <summary>Hedeflenen yön; kamera dönüşü önceden bilsin diye ayrıdır.</summary>
        public float TargetYaw { get; private set; }
        public Vector3 HeadPoint => transform.position + Vector3.up * 2.45f;

        Transform _ring;
        Material _ringMaterial;
        Color _color;
        bool _active;
        float _speed;

        public static PawnView Create(string character, Color color, Transform parent)
        {
            var pawn = new GameObject("Piyon " + character).AddComponent<PawnView>();
            pawn.transform.SetParent(parent, false);
            pawn.Body = new PawnBody(character, pawn.transform);
            pawn._color = color;
            pawn._ringMaterial = Art.NewGlow(color);
            pawn._ring = Shapes.Make("Halka", pawn.transform, Shapes.Ring(0.62f, 0.8f), pawn._ringMaterial, new Vector3(0, 0.03f, 0)).transform;
            return pawn;
        }

        public void Place(Vector3 position, float yaw)
        {
            transform.position = position;
            Yaw = TargetYaw = yaw;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        public void Face(float yaw) => TargetYaw = yaw;

        public void SetActiveTurn(bool active) => _active = active;

        void Update()
        {
            Yaw = Mathf.MoveTowardsAngle(Yaw, TargetYaw, TurnSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0, Yaw, 0);
            Body.Update(Time.deltaTime, _speed);

            float pulse = _active ? 0.75f + 0.25f * Mathf.Sin(Time.time * 5) : 0.4f;
            Color c = _color;
            c.a = pulse;
            Art.SetColor(_ringMaterial, c);
            _ring.localScale = Vector3.one * (_active ? 1.08f + 0.06f * Mathf.Sin(Time.time * 5) : 1f);
        }

        /// <summary>Noktaları sırayla yürür; her noktaya varınca reached çağrılır.</summary>
        public IEnumerator Walk(IReadOnlyList<Vector3> points, float speed, Action<int> reached = null)
        {
            _speed = speed;
            Body.Walking = true;
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 target = points[i];
                Vector3 flat = target - transform.position;
                flat.y = 0;
                if (flat.sqrMagnitude > 0.01f) TargetYaw = BoardLayout.YawOf(flat);
                while ((transform.position - target).sqrMagnitude > 1e-4f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
                    yield return null;
                }
                reached?.Invoke(i);
            }
            Body.Walking = false;
        }

        public IEnumerator Jump(Vector3 target, float yaw, float height = 2.2f, float seconds = 0.7f)
        {
            Vector3 from = transform.position;
            TargetYaw = yaw;
            yield return Tween.Run(seconds, t => transform.position = Tween.Arc(from, target, height, t));
        }

        /// <summary>Yıkılıp masadan kaybolur.</summary>
        public IEnumerator Fall()
        {
            Body.Sad = true;
            yield return new WaitForSeconds(0.7f);
            Vector3 from = transform.position;
            yield return Tween.Run(0.5f, t => Body.Root.localRotation = Quaternion.Euler(-88 * t * t, 0, 0));
            yield return new WaitForSeconds(0.6f);
            yield return Tween.Run(0.8f, t =>
            {
                transform.position = from + Vector3.down * (1.2f * t);
                transform.localScale = Vector3.one * (1 - t * t);
            });
            gameObject.SetActive(false);
        }
    }
}
