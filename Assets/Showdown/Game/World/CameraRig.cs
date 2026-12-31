using System.Collections.Generic;
using UnityEngine;

namespace Showdown.Game
{
    /// <summary>
    /// Üçüncü şahıs kamera. Piyonun arkasından gelir; oyuncu sağ tuşla (ya da oyun kolunun sağ
    /// çubuğuyla) çevresinde döndürür, tekerlekle yaklaşır. Showdown'da masanın ortasına bakar.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        const float DefaultPitch = 19f, MinPitch = 4f, MaxPitch = 70f, MinZoom = 0.55f, MaxZoom = 2.6f;

        public Camera Camera { get; private set; }
        public float Sensitivity = 1f;

        readonly List<Bounds> _obstacles = new List<Bounds>();
        PawnView _pawn;
        Vector3 _center, _focus, _focusVelocity;
        float _distance = 6.4f, _currentDistance = 6.4f, _pitch = DefaultPitch, _baseYaw, _yaw, _yawVelocity, _spin;
        float _userYaw, _userPitch, _zoom = 1f, _sinceLook = 99f, _shake, _safe = 1f;
        bool _facePawn;

        void Awake()
        {
            Camera = GetComponent<Camera>();
        }

        /// <summary>Kameranın içine girmemesi gereken kutular (binalar).</summary>
        public void SetObstacles(IEnumerable<Bounds> bounds)
        {
            _obstacles.Clear();
            _obstacles.AddRange(bounds);
        }

        /// <summary>Piyonu arkasından takip eder. fromFront: yüzünü göster (hapis ve zafer sahnesi).</summary>
        public void Follow(PawnView pawn, bool fromFront = false, float distance = 6.4f)
        {
            if (_pawn != pawn || _facePawn != fromFront) _userYaw = _userPitch = 0;
            _pawn = pawn;
            _facePawn = fromFront;
            _distance = distance;
            _pitch = DefaultPitch;
            _spin = 0;
        }

        /// <summary>Bir noktanın çevresinde bakar; spin derece/saniye ile kendi kendine döner.</summary>
        public void Orbit(Vector3 center, float distance, float pitch, float yaw, float spin = 0)
        {
            _pawn = null;
            _center = center;
            _distance = distance;
            _pitch = pitch;
            _baseYaw = yaw;
            _spin = spin;
            _userYaw = _userPitch = 0;
        }

        public void Snap()
        {
            _focus = TargetFocus();
            _yaw = TargetYaw();
            _currentDistance = _distance * _zoom;
            _focusVelocity = Vector3.zero;
            _yawVelocity = 0;
        }

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        Vector3 TargetFocus() => _pawn != null ? _pawn.transform.position + Vector3.up * 1.75f : _center;

        float TargetYaw()
        {
            if (_pawn == null) return _baseYaw + _userYaw;
            // Hafif iç açı: sağdaki binalar ve ortadaki masa birlikte görünür.
            return _pawn.TargetYaw + (_facePawn ? 180 : 0) + 7 + _userYaw;
        }

        /// <summary>GameRoot her karede, piyonlar hareket ettikten sonra çağırır.</summary>
        public void Tick(bool acceptInput)
        {
            // Duraklatma ve bot hızlandırma kamerayı etkilemesin.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (dt <= 0) return;
            _sinceLook += dt;
            if (acceptInput)
            {
                Vector2 look = Controls.Look * Sensitivity;
                if (look != Vector2.zero)
                {
                    _userYaw += look.x;
                    _userPitch = Mathf.Clamp(_userPitch - look.y, MinPitch - _pitch, MaxPitch - _pitch);
                    _sinceLook = 0;
                }
                _zoom = Mathf.Clamp(_zoom * Mathf.Exp(-Controls.Zoom * 0.12f), MinZoom, MaxZoom);
            }
            // Piyon yürürken bırakılan kamera yavaşça arkaya döner.
            if (_pawn != null && _pawn.Body.Walking && _sinceLook > 1.6f)
            {
                _userYaw = Mathf.DeltaAngle(0, _userYaw) * Mathf.Exp(-2.2f * dt);
                _userPitch *= Mathf.Exp(-2.2f * dt);
            }
            _baseYaw += _spin * dt;

            _focus = Vector3.SmoothDamp(_focus, TargetFocus(), ref _focusVelocity, _pawn != null ? 0.16f : 0.45f, Mathf.Infinity, dt);
            _yaw = Mathf.SmoothDampAngle(_yaw, TargetYaw(), ref _yawVelocity, _sinceLook < 0.3f ? 0.05f : 0.42f, Mathf.Infinity, dt);
            _currentDistance = Mathf.Lerp(_currentDistance, _distance * _zoom, 1 - Mathf.Exp(-4 * dt));

            Quaternion rotation = Quaternion.Euler(Mathf.Clamp(_pitch + _userPitch, MinPitch, MaxPitch), _yaw, 0);
            Vector3 back = rotation * Vector3.back;
            float clear = ClearDistance(_focus, back, _currentDistance);
            _safe = clear < _currentDistance * _safe ? clear / _currentDistance : Mathf.MoveTowards(_safe, clear / _currentDistance, dt * 0.9f);
            Vector3 position = _focus + back * (_currentDistance * _safe);

            if (_shake > 0.001f)
            {
                position += Random.insideUnitSphere * (_shake * 0.12f);
                _shake = Mathf.MoveTowards(_shake, 0, dt * 1.6f);
            }
            transform.SetPositionAndRotation(position, rotation);
        }

        float ClearDistance(Vector3 from, Vector3 direction, float distance)
        {
            var ray = new Ray(from, direction);
            float best = distance;
            foreach (Bounds b in _obstacles)
            {
                Bounds grown = b;
                grown.Expand(0.7f);
                if (grown.Contains(from)) continue;
                if (grown.IntersectRay(ray, out float hit) && hit < best) best = hit;
            }
            return Mathf.Max(1.6f, best);
        }
    }
}
