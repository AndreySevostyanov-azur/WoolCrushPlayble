using System.Collections.Generic;
using UnityEngine;

namespace AzurGames.Ballooons
{
    [CreateAssetMenu(fileName = "SO_SpawnConfig", menuName = "AzurGames/Ballooons/Spawn")]
    public sealed class SpawnConfig : ScriptableObject
    {
        public Vector2 Delays;
        public Data[] Balloons;
        
        
        [System.Serializable]
        public sealed class Data
        {
            public int Health;
            public float Chance;
            public Balloon Prefab;
        }
    }
}
