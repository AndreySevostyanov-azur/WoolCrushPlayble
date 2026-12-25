using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using AzurGames.Wool.Gameplay;
using Cinemachine;
using Gameplay;
using Leopotam.EcsLite;
using Playeble.Scripts.Gameplay;
using Playeble.Scripts.Gameplay.Dragon;
using Playeble.Scripts.Gameplay.Movements;
using Playeble.Scripts.Gameplay.ReelSlots;
using Playeble.Scripts.Gameplay.Selection;
using UnityEngine;
using UnityEngine.UI;

namespace Playeble.Scripts
{
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private float _delayBeforePause;
        [LunaPlaygroundField("Положение пальцы", 1, "СтартовыйЭкран")]
        [SerializeField] private Vector3 _fingerOffsetPosition;
        [SerializeField] private Transform _clickHand;
        [SerializeField] private Transform _fingerTargetBlock;
        [Tooltip("Размер пальца относительно заданного в сцене. Палец масштабируется вокруг точки блока, кончик остаётся на блоке")]
        [Range(0.3f, 1.5f)] [SerializeField] private float _fingerScale = 0.7f;
        [SerializeField] private Canvas _uiCanvas;
        [SerializeField] private Camera _worldCamera;
        [SerializeField] private GameObject _startScreen;
        [SerializeField] private EndScreenView _endScreenView;
        [SerializeField] private AudioSource _ambient;
        private bool _dragonEntrancePlayed;

        [Header("Зона смотки")]
        [LunaPlaygroundField("Зона смотки %", 0, "Игровое поле")]
        [Range(0f, 100f)]
        [Tooltip("Чешуйка сматывается, только если её центр ниже этой доли высоты экрана (WoolCrush NoBoostThreshold Basic 1 = 89)")]
        [SerializeField] private float _windZonePercent = 89f;
        [SerializeField] private RectTransform _windZoneLine;

        [Header("Эффект коллизии блоков")]
        [SerializeField] private GameObject _blockCollisionEffectPrefab;
        [Min(0f)] [SerializeField] private float _blockCollisionEffectLifetime = 1.5f;
        [SerializeField] private Vector3 _blockCollisionEffectOffset = new Vector3(0f, 0.5f, 0f);

        [SerializeField] private bool _showBootOverlay = true;
        
        [Header("Dragon (LeoECSLite)")] [SerializeField]
        private CinemachinePath _dragonPath;
        [Tooltip("UI image of the track the dragon path was drawn over (LevelField). Empty = found by name.")]
        [SerializeField] private RectTransform _dragonTrack;
        
        [SerializeField] private Transform _dragonRoot;
        [SerializeField] private DragonHeadView _dragonHeadPrefab;
        [SerializeField] private GameObject _dragonBodyPrefab;
        [SerializeField] private GameObject _dragonTailPrefab;
        [Min(0)] [SerializeField] private int _dragonBodySegmentsCount = 10;
        [Min(0f)] [SerializeField] private float _dragonSegmentSpacing = 0.5f;
        [Min(0f)] [SerializeField] private float _dragonHeadSpeed = 2f;
        [Min(0f)] [SerializeField] private float _dragonInitialHeadDistance = 0f;
        [SerializeField] private VariableAccelerationSettings _dragonVariableAccelerationSettings;
        [SerializeField] private DragonBreathConfig _dragonBreathConfig;

        [Header("Dragon spawn")] [SerializeField]
        private bool _spawnProgressively = true;

        [Header("Dragon scales colors")] [SerializeField]
        private GameContext.DragonScaleColorSlot[] _dragonScaleColors;

        [Header("Blocks (source of turns/colors)")] [SerializeField]
        private DragonColorBlock[] _blocks;

        [Header("Генерация цветов (WoolCrush, пресеты уровня Basic_1)")]
        [SerializeField] private BlockColorSettings _blockColors = new BlockColorSettings();
        [SerializeField] private DragonColorSettings _dragonColors = new DragonColorSettings();

        [Header("Field borders")] [Min(0f)] [SerializeField]
        private float _fieldBordersOffset = 0f;

        [Header("Reel slots (UI)")] [SerializeField]
        private SlotView[] _reelSlots;

        [SerializeField] private SpoolSpriteConfig _spoolSpriteConfig;
        [SerializeField] private RopeColorOffsetConfig _ropeColorOffsetConfig;
        [Min(0.01f)] [SerializeField] private float _windSecondsPerScale = 0.35f;
        [Tooltip("Время смотки одной чешуйки, когда блоков на поле не осталось (WoolCrush BoostedUnwindDuration)")]
        [Min(0.01f)] [SerializeField] private float _boostedWindSecondsPerScale = 0.2f;

