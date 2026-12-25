using UnityEngine;

namespace KittyJam
{
    public sealed class Trumpet : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _root;
        [SerializeField] private SparkBurst[] _bursts;

        private float _elapsed = -1f;

        public void Bind(ParticleSystem root, SparkBurst[] bursts)
        {
            _root = root;
            _bursts = bursts;
        }

        public void Play()
        {
            _root.Play(true);
            _elapsed = 0f;
        }

        private void Update()
        {
            if (_elapsed < 0f)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            for (var i = 0; i < _bursts.Length; i++)
            {
                _bursts[i].Tick(_elapsed);
            }
        }
    }
}
