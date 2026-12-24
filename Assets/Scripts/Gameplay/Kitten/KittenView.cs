using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Playeble.Scripts.Gameplay.Kitten
{
    public enum KittenMood
    {
        Idle = 0,
        Endangered = 1,
        Cry = 2,
        Won = 3,
        Lost = 4,
    }

    /// <summary>
    /// Котёнок из WoolCrush (PetComponent + HealthPanel + HeartUI): анимации и сердечки над головой.
    /// Логику урона ведёт KittenSystem, здесь только настройки и отображение.
    /// </summary>
    public sealed class KittenView : MonoBehaviour
    {
        private static readonly int RunHash = Animator.StringToHash("Is_Running");
        private static readonly int EndangeredHash = Animator.StringToHash("Is_Endangered");
        private static readonly int CryingHash = Animator.StringToHash("Is_Crying");
        private static readonly int HappyHash = Animator.StringToHash("Happy");
        private static readonly int SadHash = Animator.StringToHash("Sad");

        private const float HeartPixels = 70f;
        private const float DepletedThreshold = 0.01f;
        private const int HealthSortingOrder = 100;
        private const float BubblePixelsPerUnit = 100f;

        [SerializeField] private Animator _animator;

        [Header("2D-лисёнок (WoolCrush Fox Animator)")]
        [Tooltip("Корень спрайтового рига. Разворачивается к камере, как в оригинале (наклон 60° = наклон камеры).")]
        [SerializeField] private Transform _rig;
        [Tooltip("Смещение рига от котёнка в мировых координатах (Pet.prefab: Fox Animator в (0, -0.475, -0.736))")]
        [SerializeField] private Vector3 _rigOffset = new Vector3(0f, -0.475f, -0.736f);

        [Header("Жизни (WoolCrush PetHealthConfig, уровни 1-5)")]
        [Min(1)] public int MaxHearts = 1;
        [Min(0.01f)] public float HpPerHeart = 2f;
        [Tooltip("Пауза без урона перед началом регенерации, сек")]
        [Min(0f)] public float RegenDelay = 1.5f;
        [Tooltip("Регенерация HP в секунду")]
        [Min(0f)] public float RegenRate = 0.3f;

        [Header("Атака дракона (WoolCrush Dragon_Head)")]
        [Tooltip("Урон котёнку в секунду")]
        [Min(0f)] public float AttackDamagePerSecond = 0.75f;
        [Tooltip("Дистанция по пути до конца, с которой дракон атакует")]
        [Min(0f)] public float AttackRange = 2.5f;

        [Header("Опасная зона (WoolCrush DangerZoneConfig)")]
        [Tooltip("Котёнок пугается, когда голова дракона прошла этот % пути")]
        [Range(0f, 100f)] public float DangerZonePercent = 87f;

        [Header("Сердечки")]
        [Tooltip("Показывать сердечки над котёнком. Урон и проигрыш работают и без них.")]
        [SerializeField] private bool _showHearts;
        [SerializeField] private Sprite _heartSprite;
        [SerializeField] private Sprite _heartBackSprite;
        [SerializeField] private Color _heartColor = new Color(1f, 0.7971698f, 0.7971698f, 1f);
        [SerializeField] private Color _heartBackColor = new Color(0.8584906f, 0.8584906f, 0.8584906f, 1f);
        [Tooltip("Смещение сердечек от котёнка в мировых координатах")]
        [SerializeField] private Vector3 _healthOffset = new Vector3(0f, 1.6f, 0f);
        [Tooltip("Размер одного сердечка в мировых единицах")]
        [Min(0.01f)] [SerializeField] private float _heartWorldSize = 0.6f;
        [SerializeField] private GameObject _heartBreakVfx;
        [Min(0f)] [SerializeField] private float _heartBreakVfxLifetime = 2f;

        [Header("Облачко «Help me» (WoolCrush HelpMeBubble)")]
        [SerializeField] private bool _showBubble = true;
        [SerializeField] private Sprite _bubbleSprite;
        [SerializeField] private TMP_FontAsset _bubbleFont;
        [SerializeField] private string _bubbleText = "Help!";
        [SerializeField] private Color _bubbleTextColor = new Color(0.6509434f, 0.42741188f, 0.3285422f, 1f);
        [Tooltip("Смещение облачка от котёнка в мировых координатах")]
        [SerializeField] private Vector3 _bubbleOffset = new Vector3(0f, 3f, 0f);
        [Tooltip("Размер облачка в мировых единицах (HelpMeBubble: 23x11 при масштабе 0.1)")]
        [SerializeField] private Vector2 _bubbleWorldSize = new Vector2(2.3f, 1.1f);

        private Camera _camera;
        private RectTransform _healthRoot;
        private Image[] _fills;
        private float[] _fillValues;
        private bool _moodSet;
        private KittenMood _mood;
        private RectTransform _bubbleRoot;

        private void Awake()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>(true);
            }

            AlignRig();
        }

        public void SetCamera(Camera camera)
        {
            _camera = camera;
            AlignRig();
        }

        private void AlignRig()
        {
            if (_rig == null)
            {
                return;
            }

            // Спрайты смотрят в камеру независимо от поворота котёнка на сцене.
            _rig.position = transform.position + _rigOffset;
            var cam = _camera != null ? _camera : Camera.main;
            if (cam != null)
            {
                _rig.rotation = cam.transform.rotation;
            }
        }

        public void SetupHealth(int hearts)
        {
            if (_healthRoot != null)
            {
                Destroy(_healthRoot.gameObject);
                _healthRoot = null;
                _fills = null;
            }

            if (!_showHearts)
            {
                return;
            }

            var count = hearts < 1 ? 1 : hearts;
            var rootGo = new GameObject("KittenHealth", typeof(RectTransform));
            _healthRoot = (RectTransform)rootGo.transform;
            var canvas = rootGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = HealthSortingOrder;
            _healthRoot.sizeDelta = new Vector2(HeartPixels * count, HeartPixels);
            _healthRoot.localScale = Vector3.one * (_heartWorldSize / HeartPixels);

            _fills = new Image[count];
            _fillValues = new float[count];
            for (var i = 0; i < count; i++)
            {
                var back = CreateImage("Heart", _healthRoot, _heartBackSprite, _heartBackColor);
                back.rectTransform.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * HeartPixels, 0f);

                // Как Heart.prefab: серое сердце-подложка и красная заливка снизу вверх.
                var fill = CreateImage("Fill", back.rectTransform, _heartSprite, _heartColor);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Vertical;
                // 0 = Image.OriginVertical.Bottom (в Luna UI этого enum нет).
                fill.fillOrigin = 0;
                fill.fillAmount = 1f;

                _fills[i] = fill;
                _fillValues[i] = 1f;
            }

            UpdateHealthTransform();
        }

        /// <summary>hearts — оставшиеся сердца (включая текущее), fill — заполненность текущего 0..1.</summary>
        public void SetHealth(int hearts, float fill)
        {
            if (_fills == null)
            {
                return;
            }

            var current = hearts - 1;
            for (var i = 0; i < _fills.Length; i++)
            {
                var value = i < current ? 1f : i == current ? Mathf.Clamp01(fill) : 0f;
                var previous = _fillValues[i];
                if (Mathf.Approximately(previous, value))
                {
                    continue;
                }

                // HeartUI: эффект, когда сердце опустело.
                if (previous > DepletedThreshold && value <= DepletedThreshold)
                {
                    PlayHeartBreak(_fills[i].rectTransform.parent);
                }

                _fillValues[i] = value;
                _fills[i].fillAmount = value;
            }
        }

        public void SetMood(KittenMood mood)
        {
            if (_moodSet && _mood == mood)
            {
                return;
            }

            _moodSet = true;
            _mood = mood;

            // В оригинале облачко видно, пока лисёнок убегает от дракона; здесь он стоит на месте,
            // поэтому облачко показывается, пока дракон близко (опасность или атака).
            ShowBubble(mood == KittenMood.Endangered || mood == KittenMood.Cry);

            if (_animator == null)
            {
                return;
            }

            switch (mood)
            {
                case KittenMood.Won:
                    _animator.SetTrigger(HappyHash);
                    return;
                case KittenMood.Lost:
                    _animator.SetTrigger(SadHash);
                    return;
            }

            var isCrying = mood == KittenMood.Cry;
            _animator.SetBool(RunHash, false);
            _animator.SetBool(CryingHash, isCrying);
            _animator.SetBool(EndangeredHash, isCrying || mood == KittenMood.Endangered);
        }

        private void LateUpdate()
        {
            UpdateHealthTransform();
            UpdateBubbleTransform();
        }

        private void ShowBubble(bool visible)
        {
            if (visible && _bubbleRoot == null)
            {
                if (!_showBubble || _bubbleSprite == null)
                {
                    return;
                }

                CreateBubble();
            }

            if (_bubbleRoot != null && _bubbleRoot.gameObject.activeSelf != visible)
            {
                _bubbleRoot.gameObject.SetActive(visible);
                UpdateBubbleTransform();
            }
        }

        private void CreateBubble()
        {
            var rootGo = new GameObject("KittenHelpBubble", typeof(RectTransform));
            _bubbleRoot = (RectTransform)rootGo.transform;
            var canvas = rootGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = HealthSortingOrder;
            _bubbleRoot.sizeDelta = _bubbleWorldSize * BubblePixelsPerUnit;
            _bubbleRoot.localScale = Vector3.one / BubblePixelsPerUnit;

            var image = CreateImage("Bubble", _bubbleRoot, _bubbleSprite, Color.white);
            image.preserveAspect = false;
            var imageRect = image.rectTransform;
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.sizeDelta = Vector2.zero;
            imageRect.anchoredPosition = Vector2.zero;

            // HelpMeBubble: текст растянут по облачку с отступами (-3.5, -2.4) и сдвигом (0.25, 1.2) в единицах 0.1.
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(_bubbleRoot, false);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            if (_bubbleFont != null)
            {
                text.font = _bubbleFont;
            }

            text.text = _bubbleText;
            text.color = _bubbleTextColor;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 10f;
            text.fontSizeMax = 72f;
            text.raycastTarget = false;
            var textRect = text.rectTransform;
            var unit = _bubbleWorldSize.x * BubblePixelsPerUnit / 23f;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = new Vector2(-3.5f, -2.4f) * unit;
            textRect.anchoredPosition = new Vector2(0.25f, 1.2f) * unit;

            rootGo.SetActive(false);
        }

        private void UpdateBubbleTransform()
        {
            if (_bubbleRoot == null || !_bubbleRoot.gameObject.activeSelf)
            {
                return;
            }

            _bubbleRoot.position = transform.position + _bubbleOffset;
            var cam = _camera != null ? _camera : Camera.main;
            if (cam != null)
            {
                _bubbleRoot.rotation = cam.transform.rotation;
            }
        }

        private void UpdateHealthTransform()
        {
            if (_healthRoot == null)
            {
                return;
            }

            _healthRoot.position = transform.position + _healthOffset;
            var cam = _camera != null ? _camera : Camera.main;
            if (cam != null)
            {
                _healthRoot.rotation = cam.transform.rotation;
            }
        }

        private void PlayHeartBreak(Transform heart)
        {
            if (_heartBreakVfx == null || heart == null)
            {
                return;
            }

            // HeartUI: VFX_HeartRemove — дочерний объект сердца, масштаб берёт от канваса (Hierarchy).
            var vfx = Instantiate(_heartBreakVfx, heart, false);
            vfx.transform.localPosition = Vector3.zero;
            vfx.transform.localRotation = Quaternion.identity;

            // Канвас сердечек рисуется с sortingOrder 100 — частицы должны быть поверх него.
            var renderers = vfx.GetComponentsInChildren<Renderer>(true);
            for (var r = 0; r < renderers.Length; r++)
            {
                renderers[r].sortingOrder = HealthSortingOrder + 1;
            }

            if (_heartBreakVfxLifetime > 0f)
            {
                Destroy(vfx, _heartBreakVfxLifetime);
            }
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.rectTransform.sizeDelta = new Vector2(HeartPixels, HeartPixels);
            return image;
        }

        private void OnDestroy()
        {
            if (_bubbleRoot != null)
            {
                Destroy(_bubbleRoot.gameObject);
            }

            if (_healthRoot != null)
            {
                Destroy(_healthRoot.gameObject);
            }
        }
    }
}
