using System.Collections.Generic;
using UnityEngine;

namespace KittyJam
{
    public sealed class Kitten : MonoBehaviour
    {
        private const float VisualScale = 0.7f;
        private const float JumpCameraOffset = 30f;
        private const float MovingYaw = 180f;
        private const int IdleCount = 5;
        private const float TapDuration = 0.2f;
        private const float TapStrength = 0.1f;

        private const string ActiveKey = "On_Active";
        private const string MovingKey = "Is_Move";
        private const string IdleKey = "Idle";
        private const string NewIdleKey = "New Idle";
        private const string RefuseKey = "Refuse";
        private const string JumpKey = "Jump";

        [SerializeField] private GameObject _closed;
        [SerializeField] private GameObject _open;
        [SerializeField] private Transform _closedRoot;
        [SerializeField] private Animator _animator;
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private Renderer[] _colored;
        [SerializeField] private ParticleSystem[] _coloredParticles;
        [SerializeField] private GameObject _trail;
        [SerializeField] private TrailRenderer _trailRenderer;
        [SerializeField] private ParticleSystem _refusalVfx;
        [SerializeField] private float _jumpDuration = 0.3888889f;

        private readonly List<Vector3> _way = new List<Vector3>();
        private Vector3 _baseEuler;
        private Vector3 _closedScale;
        private Vector3 _position;
        private Vector3 _direction = Vector3.forward;
        private Vector3 _jumpStart;
        private Vector3 _jumpEnd;
        private Vector3 _towardCamera;
        private float _tapElapsed = TapDuration;
        private float _idleRemaining;
        private float _jumpProgress;
        private float _speed;
        private State _state;

        private enum State
        {
            Closed,
            Open,
            Running,
            Jumping,
            Gone,
        }

        public int Color { get; private set; }
        public bool IsOpen => _state == State.Open;
        public bool IsClosed => _state == State.Closed;
        public bool IsGone => _state == State.Gone;
        public bool HasLeft => _state >= State.Running;
        public Vector3 Position => _position;

        public void Bind(GameObject closed, GameObject open, Transform closedRoot, Animator animator, Transform visualRoot, Renderer[] colored,
            ParticleSystem[] coloredParticles, GameObject trail, TrailRenderer trailRenderer, ParticleSystem refusalVfx, float jumpDuration)
        {
            _closed = closed;
            _open = open;
            _closedRoot = closedRoot;
            _animator = animator;
            _visualRoot = visualRoot;
            _colored = colored;
            _coloredParticles = coloredParticles;
            _trail = trail;
            _trailRenderer = trailRenderer;
            _refusalVfx = refusalVfx;
            _jumpDuration = jumpDuration;
        }

        public void Begin(int color, Color trailColor, Vector3 position, float cellSize)
        {
            Color = color;
            _position = position;
            transform.position = position;
            _visualRoot.localScale = Vector3.one * (cellSize * VisualScale);
            _baseEuler = _animator.transform.localEulerAngles;
            _closedScale = _closedRoot.localScale;
            _closed.SetActive(true);
            _open.SetActive(false);
            _trail.SetActive(false);
            for (var i = 0; i < _colored.Length; i++)
            {
                new KittyMaterial(_colored[i]).SetColor(color);
            }

            _trailRenderer.material.SetFloat(KittyMaterial.ColorId, color);
            for (var i = 0; i < _coloredParticles.Length; i++)
            {
                var main = _coloredParticles[i].main;
                main.startColor = trailColor;
            }
        }

        public void Open()
        {
            if (_state != State.Closed)
            {
                return;
            }

            _state = State.Open;
            _closed.SetActive(false);
            _open.SetActive(true);
            _animator.Rebind();
            _animator.Play(IdleKey, 0, 0f);
            _animator.Update(0f);
            _animator.SetTrigger(ActiveKey);
            ScheduleIdle();
        }

        public void PlayClosedTap()
        {
            _tapElapsed = 0f;
        }

        public void PlayRefusal()
        {
            _animator.ResetTrigger(NewIdleKey);
            _animator.SetTrigger(RefuseKey);
            ScheduleIdle();
            _refusalVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _refusalVfx.Play(true);
        }

