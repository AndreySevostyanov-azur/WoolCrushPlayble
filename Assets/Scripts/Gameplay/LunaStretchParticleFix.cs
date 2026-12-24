using UnityEngine;

namespace Playeble.Scripts.Gameplay
{
    /// <summary>
    /// Обход двух особенностей Luna для частиц Stretched Billboard. В редакторе ничего не делает.
    /// 1. Luna поворачивает полосу как lookRotation(мировой forward камеры, скорость в локальных осях системы),
    ///    а затем ещё раз применяет поворот узла. Если узел повернут относительно мира (канвас Screen Space Camera
    ///    наклонён вместе с камерой на 60°, у sparkles ещё и 180° по Z), плоскость полос заваливается:
    ///    на экране они вдвое короче и сплющены по вертикали. Поэтому вне редактора держим мировой поворот узла
    ///    единичным, а прежний поворот переносим в Shape (rotation и position): частицы рождаются и летят там же,
    ///    но локальные оси совпадают с мировыми.
    /// 2. Luna игнорирует Renderer.pivot: полоса всегда тянется назад от частицы. Для частиц с постоянной скоростью
    ///    сдвиг pivot.y вдоль скорости равен более раннему вылету: emitEarlierBy = pivot.y * длина полосы / скорость.
    ///    Если полоса длиннее, чем частица успевает пролететь за жизнь, вместо этого сдвигаем точку вылета вперёд
    ///    по оси Shape: shiftForward = pivot.y * lengthScale * средний startSize (в локальных единицах системы).
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class LunaStretchParticleFix : MonoBehaviour
    {
        [Tooltip("Только для Luna: насколько раньше (сек) запускать систему, чтобы повторить Renderer.pivot.y. " +
                 "= pivot.y * lengthScale * средний startSize / скорость. 0 — не трогать.")]
        [SerializeField] private float _emitEarlierBy;

        [Tooltip("Только для Luna: насколько сдвинуть точку вылета вперёд по оси Shape, чтобы повторить Renderer.pivot.y. " +
                 "= pivot.y * lengthScale * средний startSize. 0 — не трогать.")]
        [SerializeField] private float _shiftForward;

        private ParticleSystem _ps;
        private Quaternion _localRotation;
        private Vector3 _shapePosition;
        private Vector3 _shapeRotation;
        private Quaternion _appliedFor;
        private bool _active;

        private void Awake()
        {
            if (_active || Application.isEditor)
            {
                return;
            }

            _ps = GetComponent<ParticleSystem>();
            if (_ps == null)
            {
                return;
            }

            _active = true;
            _localRotation = transform.localRotation;
            var shape = _ps.shape;
            _shapeRotation = shape.rotation;
            _shapePosition = shape.position + Quaternion.Euler(_shapeRotation) * new Vector3(0f, 0f, _shiftForward);

            if (_emitEarlierBy > 0f)
            {
                var main = _ps.main;
                var delay = main.startDelay;
                delay.constantMin = Mathf.Max(0f, delay.constantMin - _emitEarlierBy);
                delay.constantMax = Mathf.Max(0f, delay.constantMax - _emitEarlierBy);
                main.startDelay = delay;
            }

            Apply(true);
        }

        private void LateUpdate()
        {
            if (_active)
            {
                Apply(false);
            }
        }

        private void Apply(bool force)
        {
            var parent = transform.parent;
            var logical = parent != null ? parent.rotation * _localRotation : _localRotation;
            if (!force && Same(logical, _appliedFor))
            {
                return;
            }

            _appliedFor = logical;
            transform.rotation = Quaternion.identity;
            var shape = _ps.shape;
            shape.rotation = (logical * Quaternion.Euler(_shapeRotation)).eulerAngles;
            shape.position = logical * _shapePosition;
        }

        private static bool Same(Quaternion a, Quaternion b)
        {
            return Mathf.Abs(a.x - b.x) < 1e-5f && Mathf.Abs(a.y - b.y) < 1e-5f &&
                   Mathf.Abs(a.z - b.z) < 1e-5f && Mathf.Abs(a.w - b.w) < 1e-5f;
        }
    }
}
