using Leopotam.EcsLite;
using UnityEngine;
using Luna.Unity;
using Playeble.Scripts.Gameplay.Audio;
using Playeble.Scripts.Gameplay.Kitten;

namespace Playeble.Scripts.Gameplay.Dragon
{
    public sealed class DragonGameEndSystem : IEcsInitSystem, IEcsRunSystem
    {
        // Keeping ctor compatible with GameBootstrap injection.
        public DragonGameEndSystem(GameContext ctx)
        {
            _ctx = ctx;
        }

        public DragonGameEndSystem()
        {
        }

        private EcsWorld _world;
        private EcsFilter _reachedEndEventFilter;
        private EcsFilter _partsFilter;
        private EcsFilter _spawnProgressFilter;
        private EcsPool<DragonPart> _partPool;
        private EcsPool<DragonSpawnProgress> _progressPool;
        private EcsFilter _headsFilter;
        private EcsPool<DragonHeadComponent> _headPool;
        private readonly GameContext _ctx;
        private bool _gameEndedSent;

        public void Init(IEcsSystems systems)
        {
            _world = systems.GetWorld();
            _reachedEndEventFilter = _world.Filter<DragonReachedEndEvent>().End();
            _partsFilter = _world.Filter<DragonPart>().End();
            _spawnProgressFilter = _world.Filter<DragonSpawnProgress>().End();
            _partPool = _world.GetPool<DragonPart>();
            _progressPool = _world.GetPool<DragonSpawnProgress>();
            _headsFilter = _world.Filter<DragonHeadComponent>().End();
            _headPool = _world.GetPool<DragonHeadComponent>();
        }

        public void Run(IEcsSystems systems)
        {
            var kitten = _ctx != null ? _ctx.Kitten : null;
            var hasReachedEndEvent = _reachedEndEventFilter.GetEntitiesCount() > 0;

            // С котёнком проигрыш — когда у него кончились сердца (KittenSystem),
            // без котёнка — как раньше, сразу при достижении конца пути.
            var autoWinActive = _ctx != null && _ctx.AutoWinActive;
            var isLost = !autoWinActive && (kitten != null ? _ctx.KittenDead : hasReachedEndEvent);
            if (!_gameEndedSent && (isLost || HasAllBodyPartsUnwound()))
            {
                _gameEndedSent = true;
                if (isLost)
                {
                    if (kitten != null)
                    {
                        kitten.SetMood(KittenMood.Lost);
                        _ctx.PlaySfx(SfxType.FoxyDeath);
                    }
                    else
                    {
                        _ctx.PlaySfx(SfxType.DragonAttackStart);
                    }

                    _ctx.PlaySfx(SfxType.LevelLose);
                }
                else
                {
                    KillDragon();
                    if (kitten != null)
                    {
                        kitten.SetMood(KittenMood.Won);
                        _ctx.PlaySfx(SfxType.FoxySaved);
                    }

                    _ctx.PlaySfx(SfxType.LevelWin);
                }

                LifeCycle.GameEnded();
                _ctx.RiseGameEndAction();
            }
        }

        /// <summary>
        /// WoolCrush DeathAnimationSystem + DragonProxy(Killed): дракон смотан до хвоста —
        /// триггер "Death", огонь гаснет, проигрываются частицы смерти.
        /// </summary>
        private void KillDragon()
        {
            if (_ctx != null)
            {
                _ctx.DragonKilled = true;
                _ctx.DragonAttacking = false;
            }

            var entities = _headsFilter.GetRawEntities();
            var count = _headsFilter.GetEntitiesCount();
            for (var i = 0; i < count; i++)
            {
                var head = _headPool.Get(entities[i]);
                // DragonProxy.Refresh(Killed): триггер Death, огонь гаснет через Stop() (частицы догорают).
                if (head.DragonHeadAnimator != null)
                {
                    head.DragonHeadAnimator.SetTrigger("Death");
                }

                DragonBreathView.StopBreath(head);

                var death = head.DragonDeathEffect;
                if (death != null)
                {
                    if (!death.activeSelf)
                    {
                        death.SetActive(true);
                    }

                    var particles = death.GetComponent<ParticleSystem>();
                    if (particles != null)
                    {
                        particles.Play(true);
                    }
                }
            }
        }

        private bool HasAllBodyPartsUnwound()
        {
            if (_ctx == null)
            {
                return false;
            }

            if (_ctx.AutoWinActive)
            {
                return !HasAnyBodyPart();
            }

            if (_ctx.DragonBodySegmentsCount <= 0)
            {
                return false;
            }

            if (!HasSpawnedAllBodyAndTail())
            {
                return false;
            }

            return !HasAnyBodyPart();
        }

        private bool HasSpawnedAllBodyAndTail()
        {
            var expectedBodyCount = _ctx.DragonBodySegmentsCount;
            var entities = _spawnProgressFilter.GetRawEntities();
            var count = _spawnProgressFilter.GetEntitiesCount();
            var progressDense = _progressPool.GetRawDenseItems();
            var progressSparse = _progressPool.GetRawSparseItems();

            for (var i = 0; i < count; i++)
            {
                var e = entities[i];
                if (e < 0 || e >= progressSparse.Length)
                {
                    continue;
                }

                var idx = progressSparse[e];
                if (idx <= 0)
                {
                    continue;
                }

                var progress = progressDense[idx];
                if (progress.TailSpawned && progress.BodySpawned >= expectedBodyCount)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasAnyBodyPart()
        {
            var entities = _partsFilter.GetRawEntities();
            var count = _partsFilter.GetEntitiesCount();
            var partDense = _partPool.GetRawDenseItems();
            var partSparse = _partPool.GetRawSparseItems();
            for (var i = 0; i < count; i++)
            {
                var e = entities[i];
                if (e < 0 || e >= partSparse.Length)
                {
                    continue;
                }

                var idx = partSparse[e];
                if (idx <= 0)
                {
                    continue;
                }

                if (partDense[idx].Kind == DragonPartKind.Body)
                {
                    return true;
                }
            }

            return false;
        }
    }
}