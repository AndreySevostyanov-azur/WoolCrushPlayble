using UnityEngine;

namespace KittyJam
{
    public sealed class SpoolRing : MonoBehaviour
    {
        private const float AppearDuration = 0.3f;
        private const float DropHeight = 0.25f;

        [SerializeField] private Renderer _renderer;
        [SerializeField] private Transform _root;

        private KittyMaterial _material;
        private Vector3 _baseScale;
        private Vector3 _basePosition;
        private float _elapsed = AppearDuration;
        private bool _initialized;

        private KittyMaterial Material => _material ?? (_material = new KittyMaterial(_renderer));

        public void Bind(Renderer target, Transform root)
        {
            _renderer = target;
            _root = root;
        }

        public void SetColor(int color)
        {
            Material.SetColor(color);
        }

        public void SetLight(float light)
        {
            Material.SetLight(light);
        }

        public void SetVisible(bool visible)
        {
            Initialize();
            if (gameObject.activeSelf == visible)
            {
                return;
            }

            gameObject.SetActive(visible);
            _elapsed = visible ? 0f : AppearDuration;
            Apply();
        }

        private void Update()
        {
            if (_elapsed >= AppearDuration)
            {
                return;
            }

            _elapsed = Mathf.Min(AppearDuration, _elapsed + Time.deltaTime);
            Apply();
        }

        private void Apply()
        {
            var progress = _elapsed / AppearDuration;
            _root.localScale = _baseScale * Curves.RingScale.Evaluate(progress);
            _root.localPosition = _basePosition + Vector3.up * (DropHeight * Curves.RingDrop.Evaluate(progress));
        }

        private void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _baseScale = _root.localScale;
            _basePosition = _root.localPosition;
        }
    }
}
