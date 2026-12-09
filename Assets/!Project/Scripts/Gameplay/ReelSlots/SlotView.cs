using AzurGames.Wool.Gameplay.Rope;
using Playeble.Scripts.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace AzurGames.Wool.Gameplay
{
    public sealed class SlotView: MonoBehaviour
    {
        // Параметры анимаций из WoolCrush SpoolSlot.prefab (MMF_Scale, Absolute, ось X):
        // scale = lerp(remapZero, remapOne, curve(t / duration)).
        private const float SpoolAnimDuration = 0.25f;
        private const float NotEnoughSpaceDuration = 0.25f;
        private const float NotEnoughSpaceRemapOne = 1.5f;

        // SpoolAppearance: 0 -> перелёт ~1.3 -> 1.
        private static readonly HermiteCurve AppearCurve = new HermiteCurve(new[]
        {
            new HermiteKey(0f, -1f, 2.485f),
            new HermiteKey(1f, 0f, -2.8587f),
        });

        // SpoolDisappear: сначала чуть растёт, затем схлопывается в 0.
        private static readonly HermiteCurve DisappearCurve = new HermiteCurve(new[]
        {
            new HermiteKey(0f, 0f, 2.485f),
            new HermiteKey(1f, -1f, -2.8587f),
        });

        // NotEnoughSpace: 1 -> 1.5 -> 1.
        private static readonly HermiteCurve NotEnoughSpaceCurve = new HermiteCurve(new[]
        {
            new HermiteKey(0f, 0f, 2f),
            new HermiteKey(0.5f, 1f, -0.33f),
            new HermiteKey(1f, 0f, 0f),
        });

        // ThreadAppearance (MMF_Scale X/Y, 0.2 c, remap 1..2): виток вырастает из 0 с перелётом.
        private const float CoilAppearDuration = 0.2f;
        private static readonly HermiteCurve CoilAppearCurve = new HermiteCurve(new[]
        {
            new HermiteKey(0f, -1f, 2.485013f),
            new HermiteKey(1f, 0f, -0.9710637f),
        });

        private struct CoilAnim
        {
            public Transform Target;
            public Vector3 BaseScale;
            public float Time;
        }

        private readonly System.Collections.Generic.List<CoilAnim> _coilAnims = new System.Collections.Generic.List<CoilAnim>();
        private readonly System.Collections.Generic.Dictionary<Transform, Vector3> _coilBaseScales = new System.Collections.Generic.Dictionary<Transform, Vector3>();

        private enum SpoolAnim
        {
            None = 0,
            Appear = 1,
            Disappear = 2,
        }

        [SerializeField]
        private CounterView _remaining;
        public CounterView RemainReelText => _remaining;
        public GameObject SpoolObject;
        public RectTransform Rect;
        public Button UnlockButton;
        public GameObject LockVisual;
        public SpoolVisualSet[] Visuals;
        public RopeSpriteShape Rope;

        [SerializeField] private ParticleSystem _unlockVfx;
        [SerializeField] private ParticleSystem _amplifyBackVfx;
        [SerializeField] private ParticleSystem _amplifyFrontVfx;
        [SerializeField] private ParticleSystem _newReelVfx;
        [SerializeField] private ParticleSystem _removeReelVfx;
        [SerializeField] private ParticleSystem _newCoilVfx;

        private int? _remainingValue = null;
        private SlotStates _status;

        private bool _baseScalesCaptured;
        private Vector3 _spoolBaseScale = Vector3.one;
        private Vector3 _slotBaseScale = Vector3.one;
        private SpoolAnim _spoolAnim;
        private float _spoolAnimTime;
        private bool _noSpaceActive;
        private float _noSpaceTime;

        public ParticleSystem UnlockVfx => _unlockVfx;
        public ParticleSystem AmplifyBackVfx => _amplifyBackVfx;
        public ParticleSystem AmplifyFrontVfx => _amplifyFrontVfx;
        public ParticleSystem NewReelVfx => _newReelVfx;
        public ParticleSystem RemoveReelVfx => _removeReelVfx;
        public ParticleSystem NewCoilVfx => _newCoilVfx;

        private void Awake()
        {
            CaptureBaseScales();
        }

        public void ShowSpool(bool isVisible = true)
        {
            // Пока идёт анимация исчезновения, катушка остаётся видимой — её спрячет сама анимация.
            if (!isVisible && _spoolAnim == SpoolAnim.Disappear)
            {
                return;
            }

            if (SpoolObject != null && SpoolObject.activeSelf != isVisible)
            {
                SpoolObject.SetActive(isVisible);
            }
        }

        public void Refresh(SlotStates value)
        {
            if (_status == value)
            {
                return;
            }

            _status = value;
            switch (value)
            {
                case SlotStates.Empty:
                    break;

                case SlotStates.Reserved:
                    break;

                case SlotStates.Occupied:
                    NewReelVfx.Play();
                    StartSpoolAnim(SpoolAnim.Appear);
                    break;

                case SlotStates.Dispose:
                    Rope.Show(false);
                    RemoveReelVfx.Play();
                    if (SpoolObject != null && SpoolObject.activeSelf)
                    {
                        StartSpoolAnim(SpoolAnim.Disappear);
                    }
                    break;
            }
        }

        /// <summary>Отклик "нет свободного места" (NotEnoughSpace в оригинале).</summary>
        public void PlayNotEnoughSpace()
        {
            CaptureBaseScales();
            _noSpaceActive = true;
            _noSpaceTime = 0f;
        }

        private void Update()
        {
            var dt = Time.deltaTime;

            if (_spoolAnim != SpoolAnim.None)
            {
                TickSpoolAnim(dt);
            }

            if (_noSpaceActive)
            {
                TickNotEnoughSpace(dt);
            }

            if (_coilAnims.Count > 0)
            {
                TickCoilAnims(dt);
            }
        }

        /// <summary>SlotSyncSystem.ActivateCoil: новый виток в катушке — вспышка NewCoilVfx и анимация появления.</summary>
        public void PlayNewCoil(Transform coil)
        {
            if (coil == null)
            {
                return;
            }

            var vfx = NewCoilVfx;
            if (vfx != null)
            {
                vfx.Stop();
                vfx.transform.position = coil.position;
                vfx.Play();
            }

            Vector3 baseScale;
            if (!_coilBaseScales.TryGetValue(coil, out baseScale))
            {
                baseScale = coil.localScale;
                _coilBaseScales.Add(coil, baseScale);
            }

            for (var i = _coilAnims.Count - 1; i >= 0; i--)
            {
                if (_coilAnims[i].Target == coil)
                {
                    _coilAnims.RemoveAt(i);
                }
            }

            _coilAnims.Add(new CoilAnim { Target = coil, BaseScale = baseScale, Time = 0f });
            ApplyCoilScale(coil, baseScale, CoilAppearCurve.Evaluate(0f));
        }

        private void TickCoilAnims(float dt)
        {
            for (var i = _coilAnims.Count - 1; i >= 0; i--)
            {
                var anim = _coilAnims[i];
                if (anim.Target == null)
                {
                    _coilAnims.RemoveAt(i);
                    continue;
                }

                anim.Time += dt;
                var t = Mathf.Clamp01(anim.Time / CoilAppearDuration);
                ApplyCoilScale(anim.Target, anim.BaseScale, CoilAppearCurve.Evaluate(t));
                if (t >= 1f)
                {
                    anim.Target.localScale = anim.BaseScale;
                    _coilAnims.RemoveAt(i);
                    continue;
                }

                _coilAnims[i] = anim;
            }
        }

        private static void ApplyCoilScale(Transform coil, Vector3 baseScale, float curveValue)
        {
            // remapZero = 1, remapOne = 2 → множитель 1 + curve, по осям X и Y.
            var factor = Mathf.Max(0f, 1f + curveValue);
            coil.localScale = new Vector3(baseScale.x * factor, baseScale.y * factor, baseScale.z);
        }

        private void StartSpoolAnim(SpoolAnim anim)
        {
            if (SpoolObject == null)
            {
                return;
            }

            CaptureBaseScales();
            _spoolAnim = anim;
            _spoolAnimTime = 0f;
            ApplySpoolScale(anim == SpoolAnim.Appear ? AppearCurve.Evaluate(0f) : DisappearCurve.Evaluate(0f));
        }

        private void TickSpoolAnim(float dt)
        {
            if (SpoolObject == null)
            {
                _spoolAnim = SpoolAnim.None;
                return;
            }

            _spoolAnimTime += dt;
            var t = Mathf.Clamp01(_spoolAnimTime / SpoolAnimDuration);
            var curve = _spoolAnim == SpoolAnim.Appear ? AppearCurve : DisappearCurve;
            ApplySpoolScale(curve.Evaluate(t));

            if (t < 1f)
            {
                return;
            }

            var finished = _spoolAnim;
            _spoolAnim = SpoolAnim.None;
            SpoolObject.transform.localScale = _spoolBaseScale;

            if (finished == SpoolAnim.Disappear && _status != SlotStates.Occupied)
            {
                ShowSpool(false);
            }
        }

        private void ApplySpoolScale(float curveValue)
        {
            // remapZero = 1, remapOne = 2 → множитель 1 + curve.
            var scale = _spoolBaseScale;
            scale.x = _spoolBaseScale.x * Mathf.Max(0f, 1f + curveValue);
            SpoolObject.transform.localScale = scale;
        }

        private void TickNotEnoughSpace(float dt)
        {
            _noSpaceTime += dt;
            var t = Mathf.Clamp01(_noSpaceTime / NotEnoughSpaceDuration);
            var factor = Mathf.LerpUnclamped(1f, NotEnoughSpaceRemapOne, NotEnoughSpaceCurve.Evaluate(t));

            var scale = _slotBaseScale;
            scale.x = _slotBaseScale.x * factor;
            transform.localScale = scale;

            if (t >= 1f)
            {
                _noSpaceActive = false;
                transform.localScale = _slotBaseScale;
            }
        }

        private void CaptureBaseScales()
        {
            if (_baseScalesCaptured)
            {
                return;
            }

            _baseScalesCaptured = true;
            _slotBaseScale = transform.localScale;
            if (SpoolObject != null)
            {
                _spoolBaseScale = SpoolObject.transform.localScale;
            }
        }
    }
}
