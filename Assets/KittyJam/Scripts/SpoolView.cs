using UnityEngine;

namespace KittyJam
{
    public sealed class SpoolView : MonoBehaviour
    {
        public const float DisappearDuration = 0.41666666f;

        private const float HeadRisePerRing = 0.25f;
        private const int HeadRiseLimit = 5;
        private const int LightRingOffset = 4;
        private const float CoveredRingLight = 0.75f;

        private const string ThreadKey = "Thread";
        private const string IndexKey = "Index";
        private const string DisappearKey = "Disappear";
        private static readonly Vector3 _threadAnchor = new Vector3(-0.5f, 0f, 0.5f);

        [SerializeField] private Animator _animator;
        [SerializeField] private Transform _head;
        [SerializeField] private Renderer _headRenderer;
        [SerializeField] private SpoolRing[] _rings;

        private Transform[] _bones;
        private Vector3[] _restPositions;
        private Quaternion[] _restRotations;
        private Vector3[] _restScales;
        private Vector3 _headOrigin;
        private KittyMaterial _headMaterial;
        private int _visibleRings;
        private bool _initialized;
        private bool _disappearing;

        public Vector3 ThreadPosition => _visibleRings > 0
            ? _rings[_visibleRings - 1].transform.TransformPoint(_threadAnchor)
            : transform.position;

        public void Bind(Animator animator, Transform head, Renderer headRenderer, SpoolRing[] rings)
        {
            _animator = animator;
            _head = head;
            _headRenderer = headRenderer;
            _rings = rings;
        }

        public void RestorePose()
        {
            if (_bones == null)
            {
                RememberPose();
                return;
            }

            for (var i = 0; i < _bones.Length; i++)
            {
                _bones[i].localPosition = _restPositions[i];
                _bones[i].localRotation = _restRotations[i];
                _bones[i].localScale = _restScales[i];
            }
        }

        public void Begin(int color)
        {
            if (!_initialized)
            {
                _initialized = true;
                _headOrigin = _head.localPosition;
            }

            _disappearing = false;
            _visibleRings = 0;
            _headMaterial = _headMaterial ?? new KittyMaterial(_headRenderer);
            _headMaterial.SetColor(color);
            for (var i = 0; i < _rings.Length; i++)
            {
                _rings[i].SetVisible(false);
                _rings[i].SetColor(color);
                _rings[i].SetLight(1f);
            }

            _head.localPosition = _headOrigin;
            _animator.ResetTrigger(ThreadKey);
            _animator.Rebind();
            _animator.SetInteger(IndexKey, 0);
            _animator.Update(0f);
        }

        public void SetRings(int count)
        {
            if (_disappearing || count == _visibleRings)
            {
                return;
            }

            _animator.SetInteger(IndexKey, count);
            _animator.SetTrigger(ThreadKey);
            _visibleRings = count;
            for (var i = 0; i < _rings.Length; i++)
            {
                _rings[i].SetVisible(i < count);
                var covered = i >= HeadRiseLimit - LightRingOffset && i < count - LightRingOffset;
                _rings[i].SetLight(covered ? CoveredRingLight : 1f);
            }

            _head.localPosition = _headOrigin + Vector3.up * (Mathf.Min(count, HeadRiseLimit) * HeadRisePerRing);
        }

        public void Disappear()
        {
            _disappearing = true;
            for (var i = 0; i < _rings.Length; i++)
            {
                _rings[i].SetLight(1f);
            }

            _animator.ResetTrigger(ThreadKey);
            _animator.Play(DisappearKey, 0, 0f);
        }

        private void RememberPose()
        {
            _bones = _animator.GetComponentsInChildren<Transform>(true);
            _restPositions = new Vector3[_bones.Length];
            _restRotations = new Quaternion[_bones.Length];
            _restScales = new Vector3[_bones.Length];
            for (var i = 0; i < _bones.Length; i++)
            {
                _restPositions[i] = _bones[i].localPosition;
                _restRotations[i] = _bones[i].localRotation;
                _restScales[i] = _bones[i].localScale;
            }
        }
    }
}
