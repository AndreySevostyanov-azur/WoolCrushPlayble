using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KittyJam
{
    [Serializable]
    public sealed class SparkBurst
    {
        [SerializeField] private ParticleSystem _sparks;
        [SerializeField] private Transform _origin;
        [SerializeField] private float _radius;
        [SerializeField] private int _count;
        [SerializeField] private float[] _times;
        [SerializeField] private Color[] _tints;

        private int _next;

        public SparkBurst(ParticleSystem sparks, Transform origin, float radius, int count, float[] times, Color[] tints)
        {
            _sparks = sparks;
            _origin = origin;
            _radius = radius;
            _count = count;
            _times = times;
            _tints = tints;
        }

        public void Tick(float elapsed)
        {
            while (_next < _times.Length && elapsed >= _times[_next])
            {
                Fire(_tints[_next]);
                _next++;
            }
        }

        private void Fire(Color tint)
        {
            var angle = Random.Range(0f, 2f * Mathf.PI);
            var distance = Random.Range(0f, _radius);
            var main = _sparks.main;
            main.startColor = tint;
            _sparks.transform.position = _origin.TransformPoint(new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, 0f));
            _sparks.Emit(_count);
        }
    }
}
