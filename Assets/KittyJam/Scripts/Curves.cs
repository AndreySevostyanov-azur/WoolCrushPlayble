using UnityEngine;

namespace KittyJam
{
    public static class Curves
    {
        public static readonly AnimationCurve RingScale = Build(0f, 0f, 3.62f, 0.804f, 1.099f, -0.069f, 1f, 1f, -1.078f);
        public static readonly AnimationCurve RingDrop = Build(0f, 1f, 0.03f, 1f, 0f, -3.09f);
        public static readonly AnimationCurve CounterAppear = Build(0f, 0f, 0f, 0.6f, 0f, 0f, 1f, 1f, 0f);
        public static readonly AnimationCurve CounterBounceX = Build(0f, 0f, 0f, 0.32f, 0.12f, 0f, 0.68f, -0.03f, 0f, 1f, 0f, 0f);
        public static readonly AnimationCurve CounterBounceY = Build(0f, 0f, 0f, 0.3f, 0.15f, 0f, 0.65f, -0.04f, 0f, 1f, 0f, 0f);
        public static readonly AnimationCurve LockedTapXz = Build(0f, 0f, 7.55f, 0.3f, 1f, 0f, 0.75f, -0.5f, -1.77f, 1f, 0f, 0f);
        public static readonly AnimationCurve LockedTapY = Build(0f, 0f, -9.08f, 0.3f, -1f, 0f, 0.75f, 0.5f, -1.77f, 1f, 0f, 0f);
        public static readonly AnimationCurve EaseOut = Build(0f, 0f, 2f, 1f, 1f, 0f);
        public static readonly AnimationCurve BannerStretch = Build(0f, 0.799f, 0.513f, 1f, 1f, -0.372f);
        public static readonly AnimationCurve DangerFlash = Build(0f, 0f, 0f, 0.49f, 0.806f, 0f, 1f, 0f, 0f);
        public static readonly AnimationCurve LimitLineDrop = Build(0f, 0f, 0f, 1f, 1f, 3f);
        public static readonly AnimationCurve Pull = Build(0.43611145f, -0.00476f, 0f, 1f, 1f, 2f);

        private static AnimationCurve Build(params float[] values)
        {
            var keys = new Keyframe[values.Length / 3];
            for (var i = 0; i < keys.Length; i++)
            {
                keys[i] = new Keyframe(values[i * 3], values[i * 3 + 1], values[i * 3 + 2], values[i * 3 + 2]);
            }

            return new AnimationCurve(keys);
        }
    }
}
