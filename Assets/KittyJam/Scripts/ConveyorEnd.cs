using UnityEngine;

namespace KittyJam
{
    public sealed class ConveyorEnd : MonoBehaviour
    {
        private const float IdleSpin = 60f;
        private const float AttackSpin = 360f;
        private const float FadeDuration = 0.5f;
        private const float PulsePeriod = 2f;

        private static readonly int _dangerId = Shader.PropertyToID("_Danger");
        private static readonly int _alphaId = Shader.PropertyToID("_Alpha");

        [SerializeField] private Transform _mulcher;
        [SerializeField] private Transform _body;
        [SerializeField] private ParticleSystem _destroyVfx;
        [SerializeField] private Renderer _border;
        [SerializeField] private Renderer _fade;
        [SerializeField] private Renderer _burn;
        [SerializeField] private ParticleSystem _warningGlow;
        [SerializeField] private GameObject _warningVfx;

        private MaterialPropertyBlock _borderBlock;
        private MaterialPropertyBlock _fadeBlock;
        private MaterialPropertyBlock _burnBlock;
        private float _blend;
        private float _pulseTime;

        public void Bind(Transform mulcher, Transform body, ParticleSystem destroyVfx, Renderer border, Renderer fade, Renderer burn,
            ParticleSystem warningGlow, GameObject warningVfx)
        {
            _mulcher = mulcher;
            _body = body;
            _destroyVfx = destroyVfx;
            _border = border;
            _fade = fade;
            _burn = burn;
            _warningGlow = warningGlow;
            _warningVfx = warningVfx;
        }

        public void Begin()
        {
            _borderBlock = new MaterialPropertyBlock();
            _fadeBlock = new MaterialPropertyBlock();
            _burnBlock = new MaterialPropertyBlock();
            _destroyVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _warningGlow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ApplyDanger();
        }

        public void Tick(float deltaTime, bool endangered, bool attacking, bool glowing)
        {
            _mulcher.Rotate(-(attacking ? AttackSpin : IdleSpin) * deltaTime, 0f, 0f, Space.Self);
            _body.localScale = attacking ? new Vector3(1.15f, 1.15f, 1f) : Vector3.one;
            Toggle(_destroyVfx, attacking);
            Toggle(_warningGlow, glowing);
            _blend = Mathf.MoveTowards(_blend, endangered ? 1f : 0f, deltaTime / FadeDuration);
            _pulseTime = _blend > 0f ? _pulseTime + deltaTime : 0f;
            ApplyDanger();
        }

        public void SetDestroyColor(Color color)
        {
            var main = _destroyVfx.main;
            main.startColor = color;
        }

        private void ApplyDanger()
        {
            var pulse = Mathf.PingPong(_pulseTime, PulsePeriod * 0.5f) / (PulsePeriod * 0.5f);
            SetFloat(_border, _borderBlock, _dangerId, pulse * _blend);
            SetFloat(_fade, _fadeBlock, _dangerId, _blend);
            SetFloat(_burn, _burnBlock, _alphaId, _blend);
            var active = _blend > 0f;
            if (_burn.gameObject.activeSelf != active)
            {
                _burn.gameObject.SetActive(active);
                _warningVfx.SetActive(active);
            }
        }

        private static void SetFloat(Renderer target, MaterialPropertyBlock block, int id, float value)
        {
            block.SetFloat(id, value);
            target.SetPropertyBlock(block);
        }

        private static void Toggle(ParticleSystem system, bool playing)
        {
            if (playing && !system.isPlaying)
            {
                system.Play(true);
            }
            else if (!playing && system.isPlaying)
            {
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
