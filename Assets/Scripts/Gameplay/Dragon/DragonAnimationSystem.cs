using Leopotam.EcsLite;
using UnityEngine;

namespace Playeble.Scripts.Gameplay.Dragon
{
    /// <summary>
    /// WoolCrush DragonAnimationSystem + AnimationSyncSystem (только огонь и анимация головы):
    /// - когда дракон дошёл до котёнка (атакует) — огонь без перерыва;
    /// - в стартовой зоне ускорения не дышит; после неё дышит Duration, затем пауза Cooldown
    ///   (первый выдох сразу после выхода из стартовой зоны, таймер к этому времени уже истёк).
    /// Состояния Damaged нет: в оригинале его включает только RebukeData — откат дракона к границе ускорения
    /// от ракеты, щита, дебаффа или при продолжении после проигрыша. Смотка секции его не вызывает
    /// (DragonRebukeState плейбла — это стягивание тела после смотки, другое), а бустеров в плейбле нет.
    /// </summary>
    public class DragonAnimationSystem : IEcsInitSystem, IEcsRunSystem
    {
        private readonly GameContext _gameContext;

        private EcsWorld _world;
        private EcsFilter _headFilter;
        private EcsPool<DragonHeadComponent> _headPool;
        private EcsPool<DragonBreathComponent> _breathPool;
        private EcsPool<DragonHeadMove> _headMovePool;
        private EcsPool<SplinePathRef> _pathPool;

        public DragonAnimationSystem(GameContext gameContext)
        {
            _gameContext = gameContext;
        }

        public void Init(IEcsSystems systems)
        {
            _world = systems.GetWorld();
            _headPool = _world.GetPool<DragonHeadComponent>();
            _breathPool = _world.GetPool<DragonBreathComponent>();
            _headMovePool = _world.GetPool<DragonHeadMove>();
            _pathPool = _world.GetPool<SplinePathRef>();

            _headFilter = _world.Filter<DragonHeadComponent>().Inc<DragonHeadMove>().End();
        }

        public void Run(IEcsSystems systems)
        {
            // Убитый дракон больше не дышит огнём; гашение и смерть делает DragonGameEndSystem.
            if (_gameContext == null || _gameContext.DragonKilled)
            {
                return;
            }

            var config = _gameContext.DragonBreathConfig;
            if (config == null)
            {
                return;
            }

            var deltaTime = Time.deltaTime;
            var entities = _headFilter.GetRawEntities();
            var count = _headFilter.GetEntitiesCount();
            for (var i = 0; i < count; i++)
            {
                var entity = entities[i];
                if (!_breathPool.Has(entity))
                {
                    // Стартовое состояние оригинала: Run, таймер 0.
                    _breathPool.Add(entity);
                }

                var breath = _breathPool.Get(entity);
                var next = Tick(entity, breath, config, deltaTime);
                EcsUtils.SetComponent(_breathPool, entity, next);

                if (next.State != breath.State)
                {
                    DragonBreathView.Apply(_headPool.Get(entity), next.State);
                }
            }
        }

        private DragonBreathComponent Tick(int entity, DragonBreathComponent breath, global::Gameplay.DragonBreathConfig config, float deltaTime)
        {
            if (_gameContext.DragonAttacking)
            {
                breath.State = DragonBreathState.Breath;
                return breath;
            }

            var canBreath = !IsInStartZone(entity);
            breath.Timer -= deltaTime;
            if (breath.State != DragonBreathState.Run && (!canBreath || breath.Timer <= 0f))
            {
                breath.State = DragonBreathState.Run;
                breath.Timer = config.BreathInterval;
                return breath;
            }

            if (canBreath && breath.State != DragonBreathState.Breath && breath.Timer <= 0f)
            {
                breath.State = DragonBreathState.Breath;
                breath.Timer = config.BreathDuration;
            }

            return breath;
        }

        private bool IsInStartZone(int entity)
        {
            var settings = _gameContext.DragonVariableAccelerationSettings;
            if (settings == null || !_pathPool.Has(entity))
            {
                return false;
            }

            var path = _pathPool.Get(entity).Path;
            if (path == null)
            {
                return false;
            }

            return settings.IsInStartZone(_headMovePool.Get(entity).Distance, path.PathLength);
        }
    }
}
