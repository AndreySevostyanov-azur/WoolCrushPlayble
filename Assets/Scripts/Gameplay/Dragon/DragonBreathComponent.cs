using UnityEngine;

namespace Playeble.Scripts.Gameplay.Dragon
{
    /// <summary>
    /// WoolCrush DragonAnimationData: состояние огня дракона и таймер текущей фазы.
    /// Лежит на сущности головы.
    /// </summary>
    public struct DragonBreathComponent
    {
        public float Timer;
        public DragonBreathState State;
    }

    /// <summary>
    /// WoolCrush DragonState без Killed (смерть ведёт DragonGameEndSystem) и без Damaged
    /// (в оригинале его вызывают только бустеры и продолжение после проигрыша).
    /// </summary>
    public enum DragonBreathState : byte
    {
        Run,
        Breath,
    }

    /// <summary>
    /// WoolCrush DragonProxy.Refresh: как каждое состояние отражается на аниматоре головы и частицах огня.
    /// Огонь гасится через ParticleSystem.Stop() — уже вылетевшие частицы догорают, как в оригинале.
    /// </summary>
    public static class DragonBreathView
    {
        private static readonly int FireId = Animator.StringToHash("Fire_On");

        public static void Apply(DragonHeadComponent head, DragonBreathState state)
        {
            switch (state)
            {
                case DragonBreathState.Run:
                    StopBreath(head);
                    break;

                case DragonBreathState.Breath:
                    if (head.DragonHeadAnimator != null)
                    {
                        head.DragonHeadAnimator.SetBool(FireId, true);
                    }

                    PlayBreath(head);
                    break;
            }
        }

        public static void StopBreath(DragonHeadComponent head)
        {
            if (head.DragonHeadAnimator != null)
            {
                head.DragonHeadAnimator.SetBool(FireId, false);
            }

            if (head.DragonFireParticles != null)
            {
                head.DragonFireParticles.Stop();
            }
        }

        private static void PlayBreath(DragonHeadComponent head)
        {
            if (head.DragonFireEffect != null && !head.DragonFireEffect.activeSelf)
            {
                head.DragonFireEffect.SetActive(true);
            }

            if (head.DragonFireParticles != null)
            {
                head.DragonFireParticles.Play();
            }
        }
    }
}
