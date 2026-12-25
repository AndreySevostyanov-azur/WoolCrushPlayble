using System;
using Cinemachine;
using AzurGames.Wool.Gameplay;
using Gameplay;
using UnityEngine;
using UnityEngine.UI;
using Playeble.Scripts.Gameplay;
using Playeble.Scripts.Gameplay.Audio;
using Playeble.Scripts.Gameplay.Kitten;

namespace Playeble.Scripts.Gameplay.Dragon
{
    public sealed class GameContext
    {
        public CinemachinePath DragonPath { get; }
        public Transform DragonRoot { get; }

        public DragonHeadView DragonHeadPrefab { get; }
        public GameObject DragonBodyPrefab { get; }
        public GameObject DragonTailPrefab { get; }

        public int DragonBodySegmentsCount { get; }
        public float DragonSegmentSpacing { get; }
        public float DragonHeadSpeed { get; }
        public float DragonInitialHeadDistance { get; }

        public DragonScaleColorSlot[] ScaleColors { get; }

        public DragonColorBlock[] Blocks { get; }
        public float FieldBordersOffset { get; }
        public SlotView[] ReelSlots { get; }
        public SpoolSpriteConfig SpoolSpriteConfig { get; }
        public float WindSecondsPerScale { get; }
        public float DragonRebukeDuration { get; }
        public VariableAccelerationSettings DragonVariableAccelerationSettings { get; }
        public DragonBreathConfig DragonBreathConfig { get; }
        public float BlockMoveSpeed { get; }

        public Camera WorldCamera { get; }
        public Canvas UiCanvas { get; }
        public RectTransform WindZoneLine { get; }

        public GameObject BlockCollisionEffectPrefab { get; }
        public float BlockCollisionEffectLifetime { get; }
        public Vector3 BlockCollisionEffectOffset { get; }

        public HermiteCurve DragonPullCurve { get; }
        public HermiteCurve BlockReboundCurve { get; }
        public Vector2 BlockReboundSpeedMultiplier { get; }
        public GameAudio Audio { get; }

        // Котёнок в конце пути (null — режим без котёнка: проигрыш при достижении конца).
        public KittenView Kitten { get; set; }
        // Дракон сейчас атакует котёнка (держит огонь включённым).
        public bool DragonAttacking { get; set; }
        // Последнее сердце котёнка опустело — проигрыш.
        public bool KittenDead { get; set; }
        // На поле не осталось блоков: смотка без зоны и ускоренная (WoolCrush AutomaticWinSystem).
        public bool AutoWinActive { get; set; }

        /// <summary>Дракон смотан целиком и проиграл анимацию смерти (WoolCrush KilledTag).</summary>
        public bool DragonKilled { get; set; }
        // WoolCrush UnwindConfig.BoostedUnwindDuration.
        public float BoostedWindSecondsPerScale { get; set; } = 0.2f;

        // WoolCrush UnwindConfig.NoBoostThreshold (Basic 1): a scale is unwound only while its centre is below
        // this share of the screen height (0 = bottom, 1 = top).
        public float WindZoneHeight01 { get; set; } = 0.89f;

        // WoolCrush UnwindConfig.BordersThreshold: the scale centre must lie within [1 - t, t] of the screen width.
        public float WindZoneBorders01 { get; set; } = 0.988f;

        /// <summary>
        /// How far before the path end the head stops. WoolCrush DragonSpawnSystem: BarrierData = path length - attack range,
        /// so the dragon stops exactly where it starts attacking the kitten. Without a kitten: the hard-stop setting.
        /// </summary>
        public float DragonStopRemaining
        {
            get
            {
                if (Kitten != null)
                {
                    return Mathf.Max(0f, Kitten.AttackRange);
                }

                var settings = DragonVariableAccelerationSettings;
                return settings != null ? Mathf.Max(0f, settings.EndStopDistance) : 0f;
            }
        }

        public float GetWindZoneScreenHeight01()
        {
            return ToScreenHeightFraction(WorldCamera, UiCanvas, WindZoneHeight01);
        }