        [Header("Kitten")]
        [Tooltip("Котёнок в конце пути. Пусто — ищется в сцене; если его нет, проигрыш сразу при достижении конца")]
        [SerializeField] private Playeble.Scripts.Gameplay.Kitten.KittenView _kitten;
        [Tooltip("Пауза перед экраном конца, чтобы была видна реакция котёнка")]
        [Min(0f)] [SerializeField] private float _endScreenDelay = 1f;
        [Min(0.01f)] [SerializeField] private float _dragonRebukeDuration = 0.08f;

        [Header("Blocks movement")] [Min(0f)] [SerializeField]
        private float _blockMoveSpeed = 26f;

        [Header("Feel (кривые из WoolCrush)")]
        [SerializeField] private HermiteCurve _dragonPullCurve = new HermiteCurve(new[]
        {
            new HermiteKey(0.43611145f, -0.004760742f, 0f),
            new HermiteKey(1f, 1f, 2f)
        });

        [SerializeField] private HermiteCurve _blockReboundCurve = new HermiteCurve(new[]
        {
            new HermiteKey(0f, -0.0023498535f, 0.1123518f),
            new HermiteKey(1f, 1f, -2.5471685f)
        });

        [SerializeField] private Vector2 _blockReboundSpeedMultiplier = new Vector2(1f, 10f);

        public bool IsPaused { get; set; }
        private bool IsActive { get; set; }
        private EcsWorld _worldGame;
        private EcsWorld _worldPhysics;
        private IEcsSystems _gameplaySystems;
        private IEcsSystems _collisionSystems;

        private float _time;
        private bool _alreadyPaused;
        private bool _gameFinished;
        private Playeble.Scripts.Gameplay.Dragon.DragonPathUiFitter _dragonPathFitter;
        private float _endScreenTimer = -1f;
        private Vector3 _fingerStartPosition;
        private Vector2 _fingerStartAnchoredPosition;
        private Vector2 _fingerBaseSize;
        private RectTransform _clickHandRect;
        private Canvas _fingerCanvas;
        private RectTransform _fingerScalerRect;
        private float _fingerReferenceHeight;

        private readonly List<Type> _gameplaySystemsTypes = new List<Type>();
        private readonly List<Type> _collisionSystemsTypes = new List<Type>();
        private readonly HashSet<Type> _boundSystemTypes = new HashSet<Type>();

        private GameObject _bootOverlay;
        private Playeble.Scripts.Gameplay.Dragon.GameContext _gameContext;

        private void Awake()
        {
            // MonoBehaviour constructors are not a reliable initialization place (especially for Web/Luna pipelines).
            BindSystems();
            _clickHandRect = _clickHand as RectTransform;
            if (_clickHandRect != null)
            {
                _fingerStartAnchoredPosition = _clickHandRect.anchoredPosition;
                _fingerBaseSize = _clickHandRect.sizeDelta;

                var handCanvas = _clickHandRect.GetComponentInParent<Canvas>();
                _fingerCanvas = handCanvas != null ? handCanvas.rootCanvas : null;
                var scaler = _fingerCanvas != null ? _fingerCanvas.GetComponent<CanvasScaler>() : null;
                if (scaler != null
                    && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
                    && scaler.referenceResolution.y > 0f)
                {
                    _fingerScalerRect = scaler.transform as RectTransform;
                    _fingerReferenceHeight = scaler.referenceResolution.y;
                }
            }
            else if (_clickHand != null)
            {
                _fingerStartPosition = _clickHand.position;
            }
            _ambient.Stop();
        }

        private void Start()
        {
            Debug.Log("GameBootstrap.Start()");
            InitEcsGame();
            Debug.Log("GameBootstrap.InitEcsGame() completed");
            ApplyRopeColorOffsetConfig();
            ApplyWindZonePosition();

            if (_showBootOverlay)
            {
                ShowBootOverlay("Loaded");
            }
        }

        private void ApplyRopeColorOffsetConfig()
        {
            if (_ropeColorOffsetConfig == null || _reelSlots == null)
            {
                return;
            }

            for (var i = 0; i < _reelSlots.Length; i++)
            {
                var slot = _reelSlots[i];
                if (slot == null || slot.Rope == null)
                {
                    continue;
                }

                slot.Rope.SetColorOffsetConfig(_ropeColorOffsetConfig);
            }
        }

