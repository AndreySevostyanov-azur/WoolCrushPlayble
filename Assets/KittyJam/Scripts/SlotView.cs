using TMPro;
using UnityEngine;

namespace KittyJam
{
    public sealed class SlotView : MonoBehaviour
    {
        private const float CounterAppearDuration = 0.35f;
        private const float CounterFadeDuration = 0.035f;
        private const float CounterBounceDuration = 0.3f;

        [SerializeField] private RectTransform _rect;
        [SerializeField] private GameObject _spoolRoot;
        [SerializeField] private SpoolView _spool;
        [SerializeField] private TMP_Text _counter;
        [SerializeField] private ParticleSystem _initVfx;
        [SerializeField] private ParticleSystem _completeVfx;
        [SerializeField] private ParticleSystem _threadVfx;
        [SerializeField] private RopeStrip _rope;

        private int _capacity;
        private int _wound;
        private float _appearElapsed;
        private float _bounceElapsed = CounterBounceDuration;
        private float _fadeElapsed;
        private bool _leaving;

        public bool IsReserved { get; private set; }
        public bool IsOccupied { get; private set; }
        public int Color { get; private set; }
        public int Remaining => _capacity - _wound;
        public ScarfRow Target { get; private set; }
        public bool IsFree => !IsReserved && !IsOccupied;
        public Vector3 WorldCenter => _rect.TransformPoint(_rect.rect.center);

        public void Bind(RectTransform rect, GameObject spoolRoot, SpoolView spool, TMP_Text counter,
            ParticleSystem initVfx, ParticleSystem completeVfx, ParticleSystem threadVfx, RopeStrip rope)
        {
            _rect = rect;
            _spoolRoot = spoolRoot;
            _spool = spool;
            _counter = counter;
            _initVfx = initVfx;
            _completeVfx = completeVfx;
            _threadVfx = threadVfx;
            _rope = rope;
        }

        public void Reserve()
        {
            IsReserved = true;
        }

        public void Occupy(int color, int capacity)
        {
            IsReserved = false;
            IsOccupied = true;
            Color = color;
            _capacity = capacity;
            _wound = 0;
            _leaving = false;
            _appearElapsed = 0f;
            _bounceElapsed = CounterBounceDuration;
            _spoolRoot.SetActive(false);
            _spool.RestorePose();
            _spoolRoot.SetActive(true);
            _spool.Begin(color);
            _counter.text = capacity.ToString();
            _initVfx.Play(true);
        }

        public void BeginWind(ScarfRow row)
        {
            Target = row;
            _spool.SetRings(Mathf.Min(_capacity, _wound + 1));
            _rope.Show(Color);
        }

        public bool FinishWind()
        {
            Target = null;
            _wound++;
            _bounceElapsed = 0f;
            _counter.text = Remaining.ToString();
            if (_threadVfx != null)
            {
                _threadVfx.Play(true);
            }

            if (Remaining > 0)
            {
                return false;
            }

            Leave();
            return true;
        }

        public void Tick(Camera view, float deltaTime)
        {
            UpdateRope(view, deltaTime);
            UpdateCounter(deltaTime);
            if (_leaving && _fadeElapsed >= SpoolView.DisappearDuration)
            {
                _leaving = false;
                _spoolRoot.SetActive(false);
            }
        }

        private void Leave()
        {
            IsOccupied = false;
            _leaving = true;
            _fadeElapsed = 0f;
            _rope.Hide();
            _spool.Disappear();
            _completeVfx.Play(true);
        }

        private void UpdateRope(Camera view, float deltaTime)
        {
            if (Target != null)
            {
                var forward = view.transform.forward;
                var start = _spool.ThreadPosition;
                var end = Target.Position;
                end -= forward * Vector3.Dot(end - start, forward);
                _rope.SetPose(start, end, Target.Side);
            }
            else if (IsOccupied)
            {
                _rope.Hide();
            }

            _rope.Tick(view.transform, deltaTime);
        }

        private void UpdateCounter(float deltaTime)
        {
            if (!_spoolRoot.activeSelf)
            {
                return;
            }

            _appearElapsed += deltaTime;
            _bounceElapsed += deltaTime;
            _fadeElapsed += deltaTime;
            _counter.alpha = _leaving
                ? 1f - Mathf.Clamp01(_fadeElapsed / CounterFadeDuration)
                : Curves.CounterAppear.Evaluate(Mathf.Clamp01(_appearElapsed / CounterAppearDuration));
            var progress = Mathf.Clamp01(_bounceElapsed / CounterBounceDuration);
            _counter.rectTransform.localScale = new Vector3(
                1f + Curves.CounterBounceX.Evaluate(progress),
                1f + Curves.CounterBounceY.Evaluate(progress),
                1f);
        }
    }
}
