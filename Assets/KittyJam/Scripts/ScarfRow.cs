using UnityEngine;

namespace KittyJam
{
    public sealed class ScarfRow
    {
        public int Color;
        public float Distance;
        public float Gap;
        public float Pull = -1f;
        public bool Reachable;
        public bool Skipped;
        public Transform View;
        public KittyMaterial Body;
        public Vector3 Position;
        public Vector3 Side;

        public bool IsTail => View == null;
        public bool IsPulled => Pull >= 0f;
    }
}