        private void ApplyWindZonePosition()
        {
            if (_windZoneLine == null)
            {
                return;
            }

            // 0% = низ экрана, 100% = верх. Через anchors -> доля высоты экрана
            // (разрешение-независимо, корректно для динамического ресайза Luna).
            var p = Mathf.Clamp01(_windZonePercent / 100f);
            p = GameContext.ToScreenHeightFraction(_worldCamera, _uiCanvas, p);
            _windZoneLine.anchorMin = new Vector2(0f, p);
            _windZoneLine.anchorMax = new Vector2(1f, p);
            _windZoneLine.anchoredPosition = new Vector2(0f, 0f);
        }

        private DragonColorBlock ResolveTutorialBlock()
        {
            if (_fingerTargetBlock == null)
            {
                return null;
            }

            var block = _fingerTargetBlock.GetComponentInParent<DragonColorBlock>();
            if (block == null)
            {
                block = _fingerTargetBlock.GetComponentInChildren<DragonColorBlock>(true);
            }

            return block;
        }

        private void BindSystems()
        {
            BindSystem<Playeble.Scripts.Gameplay.Dragon.DragonSpawnInitSystem>(BindType.Game);
            BindSystem<ComputeGameBordersInitSystem>(BindType.Game);
            BindSystem<BlocksInitSystem>(BindType.Game);
            BindSystem<Playeble.Scripts.Gameplay.Dragon.DragonVariableAccelerationSystem>(BindType.Game);
            BindSystem<Playeble.Scripts.Gameplay.Dragon.DragonMoveAlongPathSystem>(BindType.Game);
            BindSystem<Playeble.Scripts.Gameplay.Dragon.DragonGrowSpawnSystem>(BindType.Game);
            BindSystem<Playeble.Scripts.Gameplay.Kitten.KittenSystem>(BindType.Game);
            BindSystem<Playeble.Scripts.Gameplay.Dragon.DragonGameEndSystem>(BindType.Game);
            BindSystem<Playeble.Scripts.Gameplay.Dragon.DragonEventCleanupSystem>(BindType.Game);
            BindSystem<ReelSlotsInitSystem>(BindType.Game);
            BindSystem<StartBlockMoveOnClickSystem>(BindType.Game);
            BindSystem<BlockPathMoveSystem>(BindType.Game);
            BindSystem<AssignReelToFirstEmptySlotSystem>(BindType.Game);
            BindSystem<DragonAnimationSystem>(BindType.Game);
            BindSystem<AutoWinSystem>(BindType.Game);
            BindSystem<ReelWindSystem>(BindType.Game);
            BindSystem<ReelSlotSyncViewSystem>(BindType.Game);
            BindSystem<BlockClickEventCleanupSystem>(BindType.Game);
        }

        private void BindSystem<T>(BindType bindType)
        {
            var type = typeof(T);

            if (bindType == BindType.Game)
            {
                _gameplaySystemsTypes.Add(type);
            }
            else
            {
                _collisionSystemsTypes.Add(type);
            }

            // Bind only once per type (allows adding same system multiple times to pipeline)
            if (!_boundSystemTypes.Contains(type))
            {
                _boundSystemTypes.Add(type);
            }
        }

        private enum BindType
        {
            Game,
            Collision
        }

        private EcsSystems CreateEcsSystems(EcsWorld world, List<Type> systemsTypes)
        {
            var ecsSystems = new EcsSystems(world);
            for (var i = 0; i < systemsTypes.Count; i++)
            {
                var type = systemsTypes[i];
                if (!typeof(IEcsSystem).IsAssignableFrom(type))
                {
                    Debug.LogError($"ECS system type does not implement IEcsSystem: {type.FullName}");
                    continue;
                }

                IEcsSystem instance;
                instance = TryCreateSystem(type) ?? (IEcsSystem)Activator.CreateInstance(type);

                ecsSystems.Add(instance);
            }

            return ecsSystems;
        }

        private IEcsSystem TryCreateSystem(Type type)
        {
            if (_gameContext == null)
            {
                return null;
            }

            return (IEcsSystem)Activator.CreateInstance(type, _gameContext);
        }

