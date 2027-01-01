using UnityEngine;

namespace Showdown.Game
{
    /// <summary>
    /// Piyonun eklemlerini kodla oynatır. İki tür modelle çalışır: parçaları ayrı çizgi film karakterleri (Tools/Art/characters.py;
    /// Body, Head, ArmL...) ve kemikli insansı modeller (Meshy, Mixamo). Kemiksiz tek parça
    /// modelde yalnızca zıplama ve eğilme görünür.
    /// </summary>
    public sealed class PawnBody
    {
        /// <summary>Tüm karakterler bu boya getirilir.</summary>
        public const float Height = 2.1f;

        sealed class Joint
        {
            readonly Transform _bone;
            readonly Quaternion _toParent, _fromParent, _rest;

            public Joint(Transform root, Transform bone, Quaternion adjust)
            {
                _bone = bone;
                _fromParent = Quaternion.Inverse(root.rotation) * bone.parent.rotation;
                _toParent = Quaternion.Inverse(_fromParent);
                _rest = _toParent * adjust * _fromParent * bone.localRotation;
            }

            /// <summary>Dönüş karakterin kendi eksenlerindedir: x sağ, y yukarı, z ileri.</summary>
            public void Pose(float x, float y, float z) =>
                _bone.localRotation = _toParent * Quaternion.Euler(x, y, z) * _fromParent * _rest;
        }

        public readonly Transform Root;
        readonly Transform _pivot;
        readonly Joint _body, _head, _armL, _armR, _foreL, _foreR, _legL, _legR, _shinL, _shinR;

        float _walk, _cheer, _sad, _phase, _time;
        public bool Walking, Cheering, Sad;
        public bool HasJoints => _legL != null;

        public PawnBody(string character, Transform parent)
        {
            Root = new GameObject("Beden").transform;
            Root.SetParent(parent, false);
            _pivot = new GameObject("Model").transform;
            _pivot.SetParent(Root, false);
            _time = character.Length * 1.7f;

            var custom = Art.Load<GameObject>("Characters/" + character, false);
            GameObject prefab = custom != null ? custom : Art.Load<GameObject>("Models/Pawn_" + character);
            if (prefab == null) return;
            GameObject model = Object.Instantiate(prefab);
            model.transform.SetParent(_pivot, false);

            var animator = model.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.enabled = false; // Kemikleri biz oynatıyoruz.
            }

            if (animator != null && animator.isHuman)
            {
                Transform Bone(HumanBodyBones b) => animator.GetBoneTransform(b);
                Transform upperL = Bone(HumanBodyBones.LeftUpperArm), upperR = Bone(HumanBodyBones.RightUpperArm);
                Transform lowerL = Bone(HumanBodyBones.LeftLowerArm), lowerR = Bone(HumanBodyBones.RightLowerArm);
                _body = Make(Bone(HumanBodyBones.Spine), Quaternion.identity);
                _head = Make(Bone(HumanBodyBones.Head), Quaternion.identity);
                _armL = Make(upperL, HangDown(upperL, lowerL, -1));
                _armR = Make(upperR, HangDown(upperR, lowerR, 1));
                _foreL = Make(lowerL, Quaternion.identity);
                _foreR = Make(lowerR, Quaternion.identity);
                _legL = Make(Bone(HumanBodyBones.LeftUpperLeg), Quaternion.identity);
                _legR = Make(Bone(HumanBodyBones.RightUpperLeg), Quaternion.identity);
                _shinL = Make(Bone(HumanBodyBones.LeftLowerLeg), Quaternion.identity);
                _shinR = Make(Bone(HumanBodyBones.RightLowerLeg), Quaternion.identity);
            }
            else
            {
                Transform body = Find(model.transform, "Body");
                if (body != null)
                {
                    foreach (string part in new[] { "Head", "ArmL", "ArmR" })
                    {
                        Transform t = Find(model.transform, part);
                        if (t != null) t.SetParent(body, true);
                    }
                    _body = Make(body, Quaternion.identity);
                    _head = Make(Find(model.transform, "Head"), Quaternion.identity);
                    _armL = Make(Find(model.transform, "ArmL"), Quaternion.identity);
                    _armR = Make(Find(model.transform, "ArmR"), Quaternion.identity);
                    _legL = Make(Find(model.transform, "LegL"), Quaternion.identity);
                    _legR = Make(Find(model.transform, "LegR"), Quaternion.identity);
                }
            }
            if (custom != null) Normalize(model);
        }

