using UnityEngine;

namespace AzurGames.Ballooons
{
    public sealed class ScoreKeeper : MonoBehaviour
    {
        public Spawner Spawner;
        public ScoreConfig Config;

        private float _score;

        private void OnEnable()
        {
            Spawner.BalloonSpawned += OnBalloonSpawned;
        }

        private void OnDisable()
        {
            Spawner.BalloonSpawned -= OnBalloonSpawned;
        }

        private void OnBalloonSpawned(Balloon balloon)
        {
            balloon.OnDeath += OnBalloonDead;
        }

        private void OnBalloonDead(Balloon balloon)
        {
            balloon.OnDeath -= OnBalloonDead;
            _score += Score(balloon);
            Debug.Log($"Score: {_score}");
            Destroy(balloon.gameObject);
        }

        private float Score(Balloon balloon)
        {
            Colors type = balloon.Color;
            for (var i = 0; i < Config.Datas.Length; ++i)
            {
                if (type == Config.Datas[i].Color)
                    return Config.Datas[i].Score;
            }

            return 0f;
        }
    }
}