        public void InitEcsGame()
        {
            //_gamePlaySubContainer.BindInstance(someBinds);
            SetupLevel();

            var scaleColors = _dragonScaleColors;
            List<GameContext.DragonScaleColorSlot> generatedSlots = null;
            var generatedTurns = 0;
            if (_blocks != null && _blocks.Length > 0)
            {
                var tutorialBlock = ResolveTutorialBlock();

                // WoolCrush BoxPainterSystem: цвета блоков (переопределяют случайный цвет из Awake).
                if (_blockColors != null && _blockColors.Enabled)
                {
                    BlockColorPainter.Paint(_blocks, _blockColors);
                }

                // WoolCrush DragonPainterSystem: порядок цветов дракона по симуляции разбора поля.
                if (_dragonColors != null && _dragonColors.Enabled)
                {
                    generatedSlots = DragonColorGenerator.Generate(_blocks, tutorialBlock, _dragonColors, out generatedTurns);
                }
            }

            if (generatedSlots != null)
            {
                for (var i = 0; i < _blocks.Length; i++)
                {
                    if (_blocks[i] != null)
                    {
                        _blocks[i].ApplyVisual();
                    }
                }

                _dragonBodySegmentsCount = Mathf.Max(0, generatedTurns);
                scaleColors = generatedSlots.ToArray();
            }
            else if (_blocks != null && _blocks.Length > 0)
            {
                var tutorialBlock = ResolveTutorialBlock();

                var totalTurns = 0;
                var slots = new List<GameContext.DragonScaleColorSlot>(_blocks.Length);
                var tutorialSlotIndex = -1;
                for (var i = 0; i < _blocks.Length; i++)
                {
                    if (_blocks[i] == null)
                    {
                        continue;
                    }

                    var turns = Mathf.Max(0, _blocks[i].Turns);
                    totalTurns += turns;
                    _blocks[i].ApplyVisual();

                    if (turns > 0)
                    {
                        if (tutorialBlock != null && _blocks[i] == tutorialBlock)
                        {
                            tutorialSlotIndex = slots.Count;
                        }

                        slots.Add(new GameContext.DragonScaleColorSlot
                        {
                            Type = _blocks[i].Type,
                            Count = turns,
                            ColorOffset = _blocks[i].ColorOffset
                        });
                    }
                }

                // Туториал: первые секции дракона должны быть цвета блока,
                // на который указывает палец, в количестве, равном объёму
                // (Turns) этого блока. Для этого ставим его слот первым —
                // GetColorSlot раскрашивает первые Count чешуек по slots[0].
                if (tutorialSlotIndex > 0)
                {
                    var tutorialSlot = slots[tutorialSlotIndex];
                    slots.RemoveAt(tutorialSlotIndex);
                    slots.Insert(0, tutorialSlot);
                }
                else if (tutorialSlotIndex < 0 && tutorialBlock != null)
                {
                    var turns = Mathf.Max(0, tutorialBlock.Turns);
                    if (turns > 0)
                    {
                        slots.Insert(0, new GameContext.DragonScaleColorSlot
                        {
                            Type = tutorialBlock.Type,
                            Count = turns,
                            ColorOffset = tutorialBlock.ColorOffset
                        });
                        totalTurns += turns;
                    }
                }

                _dragonBodySegmentsCount = Mathf.Max(0, totalTurns);
                scaleColors = slots.ToArray();
            }

            if (_spawnProgressively)
            {
                if (_dragonInitialHeadDistance < 0f)
                {
                    _dragonInitialHeadDistance = 0f;
                }
            }
            else if (_dragonInitialHeadDistance <= 0f)
            {
                _dragonInitialHeadDistance = (_dragonBodySegmentsCount + 1) * _dragonSegmentSpacing;
            }

            _gameContext = new Playeble.Scripts.Gameplay.Dragon.GameContext(
                _dragonPath,
                _dragonRoot,
                _dragonHeadPrefab,
                _dragonBodyPrefab,
                _dragonTailPrefab,
                _dragonBodySegmentsCount,
                _dragonSegmentSpacing,
                _dragonHeadSpeed,
                _dragonInitialHeadDistance,
                scaleColors,
                _blocks,
                _fieldBordersOffset,
                _reelSlots,
                _spoolSpriteConfig,
                _windSecondsPerScale,
                _dragonRebukeDuration,
                _dragonVariableAccelerationSettings,
                _blockMoveSpeed,
                _dragonBreathConfig,
                _worldCamera,
                _uiCanvas,
                _windZoneLine,
                _blockCollisionEffectPrefab,
                _blockCollisionEffectLifetime,
                _blockCollisionEffectOffset,
                _dragonPullCurve,
                _blockReboundCurve,
                _blockReboundSpeedMultiplier,
                _ambient != null ? _ambient.GetComponent<Playeble.Scripts.Gameplay.Audio.GameAudio>() : null);

            _gameContext.GameEnd += GameEnd;
            _gameContext.BoostedWindSecondsPerScale = _boostedWindSecondsPerScale;
            _gameContext.WindZoneHeight01 = Mathf.Clamp01(_windZonePercent / 100f);
            _gameContext.Kitten = _kitten != null
                ? _kitten
                : FindObjectOfType<Playeble.Scripts.Gameplay.Kitten.KittenView>();

            // WoolCrush SplineRebuilder: fit the path (and the kitten at its end) to the track image for this screen.
            _dragonPathFitter = Playeble.Scripts.Gameplay.Dragon.DragonPathUiFitter.Create(_dragonPath, _dragonTrack, _worldCamera);
            if (_dragonPathFitter != null)
            {
                if (_gameContext.Kitten != null)
                {
                    _dragonPathFitter.AddFollower(_gameContext.Kitten.transform);
                }

                _dragonPathFitter.Refit();
            }
            
            var configGame = new EcsWorld.Config
            {
                Entities = 4096,
                RecycledEntities = 4096,
                Pools = 4096,
                Filters = 4096,
                PoolDenseSize = 4096,
                PoolRecycledSize = 4096,
                EntityComponentsSize = 8,
            };

            var configPhysics = new EcsWorld.Config
            {
                Entities = 16328,
                RecycledEntities = 16328,
                Pools = 128,
                Filters = 128,
                PoolDenseSize = 128,
                PoolRecycledSize = 128,
                EntityComponentsSize = 4,
            };

            _worldGame = new EcsWorld(configGame);
            _worldPhysics = new EcsWorld(configPhysics);

            _gameplaySystems = CreateEcsSystems(_worldGame, _gameplaySystemsTypes);
            _collisionSystems = CreateEcsSystems(_worldPhysics, _collisionSystemsTypes);

            _gameplaySystems.Init();
            _collisionSystems.Init();
            IsActive = true;
            IsPaused = false;
        }