        Joint Make(Transform bone, Quaternion adjust) => bone != null ? new Joint(Root, bone, adjust) : null;

        /// <summary>T ya da A duruşundaki kolu aşağı sarkıtan dönüş.</summary>
        Quaternion HangDown(Transform upper, Transform lower, float side)
        {
            if (upper == null || lower == null) return Quaternion.identity;
            Vector3 now = Quaternion.Inverse(Root.rotation) * (lower.position - upper.position);
            return Quaternion.FromToRotation(now, new Vector3(side * 0.28f, -1, 0.05f));
        }

        static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        /// <summary>Dışarıdan gelen modeli ortak boya getirir, ayaklarını yere ve ortaya oturtur.</summary>
        void Normalize(GameObject model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            if (b.size.y < 1e-4f) return;
            float scale = Height / b.size.y;
            Vector3 feet = new Vector3(b.center.x, b.min.y, b.center.z) - Root.position;
            model.transform.localPosition = (model.transform.localPosition - feet) * scale;
            model.transform.localScale *= scale;
        }

        /// <summary>Her karede çağrılır. speed: yürüyüş hızı (birim/saniye).</summary>
        public void Update(float dt, float speed)
        {
            _time += dt;
            _walk = Mathf.MoveTowards(_walk, Walking ? 1 : 0, dt * 7);
            _cheer = Mathf.MoveTowards(_cheer, Cheering ? 1 : 0, dt * 5);
            _sad = Mathf.MoveTowards(_sad, Sad ? 1 : 0, dt * 3);
            _phase += dt * Mathf.Max(6, speed * 2.1f) * (Walking ? 1 : 0.5f);

            float swing = Mathf.Sin(_phase) * _walk, breath = Mathf.Sin(_time * 1.8f);
            float still = 1 - _walk, wave = Mathf.Sin(_time * 11);
            float hop = Mathf.Abs(Mathf.Sin(_time * 6.5f)) * _cheer;

            float lift = Mathf.Abs(Mathf.Cos(_phase)) * 0.07f * _walk + hop * 0.38f;
            _pivot.localPosition = new Vector3(0, lift, 0);
            _pivot.localRotation = HasJoints
                ? Quaternion.identity
                : Quaternion.Euler(4 * _walk + 14 * _sad, 0, swing * 7 + breath * 1.2f * still);

            // Pozitif x eğimi öne bakar; uzuvlarda negatif x öne savurur.
            _body?.Pose(5 * _walk + 13 * _sad + breath * 1.1f * still, swing * 7, breath * 1.4f * still * (1 - _sad));
            _head?.Pose(-3 * _walk + 13 * _sad - 12 * _cheer + breath * 1.5f * still, Mathf.Sin(_time * 0.55f) * 13 * still * (1 - _sad), 0);
            _legL?.Pose(-swing * 34 - hop * 14, 0, 0);
            _legR?.Pose(swing * 34 - hop * 14, 0, 0);
            _shinL?.Pose(Mathf.Max(0, -swing) * 46 + hop * 24, 0, 0);
            _shinR?.Pose(Mathf.Max(0, swing) * 46 + hop * 24, 0, 0);
            float armIdle = breath * 2.5f * still;
            _armL?.Pose(swing * 30 - 16 * _sad + armIdle, 0, (-148 + wave * 14) * _cheer - 3);
            _armR?.Pose(-swing * 30 - 16 * _sad + armIdle, 0, (148 + wave * 14) * _cheer + 3);
            _foreL?.Pose(-16 - 14 * _walk, 0, 0);
            _foreR?.Pose(-16 - 14 * _walk, 0, 0);
        }
    }
}
