using System.Collections.Generic;
using AzurGames.Wool.Gameplay;
using Leopotam.EcsLite;
using Playeble.Scripts.Gameplay.Audio;
using Playeble.Scripts.Gameplay.Dragon;
using Playeble.Scripts.Gameplay.Movements;
using UnityEngine;

namespace Playeble.Scripts.Gameplay.ReelSlots
{
    /// <summary>
    /// Авто-победа из WoolCrush (WinningSystem + AutomaticWinSystem + AutomatiSpoolSystem).
    /// Когда на поле не осталось блоков — включается GameContext.AutoWinActive: смотка идёт
    /// без зоны и быстрее (BoostedUnwindDuration). Когда и катушек в слотах не осталось,
    /// все оставшиеся секции дракона разматываются сами, одновременно.
    /// </summary>
    public sealed class AutoWinSystem : IEcsInitSystem, IEcsRunSystem
    {
        private struct AutoUnwind
        {
            public int Entity;
            public DragonScaleMarker Marker;
            public float Progress;
        }

        private readonly GameContext _ctx;
        private readonly List<AutoUnwind> _unwinding = new List<AutoUnwind>();

        private EcsWorld _world;
        private EcsFilter _blocks;
        private EcsFilter _slots;
        private EcsFilter _bodies;
        private EcsPool<BlockViewRef> _blockViewPool;
        private EcsPool<ReelSlotState> _slotStatePool;
        private EcsPool<DragonScaleMarkerRef> _markerPool;
        private EcsPool<DragonPart> _partPool;
        private EcsPool<DragonRebukeRequestEvent> _rebukeEventPool;
        private bool _hadBlocks;

        public AutoWinSystem(GameContext ctx)
        {
            _ctx = ctx;
        }

        public AutoWinSystem()
        {
        }

        public void Init(IEcsSystems systems)
        {
            _world = systems.GetWorld();
            _blockViewPool = _world.GetPool<BlockViewRef>();
            _slotStatePool = _world.GetPool<ReelSlotState>();
            _markerPool = _world.GetPool<DragonScaleMarkerRef>();
            _partPool = _world.GetPool<DragonPart>();
            _rebukeEventPool = _world.GetPool<DragonRebukeRequestEvent>();
            _blocks = _world.Filter<BlockViewRef>().Inc<BlockMoveData>().End();
            _slots = _world.Filter<ReelSlotState>().End();
            _bodies = _world.Filter<DragonScaleMarkerRef>().Inc<DragonPart>().End();
        }

        public void Run(IEcsSystems systems)
        {
            if (_ctx == null)
            {
                return;
            }

            if (!_ctx.AutoWinActive)
            {
                if (HasBlocksOnField())
                {
                    _hadBlocks = true;
                    return;
                }

                if (!_hadBlocks)
                {
                    return;
                }

                _ctx.AutoWinActive = true;
            }

            if (!HasBusySlot())
            {
                StartRemainingBodies();
            }

            TickUnwinding(Time.deltaTime);
        }

        private bool HasBlocksOnField()
        {
            var entities = _blocks.GetRawEntities();
            var count = _blocks.GetEntitiesCount();
            var viewDense = _blockViewPool.GetRawDenseItems();
            var viewSparse = _blockViewPool.GetRawSparseItems();
            for (var i = 0; i < count; i++)
            {
                var e = entities[i];
                if (e < 0 || e >= viewSparse.Length)
                {
                    continue;
                }

                var idx = viewSparse[e];
                if (idx <= 0)
                {
                    continue;
                }

                // Блоки без витков дракона не мешают победе.
                var block = viewDense[idx].Block;
                if (block != null && block.Turns > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasBusySlot()
        {
            var entities = _slots.GetRawEntities();
            var count = _slots.GetEntitiesCount();
            var stateDense = _slotStatePool.GetRawDenseItems();
            var stateSparse = _slotStatePool.GetRawSparseItems();
            for (var i = 0; i < count; i++)
            {
                var e = entities[i];
                if (e < 0 || e >= stateSparse.Length)
                {
                    continue;
                }

                var idx = stateSparse[e];
                if (idx > 0 && stateDense[idx].Status != SlotStates.Empty)
                {
                    return true;
                }
            }

            return false;
        }

        private void StartRemainingBodies()
        {
            var entities = _bodies.GetRawEntities();
            var count = _bodies.GetEntitiesCount();
            var markerDense = _markerPool.GetRawDenseItems();
            var markerSparse = _markerPool.GetRawSparseItems();
            var partDense = _partPool.GetRawDenseItems();
            var partSparse = _partPool.GetRawSparseItems();
            var duration = GetDuration();
            var started = false;

            for (var i = 0; i < count; i++)
            {
                var e = entities[i];
                if (e < 0 || e >= markerSparse.Length || e >= partSparse.Length)
                {
                    continue;
                }

                var markerIdx = markerSparse[e];
                var partIdx = partSparse[e];
                if (markerIdx <= 0 || partIdx <= 0)
                {
                    continue;
                }

                var part = partDense[partIdx];
                if (part.Kind != DragonPartKind.Body)
                {
                    continue;
                }

                var marker = markerDense[markerIdx].Value;
                if (marker == null || marker.IsUnwinding)
                {
                    continue;
                }

                marker.SetUnwinding(true);
                marker.SetCutout(1f);
                marker.PlayRemoveEffect();
                _unwinding.Add(new AutoUnwind { Entity = e, Marker = marker, Progress = 0f });
                RequestDragonPull(part.Index, duration);
                started = true;
            }

            if (started)
            {
                _ctx.PlaySfx(SfxType.DragonCoil);
            }
        }

        private void TickUnwinding(float dt)
        {
            if (_unwinding.Count == 0)
            {
                return;
            }

            var step = dt / GetDuration();
            for (var i = _unwinding.Count - 1; i >= 0; i--)
            {
                var item = _unwinding[i];
                if (item.Marker == null)
                {
                    _unwinding.RemoveAt(i);
                    continue;
                }

                item.Progress += step;
                if (item.Progress < 1f)
                {
                    item.Marker.SetCutout(1f - item.Progress);
                    _unwinding[i] = item;
                    continue;
                }

                item.Marker.SetCutout(0f);
                item.Marker.SetUnwinding(false);
                item.Marker.DestroyKeepingEffects();
                _world.DelEntity(item.Entity);
                _unwinding.RemoveAt(i);
            }
        }

        private float GetDuration()
        {
            return Mathf.Max(0.01f, _ctx.BoostedWindSecondsPerScale);
        }

        private void RequestDragonPull(int removedBodyIndex, float duration)
        {
            if (removedBodyIndex < 0)
            {
                return;
            }

            var rebukeEntity = _world.NewEntity();
            _rebukeEventPool.Add(rebukeEntity);
            var rebukeDense = _rebukeEventPool.GetRawDenseItems();
            var rebukeSparse = _rebukeEventPool.GetRawSparseItems();
            if (rebukeEntity < 0 || rebukeEntity >= rebukeSparse.Length)
            {
                return;
            }

            var rebukeIdx = rebukeSparse[rebukeEntity];
            if (rebukeIdx <= 0)
            {
                return;
            }

            var ev = rebukeDense[rebukeIdx];
            ev.RemovedBodyIndex = removedBodyIndex;
            ev.ShiftDistance = _ctx.DragonSegmentSpacing;
            ev.Duration = duration;
            rebukeDense[rebukeIdx] = ev;
        }
    }
}