        /// <summary>
        /// Получает ECS мир для доступа к данным боя
        /// </summary>
        public EcsWorld GetWorld()
        {
            return _worldGame;
        }

        private void SetupLevel()
        {
        }

#if UNITY_EDITOR
        public void EditorSetBlocks(DragonColorBlock[] blocks)
        {
            _blocks = blocks;
        }
#endif


        public void Update()
        {
            if (_gameFinished)
            {
                TickEndScreen();
                return;
            }
            
            UpdateFingerPosition();
            UpdateDragonPathFit();

            if (!IsPaused)
            {
                if (IsActive)
                {
                    _gameplaySystems?.Run();
                    _collisionSystems?.Run();
                }
            }

            _time += Time.deltaTime;
            if (!_alreadyPaused && _time > _delayBeforePause)
            {
                IsPaused = true;
                _startScreen.gameObject.SetActive(true);
            }
            
            if (Input.touchCount > 0)
            {
                StartAmbientOnce();
                IsPaused = false;
                _startScreen.gameObject.SetActive(false);
                _alreadyPaused = true;
            }
            if (Input.GetMouseButtonDown(0))
            {
                StartAmbientOnce();
                IsPaused = false;
                _startScreen.gameObject.SetActive(false);
                _alreadyPaused = true;
            }
        }

        private void UpdateDragonPathFit()
        {
            if (_dragonPathFitter == null)
            {
                return;
            }

            // The canvas can settle or be resized by the ad container at any time: re-fit whenever the measured
            // canvas scale or the track anchor changed.
            _dragonPathFitter.FitIfChanged();
        }

        private void StartAmbientOnce()
        {
            if (_ambient == null || _ambient.isPlaying)
            {
                return;
            }

            _ambient.Play();

            // В WoolCrush звук появления дракона идёт на старте уровня.
            // В плейбле звук возможен только после первого тапа, поэтому здесь.
            if (!_dragonEntrancePlayed && _gameContext != null)
            {
                _dragonEntrancePlayed = true;
                _gameContext.PlaySfx(Playeble.Scripts.Gameplay.Audio.SfxType.DragonEntrance);
            }
        }

        private void GameEnd()
        {
            if (_ambient != null)
            {
                _ambient.Stop();
            }

            IsPaused = true;
            _gameFinished = true;
            _endScreenTimer = _endScreenDelay;
            TickEndScreen();
        }

