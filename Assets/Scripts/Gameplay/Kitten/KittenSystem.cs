using Leopotam.EcsLite;
using Playeble.Scripts.Gameplay.Audio;
using Playeble.Scripts.Gameplay.Dragon;
using UnityEngine;

namespace Playeble.Scripts.Gameplay.Kitten
{
    /// <summary>
    /// Котёнок в конце пути дракона (WoolCrush: ThreatSystem + DamageAccumulationSystem +
    /// HealthRegenerationSystem + DangerZoneSystem + CheckLoseSystem + PetAnimationSystem).
    /// Дракон, подошедший на AttackRange, снимает HP; без атаки после паузы идёт регенерация.
    /// Проигрыш — когда опустело последнее сердце (GameContext.KittenDead).
    /// </summary>
    public sealed class KittenSystem : IEcsInitSystem, IEcsRunSystem
    {
        // ThreatSystem: голова дракона остановилась у барьера (конца пути) — тоже атака.
        private const float StopMargin = 0.05f;

        private readonly GameContext _ctx;

        private EcsWorld _world;
        private EcsFilter _heads;
        private EcsPool<DragonHeadMove> _headMovePool;

        private KittenView _view;
        private int _hearts;
        private float _hp;
        private float _regenTimer;
        private bool _attacking;

        public KittenSystem(GameContext ctx)
        {
            _ctx = ctx;
        }

        public KittenSystem()
        {
        }

        public void Init(IEcsSystems systems)
        {
            _world = systems.GetWorld();
            _heads = _world.Filter<DragonHeadMove>().End();
            _headMovePool = _world.GetPool<DragonHeadMove>();

            _view = _ctx != null ? _ctx.Kitten : null;
            if (_view == null)
            {
                return;
            }

            _hearts = Mathf.Max(1, _view.MaxHearts);
            _hp = _view.HpPerHeart;
            _view.SetCamera(_ctx.WorldCamera);
            _view.SetupHealth(_hearts);
            _view.SetHealth(_hearts, 1f);
            _view.SetMood(KittenMood.Idle);
        }

        public void Run(IEcsSystems systems)
        {
            if (_view == null || _ctx.KittenDead || _ctx.DragonPath == null)
            {
                return;
            }

            var dt = Time.deltaTime;
            var pathLength = _ctx.DragonPath.PathLength;
            var stopDistance = pathLength - _ctx.DragonStopRemaining;
            if (stopDistance < 0f)
            {
                stopDistance = 0f;
            }

            var dangerDistance = pathLength * _view.DangerZonePercent * 0.01f;
            var attacking = false;
            var endangered = false;

            var heads = _heads.GetRawEntities();
            var headCount = _heads.GetEntitiesCount();
            var moveDense = _headMovePool.GetRawDenseItems();
            var moveSparse = _headMovePool.GetRawSparseItems();
            for (var i = 0; i < headCount; i++)
            {
                var e = heads[i];
                if (e < 0 || e >= moveSparse.Length)
                {
                    continue;
                }

                var idx = moveSparse[e];
                if (idx <= 0)
                {
                    continue;
                }

                // Котёнок стоит на 100% пути (единственная веха MilestoneData(100) в оригинале).
                var distance = moveDense[idx].Distance;
                if (Mathf.Abs(stopDistance - distance) <= StopMargin || distance + _view.AttackRange >= pathLength)
                {
                    attacking = true;
                }

                if (distance >= dangerDistance)
                {
                    endangered = true;
                }
            }

            if (attacking && !_attacking)
            {
                // AnimationSyncSystem: звук начала атаки — один раз на каждый заход дракона.
                _ctx.PlaySfx(SfxType.DragonAttackStart);
            }

            _attacking = attacking;
            _ctx.DragonAttacking = attacking;

            if (attacking)
            {
                _regenTimer = 0f;
                _hp -= _view.AttackDamagePerSecond * dt;
                if (_hp <= 0f && _hearts > 1)
                {
                    _hp = _view.HpPerHeart;
                    _hearts--;
                }
            }
            else
            {
                _regenTimer += dt;
                if (_regenTimer >= _view.RegenDelay && _hp < _view.HpPerHeart)
                {
                    _hp = Mathf.Min(_hp + _view.RegenRate * dt, _view.HpPerHeart);
                }
            }

            if (_hp < 0f)
            {
                _hp = 0f;
            }

            _view.SetHealth(_hearts, _hp / _view.HpPerHeart);

            if (_hearts <= 1 && _hp <= 0f)
            {
                _ctx.KittenDead = true;
                return;
            }

            _view.SetMood(attacking ? KittenMood.Cry : endangered ? KittenMood.Endangered : KittenMood.Idle);
        }
    }
}
