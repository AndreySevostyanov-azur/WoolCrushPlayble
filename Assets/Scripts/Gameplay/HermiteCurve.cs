using System;
using UnityEngine;

namespace Playeble.Scripts.Gameplay
{
    [Serializable]
    public struct HermiteKey
    {
        public float Time;
        public float Value;
        public float Slope;

        public HermiteKey(float time, float value, float slope)
        {
            Time = time;
            Value = value;
            Slope = slope;
        }
    }

    [Serializable]
    public sealed class HermiteCurve
    {
        [SerializeField] private HermiteKey[] _keys;

        public HermiteCurve()
        {
        }

        public HermiteCurve(HermiteKey[] keys)
        {
            _keys = keys;
        }

        public float Evaluate(float t)
        {
            if (_keys == null || _keys.Length == 0)
            {
                return t;
            }

            var first = _keys[0];
            if (_keys.Length == 1 || t <= first.Time)
            {
                return first.Value;
            }

            var last = _keys[_keys.Length - 1];
            if (t >= last.Time)
            {
                return last.Value;
            }

            for (var i = 1; i < _keys.Length; i++)
            {
                if (t <= _keys[i].Time)
                {
                    return EvaluateSegment(_keys[i - 1], _keys[i], t);
                }
            }

            return last.Value;
        }

        private static float EvaluateSegment(HermiteKey a, HermiteKey b, float t)
        {
            var span = b.Time - a.Time;
            if (span <= 0.00001f)
            {
                return b.Value;
            }

            var u = (t - a.Time) / span;
            var u2 = u * u;
            var u3 = u2 * u;

            return (2f * u3 - 3f * u2 + 1f) * a.Value
                   + (u3 - 2f * u2 + u) * a.Slope * span
                   + (-2f * u3 + 3f * u2) * b.Value
                   + (u3 - u2) * b.Slope * span;
        }
    }
}
