using UnityEngine;

namespace KittyJam
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFit : MonoBehaviour
    {
        [SerializeField] private float _baseSize = 15.5f;
        [SerializeField] private Vector2 _reference = new Vector2(1440f, 2960f);

        private Camera _camera;
        private float _stretch = 1f;

        public Camera View => _camera != null ? _camera : _camera = GetComponent<Camera>();

        public float ToScreenFraction(float referenceFraction)
        {
            return 0.5f + (referenceFraction - 0.5f) / _stretch;
        }

        public void Apply()
        {
            var aspect = (float)View.pixelWidth / View.pixelHeight;
            _stretch = Mathf.Max(1f, _reference.x / _reference.y / aspect);
            View.orthographicSize = _baseSize * _stretch;
        }

        private void Awake()
        {
            Apply();
        }

        private void Update()
        {
            Apply();
        }
    }
}