        private void TickEndScreen()
        {
            if (_endScreenTimer < 0f)
            {
                return;
            }

            _endScreenTimer -= Time.deltaTime;
            if (_endScreenTimer <= 0f || _endScreenDelay <= 0f)
            {
                _endScreenTimer = -1f;
                _endScreenView.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Tutorial hand: pinned to the target block every frame and sized like the blocks on every screen.
        /// The blocks are drawn by the orthographic world camera, so their size and their distance from the
        /// screen centre are a fixed share of the screen height. The hand lives on a scaled canvas whose units
        /// change with the aspect (Expand / match-width scalers shrink the UI on narrow screens), so its size and
        /// offset, authored at the reference resolution, are multiplied by canvas height / reference height.
        /// </summary>
        private void UpdateFingerPosition()
        {
            if (_clickHand == null)
            {
                return;
            }

            if (_clickHandRect == null)
            {
                _clickHand.position = _fingerStartPosition + _fingerOffsetPosition;
                return;
            }

            var uiScale = GetFingerUiScale();
            // Size and offset shrink together, i.e. the hand scales around the pointed spot.
            var handScale = uiScale * _fingerScale;
            var offset = new Vector2(_fingerOffsetPosition.x, _fingerOffsetPosition.y) * handScale;
            _clickHandRect.sizeDelta = _fingerBaseSize * handScale;

            Vector2 anchored;
            if (_fingerTargetBlock != null && TryGetFingerAnchoredPosition(_fingerTargetBlock.position, out anchored))
            {
                _clickHandRect.anchoredPosition = anchored + offset;
                return;
            }

            // No target block: the authored spot relative to the screen centre, scaled the same way as the blocks.
            _clickHandRect.anchoredPosition = _fingerStartAnchoredPosition * uiScale + offset;
        }

        /// <summary>Canvas units now / canvas units at the reference resolution, in terms of screen height.</summary>
        private float GetFingerUiScale()
        {
            if (_fingerScalerRect == null)
            {
                return 1f;
            }

            var height = _fingerScalerRect.rect.height;
            return height > 0.0001f ? height / _fingerReferenceHeight : 1f;
        }

        /// <summary>The hand's anchoredPosition that puts its pivot over the given world point.</summary>
        private bool TryGetFingerAnchoredPosition(Vector3 worldPoint, out Vector2 anchored)
        {
            anchored = default(Vector2);
            var worldCamera = _worldCamera != null ? _worldCamera : Camera.main;
            var parent = _clickHandRect.parent as RectTransform;
            if (worldCamera == null || parent == null)
            {
                return false;
            }

            var canvas = _fingerCanvas != null ? _fingerCanvas : _uiCanvas;
            Camera canvasCamera = null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                canvasCamera = canvas.worldCamera != null ? canvas.worldCamera : worldCamera;
            }

            var screenPoint = (Vector2)worldCamera.WorldToScreenPoint(worldPoint);
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, canvasCamera, out local))
            {
                return false;
            }

            // anchoredPosition is measured from the anchor reference point, local points from the parent pivot.
            var anchor = (_clickHandRect.anchorMin + _clickHandRect.anchorMax) * 0.5f;
            var rect = parent.rect;
            anchored = local - new Vector2(rect.x + rect.width * anchor.x, rect.y + rect.height * anchor.y);
            return true;
        }
        
        private void ShowBootOverlay(string message)
        {
            if (_bootOverlay != null)
            {
                return;
            }

            _bootOverlay = new GameObject("BootOverlay");
            DontDestroyOnLoad(_bootOverlay);

            var canvas = _bootOverlay.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _bootOverlay.AddComponent<CanvasScaler>();
            _bootOverlay.AddComponent<GraphicRaycaster>();

            var textGo = new GameObject("BootOverlayText");
            textGo.transform.SetParent(_bootOverlay.transform, false);

            var text = textGo.AddComponent<Text>();
            text.text = message;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = 48;

            var rect = (RectTransform)text.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void OnDestroy()
        {
            Dispose();
        }

        public void Dispose()
        {
            _worldGame?.Destroy();
            _worldPhysics?.Destroy();
            _gameplaySystems?.Destroy();
            _collisionSystems?.Destroy();

            if (_bootOverlay != null)
            {
                Destroy(_bootOverlay);
                _bootOverlay = null;
            }

            IsActive = false;
        }
    }
}