        public static float ToScreenHeightFraction(Camera camera, Canvas canvas, float referenceHeightFraction)
        {
            if (camera == null || canvas == null)
            {
                return referenceHeightFraction;
            }

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize
                || scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.Expand)
            {
                return referenceHeightFraction;
            }

            var width = camera.pixelWidth;
            var height = camera.pixelHeight;
            var reference = scaler.referenceResolution;
            if (width <= 0 || height <= 0 || reference.x <= 0f || reference.y <= 0f)
            {
                return referenceHeightFraction;
            }

            var referenceAspect = reference.x / reference.y;
            var stretch = Mathf.Max(1f, referenceAspect / (width / (float)height));
            return 0.5f + (referenceHeightFraction - 0.5f) / stretch;
        }
        public Action GameEnd;

        public GameContext(
            CinemachinePath dragonPath,
            Transform dragonRoot,
            DragonHeadView dragonHeadPrefab,
            GameObject dragonBodyPrefab,
            GameObject dragonTailPrefab,
            int dragonBodySegmentsCount,
            float dragonSegmentSpacing,
            float dragonHeadSpeed,
            float dragonInitialHeadDistance,
            DragonScaleColorSlot[] scaleColors,
            DragonColorBlock[] blocks,
            float fieldBordersOffset,
            SlotView[] reelSlots,
            SpoolSpriteConfig spoolSpriteConfig,
            float windSecondsPerScale,
            float dragonRebukeDuration,
            VariableAccelerationSettings dragonVariableAccelerationSettings,
            float blockMoveSpeed,
            DragonBreathConfig dragonBreathConfig,
            Camera worldCamera,
            Canvas uiCanvas,
            RectTransform windZoneLine,
            GameObject blockCollisionEffectPrefab,
            float blockCollisionEffectLifetime,
            Vector3 blockCollisionEffectOffset,
            HermiteCurve dragonPullCurve,
            HermiteCurve blockReboundCurve,
            Vector2 blockReboundSpeedMultiplier,
            GameAudio audio)
        {
            Audio = audio;
            DragonPullCurve = dragonPullCurve;
            BlockReboundCurve = blockReboundCurve;
            BlockReboundSpeedMultiplier = blockReboundSpeedMultiplier;
            WorldCamera = worldCamera;
            UiCanvas = uiCanvas;
            WindZoneLine = windZoneLine;
            BlockCollisionEffectPrefab = blockCollisionEffectPrefab;
            BlockCollisionEffectLifetime = blockCollisionEffectLifetime;
            BlockCollisionEffectOffset = blockCollisionEffectOffset;
            DragonBreathConfig = dragonBreathConfig;
            DragonPath = dragonPath;
            DragonRoot = dragonRoot;
            DragonHeadPrefab = dragonHeadPrefab;
            DragonBodyPrefab = dragonBodyPrefab;
            DragonTailPrefab = dragonTailPrefab;
            DragonBodySegmentsCount = dragonBodySegmentsCount;
            DragonSegmentSpacing = dragonSegmentSpacing;
            DragonHeadSpeed = dragonHeadSpeed;
            DragonInitialHeadDistance = dragonInitialHeadDistance;

            ScaleColors = scaleColors;

            Blocks = blocks;
            FieldBordersOffset = fieldBordersOffset;
            ReelSlots = reelSlots;
            SpoolSpriteConfig = spoolSpriteConfig;
            WindSecondsPerScale = windSecondsPerScale;
            DragonRebukeDuration = dragonRebukeDuration;
            DragonVariableAccelerationSettings = dragonVariableAccelerationSettings;
            BlockMoveSpeed = blockMoveSpeed;
        }

        public void PlaySfx(SfxType type)
        {
            if (Audio != null)
            {
                Audio.Play(type);
            }
        }

        public void RiseGameEndAction()
        {
            GameEnd?.Invoke();
        }
        
        [System.Serializable]
        public struct DragonScaleColorSlot
        {
            public Colors Type;
            [Min(0)] public int Count;
            [Range(0, 9)] public int ColorOffset;
        }
    }
}
