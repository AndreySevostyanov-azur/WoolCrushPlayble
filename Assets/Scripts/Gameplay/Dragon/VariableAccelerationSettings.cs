using UnityEngine;

namespace Playeble.Scripts.Gameplay.Dragon
{
    [CreateAssetMenu(menuName = "Playable/Dragon/Variable Acceleration", fileName = "DragonVariableAccelerationSettings")]
    public sealed class VariableAccelerationSettings : ScriptableObject
    {
        [Header("Start zone (как в WoolCrush)")]
        [Tooltip("Скорость в начале пути, % от базовой")]
        [Min(0f)] [SerializeField] private float _startingMultiplierPercent = 600f;
        [Tooltip("До какой доли пути действует стартовая скорость, % от длины пути")]
        [Range(0f, 100f)] [SerializeField] private float _startingThresholdPercent = 50f;

        [Header("Finish zone")]
        [Tooltip("Скорость в конце пути, % от базовой")]
        [Min(0f)] [SerializeField] private float _finishingMultiplierPercent = 50f;
        [Tooltip("С какой доли пути действует замедление, % от длины пути")]
        [Range(0f, 100f)] [SerializeField] private float _finishingThresholdPercent = 87f;

        [Header("Gradual acceleration")]
        [Tooltip("Множитель скорости, когда поле пустое, % (100 = без ускорения)")]
        [Min(0f)] [SerializeField] private float _gradualMaxPercent = 130f;

        [Header("Hard stop")]
        [Min(0f)] [SerializeField] private float _endStopDistance = 1f;

        public float EndStopDistance => _endStopDistance;

        /// <summary>WoolCrush AccelerationModes.Start: голова ещё не прошла стартовый порог пути.</summary>
        public bool IsInStartZone(float distance, float pathLength)
        {
            return pathLength > 0.0001f && distance < pathLength * _startingThresholdPercent * 0.01f;
        }

        public float EvaluateSpeed(float baseSpeed, float distance, float pathLength, float boardRemaining01, float stopRemaining)
        {
            if (baseSpeed < 0f) baseSpeed = 0f;
            if (pathLength <= 0.0001f)
            {
                return baseSpeed;
            }

            distance = Mathf.Clamp(distance, 0f, pathLength);
            if (stopRemaining > 0f && pathLength - distance <= stopRemaining)
            {
                return 0f;
            }

            var zoneMultiplier = 1f;
            if (distance < pathLength * _startingThresholdPercent * 0.01f)
            {
                zoneMultiplier = _startingMultiplierPercent * 0.01f;
            }
            else if (distance >= pathLength * _finishingThresholdPercent * 0.01f)
            {
                zoneMultiplier = _finishingMultiplierPercent * 0.01f;
            }

            var gradual = Mathf.Lerp(_gradualMaxPercent * 0.01f, 1f, Mathf.Clamp01(boardRemaining01));
            return baseSpeed * zoneMultiplier * gradual;
        }
    }
}
