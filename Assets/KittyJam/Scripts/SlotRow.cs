using UnityEngine;

namespace KittyJam
{
    public sealed class SlotRow : MonoBehaviour
    {
        private const float HeightFromBottom = 1825f;
        private const float MinHeightAboveCenter = 265f;

        private RectTransform _row;
        private RectTransform _canvas;

        private void Awake()
        {
            _row = (RectTransform)transform;
            _canvas = (RectTransform)transform.parent;
            Apply();
        }

        private void Update()
        {
            Apply();
        }

        private void Apply()
        {
            var height = Mathf.Max(HeightFromBottom, _canvas.rect.height * 0.5f + MinHeightAboveCenter);
            _row.anchoredPosition = new Vector2(_row.anchoredPosition.x, height);
        }
    }
}
