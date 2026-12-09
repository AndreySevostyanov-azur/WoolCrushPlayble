using System;
using UnityEngine;
using System.Collections;
using Random = UnityEngine.Random;

namespace AzurGames.Ballooons
{
    public sealed class Spawner : MonoBehaviour
    {
        public event System.Action<Balloon> BalloonSpawned;

        public SpawnConfig Config;
        public Camera Camera;

        private Colors? _last = null;

        private void Awake()
        {
            if (Camera == null)
                Camera = Camera.main;
        }

        private void Start()
        {
            StartCoroutine(SpawnAsync(Config));
        }

        private IEnumerator SpawnAsync(SpawnConfig config)
        {
            while (true)
            {
                float delay = Random.Range(config.Delays.x, config.Delays.y);
                yield return new WaitForSeconds(delay);
                Spawn(config.Balloons);
            }
        }

        private void Spawn(SpawnConfig.Data[] balloons)
        {
            for (int i = 0; i < balloons.Length; ++i)
            {
                if (balloons[i].Prefab.Color == _last)
                    balloons[i].Chance *= 0.5f;
            }
            
            System.Array.Sort(balloons, (a, b) => b.Chance.CompareTo(a.Chance));

            float weight = 0f;
            for (int i = 0; i < balloons.Length; ++i)
            {
                balloons[i].Chance += weight;
                weight = balloons[i].Chance;
            }

            float chance = Random.Range(0, weight);
            for (int i = 0; i < balloons.Length; ++i)
            {
                if (chance <= balloons[i].Chance)
                {
                    Balloon balloon = Instantiate(balloons[i].Prefab, GetRandomSpawnPosition(), Quaternion.identity);
                    _last = balloon.Color;
                    balloon.SetMaxHealth(balloons[i].Health);
                    BalloonSpawned?.Invoke(balloon);
                    return;
                }
            }
        }

        private Vector3 GetRandomSpawnPosition()
        {
            float viewportX = Random.value;
            float depth = Mathf.Abs(Camera.transform.position.z);
            Vector3 position = Camera.ViewportToWorldPoint(new Vector3(viewportX, 0f, depth));
            position.z = 0f;
            return position;
        }
    }
}