        public void Run(List<Vector3> way, Vector3 slotPoint, Vector3 towardCamera, float speed)
        {
            _way.Clear();
            _way.AddRange(way);
            _jumpEnd = slotPoint;
            _towardCamera = towardCamera;
            _speed = speed;
            _state = State.Running;
            _refusalVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _animator.ResetTrigger(ActiveKey);
            _animator.ResetTrigger(NewIdleKey);
            _animator.ResetTrigger(RefuseKey);
            _animator.SetBool(MovingKey, true);
            _trail.SetActive(true);
        }

        private void Update()
        {
            switch (_state)
            {
                case State.Closed:
                    UpdateTap();
                    break;
                case State.Open:
                    UpdateIdle();
                    break;
                case State.Running:
                    UpdateRun();
                    break;
                case State.Jumping:
                    UpdateJump();
                    break;
            }
        }

        private void UpdateTap()
        {
            if (_tapElapsed >= TapDuration)
            {
                return;
            }

            _tapElapsed = Mathf.Min(TapDuration, _tapElapsed + Time.deltaTime);
            var progress = _tapElapsed / TapDuration;
            var xz = Curves.LockedTapXz.Evaluate(progress) * TapStrength;
            var y = Curves.LockedTapY.Evaluate(progress) * TapStrength;
            _closedRoot.localScale = _closedScale + new Vector3(xz, y, xz);
        }

        private void UpdateIdle()
        {
            _idleRemaining -= Time.deltaTime;
            if (_idleRemaining > 0f || _animator.IsInTransition(0) || !_animator.GetCurrentAnimatorStateInfo(0).IsName(IdleKey))
            {
                return;
            }

            _animator.SetInteger(IdleKey, Random.Range(0, IdleCount));
            _animator.SetTrigger(NewIdleKey);
            ScheduleIdle();
        }

        private void UpdateRun()
        {
            var step = _speed * Time.deltaTime;
            while (step > 0f && _way.Count > 0)
            {
                var toPoint = _way[0] - _position;
                var distance = toPoint.magnitude;
                if (distance > 0.0001f)
                {
                    _direction = toPoint / distance;
                }

                if (distance > step)
                {
                    _position += _direction * step;
                    step = 0f;
                    continue;
                }

                _position = _way[0];
                _way.RemoveAt(0);
                step -= distance;
            }

            if (_way.Count == 0)
            {
                BeginJump();
                return;
            }

            ApplyPose(Vector3.zero);
        }

        private void BeginJump()
        {
            _state = State.Jumping;
            _jumpStart = _position;
            _jumpProgress = 0f;
            _direction = (_jumpEnd - _jumpStart).normalized;
            _animator.SetBool(MovingKey, false);
            _animator.Play(JumpKey, 0, 0f);
            ShiftTrail(_towardCamera * JumpCameraOffset);
            UpdateJump();
        }

        private void UpdateJump()
        {
            _jumpProgress = Mathf.Min(1f, _jumpProgress + Time.deltaTime / _jumpDuration);
            _position = Vector3.Lerp(_jumpStart, _jumpEnd, _jumpProgress);
            ApplyPose(_towardCamera * JumpCameraOffset);
            if (_jumpProgress < 1f)
            {
                return;
            }

            _state = State.Gone;
            gameObject.SetActive(false);
        }

        private void ApplyPose(Vector3 offset)
        {
            transform.position = _position + offset;
            var flat = new Vector3(_direction.x, 0f, _direction.z);
            var yaw = flat.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(flat).eulerAngles.y : 0f;
            _animator.transform.localRotation = Quaternion.Euler(_baseEuler.x, _baseEuler.y + yaw + MovingYaw, _baseEuler.z);
        }

        private void ShiftTrail(Vector3 offset)
        {
            for (var i = 0; i < _trailRenderer.positionCount; i++)
            {
                _trailRenderer.SetPosition(i, _trailRenderer.GetPosition(i) + offset);
            }
        }

        private void ScheduleIdle()
        {
            _idleRemaining = Random.Range(10f, 15f);
        }
    }
}
