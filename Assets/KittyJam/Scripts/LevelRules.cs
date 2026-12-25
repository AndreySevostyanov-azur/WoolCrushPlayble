using System;
using UnityEngine;

namespace KittyJam
{
    [Serializable]
    public sealed class LevelRules
    {
        public int Seed = 7;
        public int ColorCount = 8;
        public int ChargesPerKitten = 10;
        public float NeighborRadius = 2.5f;

        public float RowLength = 0.4f;
        public float ScarfSpeed = 1f;
        public float LastKittenSpeed = 1.2f;
        public float StartSpeed = 6f;
        public float FinishSpeed = 0.35f;
        public float StartZoneEnd = 0.6f;
        public float FinishZoneStart = 0.86f;

        public float WindDuration = 0.3f;
        public float AutoWindDuration = 0.2f;
        public float LimitLine = 0.86f;
        public float SideMargin = 0.012f;

        public float KittenSpeed = 30f;
        public float ExitOffset = 0.81f;
        public float AnnihilationDuration = 2f;
        public float TutorialDelay = 2.7f;
    }
}
