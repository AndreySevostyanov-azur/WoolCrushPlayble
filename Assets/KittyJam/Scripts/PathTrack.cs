using System;
using UnityEngine;

namespace KittyJam
{
    [Serializable]
    public sealed class PathTrack
    {
        public Vector3[] Points = new Vector3[0];
        public Vector3[] Tangents = new Vector3[0];
        public float[] Lengths = new float[0];

        public float Total => Lengths.Length > 0 ? Lengths[Lengths.Length - 1] : 0f;

        public void Evaluate(float distance, out Vector3 position, out Vector3 tangent)
        {
            var last = Points.Length - 1;
            if (distance <= 0f)
            {
                position = Points[0] + Tangents[0] * distance;
                tangent = Tangents[0];
                return;
            }

            if (distance >= Total)
            {
                position = Points[last] + Tangents[last] * (distance - Total);
                tangent = Tangents[last];
                return;
            }

            var low = 0;
            var high = last;
            while (high - low > 1)
            {
                var middle = (low + high) / 2;
                if (Lengths[middle] <= distance)
                {
                    low = middle;
                }
                else
                {
                    high = middle;
                }
            }

            var ratio = (distance - Lengths[low]) / Mathf.Max(0.0001f, Lengths[high] - Lengths[low]);
            position = Vector3.Lerp(Points[low], Points[high], ratio);
            tangent = Vector3.Lerp(Tangents[low], Tangents[high], ratio).normalized;
        }
    }
}
