using UnityEngine;
namespace AzurGames.Ballooons
{
    [CreateAssetMenu(fileName = "SO_ScoreConfig", menuName = "AzurGames/Ballooons/Scores")]
    public class ScoreConfig : ScriptableObject
    {
        public Data[] Datas;

        [System.Serializable]
        public class Data
        {
            public Colors Color;
            public float Score;
        }
    }
}
