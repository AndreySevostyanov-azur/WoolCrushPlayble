using Playeble.Scripts.Gameplay;
using UnityEngine;

namespace Playeble.Scripts.Gameplay.Dragon
{
    public sealed class DragonScaleMarker : MonoBehaviour
    {
        [SerializeField] private Colors _color = Colors.White;
        [SerializeField] private bool _isUnwinding;
        [SerializeField] private MeshRenderer _renderer;

        [Header("VFX (WoolCrush EffectTypes.BodyBeginRemove)")]
        [SerializeField] private GameObject _removeEffect;
        [Min(0f)] [SerializeField] private float _removeEffectLifetime = 1f;
        [Tooltip("Отклонение от оригинала: в WoolCrush эффект в центре секции, но там его почти целиком перекрывает меш тела. " +
                 "Здесь эффект ставится на поверхность секции со стороны камеры.")]
        [SerializeField] private bool _removeEffectTowardCamera = true;

        private static readonly int CutoutIdLower = Shader.PropertyToID("_cutout");
        private static readonly int CutoutIdUpper = Shader.PropertyToID("_Cutoff");
        private MaterialPropertyBlock _mpb;

        public Colors Color
        {
            get { return _color; }
        }

        public bool IsUnwinding
        {
            get { return _isUnwinding; }
        }

        public Renderer Renderer
        {
            get { return _renderer; }
        }

        private void Reset()
        {
            AutoBind();
        }

        private void OnValidate()
        {
            AutoBind();
        }

        private void AutoBind()
        {
            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<MeshRenderer>(true);
            }
        }

        public void Setup(Colors color)
        {
            _color = color;
            _isUnwinding = false;
            SetCutout(1f);
        }

        public void SetUnwinding(bool isUnwinding)
        {
            _isUnwinding = isUnwinding;
        }

        private GameObject _activeRemoveEffect;

        /// <summary>WindSystem: эффект на секции, когда её начинают сматывать (прикреплён к секции).</summary>
        public void PlayRemoveEffect()
        {
            if (_removeEffect == null)
            {
                return;
            }

            _activeRemoveEffect = Instantiate(_removeEffect, GetRemoveEffectPosition(), transform.rotation, transform);
            if (_removeEffectLifetime > 0f)
            {
                Destroy(_activeRemoveEffect, _removeEffectLifetime);
            }
        }

        private Vector3 GetRemoveEffectPosition()
        {
            if (!_removeEffectTowardCamera || _renderer == null)
            {
                return transform.position;
            }

            var cam = Camera.main;
            if (cam == null)
            {
                return transform.position;
            }

            var bounds = _renderer.bounds;
            var center = bounds.center;
            var toCamera = cam.orthographic ? -cam.transform.forward : cam.transform.position - center;
            if (toCamera.sqrMagnitude < 1e-6f)
            {
                return transform.position;
            }

            // Ближайшая к камере точка описанной сферы секции: билборды эффекта оказываются перед мешем.
            return center + toCamera.normalized * bounds.extents.magnitude;
        }

        /// <summary>Удаляет секцию, оставляя её эффект доиграть.</summary>
        public void DestroyKeepingEffects()
        {
            if (_activeRemoveEffect != null)
            {
                _activeRemoveEffect.transform.SetParent(null, true);
                _activeRemoveEffect = null;
            }

            Destroy(gameObject);
        }

        public void SetCutout(float value01)
        {
            if (_renderer == null)
            {
                return;
            }

            var v = Mathf.Clamp01(value01);
            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(CutoutIdLower, v);
            _mpb.SetFloat(CutoutIdUpper, 1f - v);
            _renderer.SetPropertyBlock(_mpb);
        }
    }
}

