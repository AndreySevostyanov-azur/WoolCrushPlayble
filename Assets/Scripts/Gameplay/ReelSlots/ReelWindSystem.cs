using System.Collections.Generic;
using AzurGames.Wool.Gameplay;
using Leopotam.EcsLite;
using Playeble.Scripts.Gameplay.Dragon;
using UnityEngine;

namespace Playeble.Scripts.Gameplay.ReelSlots
{
    public sealed class ReelWindSystem : IEcsInitSystem, IEcsRunSystem
    {
        private readonly GameContext _ctx;
        private const float DisposeDuration = 0.12f;

        private EcsWorld _world;
        private EcsFilter _slots;
        private EcsFilter _scaleCandidates;
        private EcsPool<ReelSlotState> _statePool;
        private EcsPool<ReelSlotViewRef> _viewPool;
        private EcsPool<ReelSpoolData> _spoolPool;
        private EcsPool<ReelSpoolColor> _colorPool;
        private EcsPool<ReelWindState> _windPool;
        private EcsPool<DragonScaleMarkerRef> _markerPool;
        private EcsPool<DragonScaleColor> _scaleColorPool;
        private EcsPool<DragonScaleReachState> _reachStatePool;
        private EcsPool<DragonPathPosition> _pathPositionPool;
        private EcsPool<DragonPart> _partPool;
        private EcsPool<DragonRebukeRequestEvent> _rebukeEventPool;
        private readonly List<SlotCandidate> _slotCandidates = new List<SlotCandidate>(8);

        public ReelWindSystem(GameContext ctx)
        {
            _ctx = ctx;
        }

        public ReelWindSystem()
        {
        }

        public void Init(IEcsSystems systems)
        {
            _world = systems.GetWorld();
            _statePool = _world.GetPool<ReelSlotState>();
            _viewPool = _world.GetPool<ReelSlotViewRef>();
            _spoolPool = _world.GetPool<ReelSpoolData>();
            _colorPool = _world.GetPool<ReelSpoolColor>();
            _windPool = _world.GetPool<ReelWindState>();
            _markerPool = _world.GetPool<DragonScaleMarkerRef>();
            _scaleColorPool = _world.GetPool<DragonScaleColor>();
            _reachStatePool = _world.GetPool<DragonScaleReachState>();
            _pathPositionPool = _world.GetPool<DragonPathPosition>();
            _partPool = _world.GetPool<DragonPart>();
            _rebukeEventPool = _world.GetPool<DragonRebukeRequestEvent>();
            _slots = _world.Filter<ReelSlotState>().Inc<ReelSpoolData>().Inc<ReelSpoolColor>().End();
            _scaleCandidates = _world.Filter<DragonScaleMarkerRef>().Inc<DragonScaleColor>().Inc<DragonPart>().Inc<DragonScaleReachState>().Inc<DragonPathPosition>().End();
        }

        public void Run(IEcsSystems systems)
        {
            var dt = Time.deltaTime;
            var secondsPerScale = _ctx != null ? _ctx.WindSecondsPerScale : 0.35f;
            // Авто-победа: блоков на поле нет — смотка ускорена и без зоны (BorderlessZone).
            var autoWin = _ctx != null && _ctx.AutoWinActive;
            if (autoWin)
            {
                secondsPerScale = _ctx.BoostedWindSecondsPerScale;
            }

            if (secondsPerScale < 0.01f)
            {
                secondsPerScale = 0.01f;
            }

            // Зона смотки как в WoolCrush RopeReachSystem: центр чешуйки на экране ниже
            // NoBoostThreshold высоты (0 = низ экрана) и внутри [1 - BordersThreshold, BordersThreshold]
            // ширины. Считается от экрана, а не от линии на канвасе: линия (если есть) — только визуал,
            // поэтому зона работает и в сценах без неё. Авто-победа (BorderlessZone) — без зоны.
            var worldCamera = _ctx != null ? _ctx.WorldCamera : null;
            var windGateEnabled = !autoWin && worldCamera != null;
            var windLineScreenY = 0f;
            var windMinScreenX = 0f;
            var windMaxScreenX = 0f;
            if (windGateEnabled)
            {
                var borders = Mathf.Clamp01(_ctx.WindZoneBorders01);
                windLineScreenY = Mathf.Clamp01(_ctx.GetWindZoneScreenHeight01()) * worldCamera.pixelHeight;
                windMinScreenX = (1f - borders) * worldCamera.pixelWidth;
                windMaxScreenX = borders * worldCamera.pixelWidth;
            }

            var slotEntities = _slots.GetRawEntities();
            var slotCount = _slots.GetEntitiesCount();
            var stateDense = _statePool.GetRawDenseItems();
            var stateSparse = _statePool.GetRawSparseItems();
            var spoolDense = _spoolPool.GetRawDenseItems();
            var spoolSparse = _spoolPool.GetRawSparseItems();
            var colorDense = _colorPool.GetRawDenseItems();
            var colorSparse = _colorPool.GetRawSparseItems();
            var windDense = _windPool.GetRawDenseItems();
            var windSparse = _windPool.GetRawSparseItems();
            var markerDense = _markerPool.GetRawDenseItems();
            var markerSparse = _markerPool.GetRawSparseItems();
            var scaleColorDense = _scaleColorPool.GetRawDenseItems();
            var scaleColorSparse = _scaleColorPool.GetRawSparseItems();
            var partDense = _partPool.GetRawDenseItems();
            var partSparse = _partPool.GetRawSparseItems();
            var reachDense = _reachStatePool.GetRawDenseItems();
            var reachSparse = _reachStatePool.GetRawSparseItems();
            var pathPositionDense = _pathPositionPool.GetRawDenseItems();
            var pathPositionSparse = _pathPositionPool.GetRawSparseItems();
            _slotCandidates.Clear();
            for (var i = 0; i < slotCount; i++)
            {
                var e = slotEntities[i];
                if (e < 0 || e >= stateSparse.Length || e >= spoolSparse.Length || e >= colorSparse.Length)
                {
                    continue;
                }

                var stateIdx = stateSparse[e];
                var spoolIdx = spoolSparse[e];
                var colorIdx = colorSparse[e];
                if (stateIdx <= 0)
                {
                    continue;
                }

                var state = stateDense[stateIdx];
                if (state.Status == SlotStates.Dispose)
                {
                    if (spoolIdx <= 0 || colorIdx <= 0)
                    {
                        continue;
                    }

                    var disposeIdx = EnsureWindState(e, windSparse, windDense);
                    if (disposeIdx > 0)
                    {
                        var w = windDense[disposeIdx];
                        w.DisposeTimer += dt;
                        if (w.DisposeTimer >= DisposeDuration)
                        {
                            state.Status = SlotStates.Empty;
                            stateDense[stateIdx] = state;
                            _spoolPool.Del(e);
                            _colorPool.Del(e);
                            _windPool.Del(e);
                        }
                        else
                        {
                            windDense[disposeIdx] = w;
                        }
                    }

                    continue;
                }

                if (state.Status != SlotStates.Occupied || spoolIdx <= 0 || colorIdx <= 0)
                {
                    continue;
                }

                var spool = spoolDense[spoolIdx];
                if (spool.Max <= 0 || spool.Current >= spool.Max)
                {
                    state.Status = SlotStates.Dispose;
                    stateDense[stateIdx] = state;
                    continue;
                }

                var viewIdx = _viewPool.GetRawSparseItems()[e];
                if (viewIdx <= 0)
                {
                    continue;
                }

                _slotCandidates.Add(new SlotCandidate
                {
                    Entity = e,
                    SlotIndex = _viewPool.GetRawDenseItems()[viewIdx].Index,
                    Remaining = Mathf.Max(0, spool.Max - spool.Current),
                });
            }

            _slotCandidates.Sort(CompareSlotCandidates);
            for (var candidateIndex = 0; candidateIndex < _slotCandidates.Count; candidateIndex++)
            {
                var e = _slotCandidates[candidateIndex].Entity;
                if (e < 0 || e >= stateSparse.Length || e >= spoolSparse.Length || e >= colorSparse.Length)
                {
                    continue;
                }

                var stateIdx = stateSparse[e];
                var spoolIdx = spoolSparse[e];
                var colorIdx = colorSparse[e];
                if (stateIdx <= 0 || spoolIdx <= 0 || colorIdx <= 0)
                {
                    continue;
                }

                var state = stateDense[stateIdx];
                if (state.Status != SlotStates.Occupied)
                {
                    continue;
                }

                var spool = spoolDense[spoolIdx];
                var color = colorDense[colorIdx];
                var windIdx = EnsureWindState(e, windSparse, windDense);
                if (windIdx <= 0)
                {
                    continue;
                }

                var wind = windDense[windIdx];
                var targetEntity = wind.TargetEntity;
                var target = GetMarkerByEntity(targetEntity, markerDense, markerSparse);
                if (target == null)
                {
                    targetEntity = FindBestTargetEntity(
                        color.Color,
                        markerDense,
                        markerSparse,
                        scaleColorDense,
                        scaleColorSparse,
                        partDense,
                        partSparse,
                        reachSparse,
                        pathPositionDense,
                        pathPositionSparse,
                        windGateEnabled,
                        windLineScreenY,
                        windMinScreenX,
                        windMaxScreenX,
                        worldCamera);
                    target = GetMarkerByEntity(targetEntity, markerDense, markerSparse);
                    if (targetEntity < 0 || target == null)
                    {
                        wind.TargetEntity = -1;
                        windDense[windIdx] = wind;
                        continue;
                    }

                    target.SetUnwinding(true);
                    target.SetCutout(1f);
                    target.PlayRemoveEffect();
                    wind.TargetEntity = targetEntity;
                    wind.Progress01 = 0f;
                    RequestDragonPull(GetBodyIndexByEntity(targetEntity, partDense, partSparse), secondsPerScale);
                    if (_ctx != null)
                    {
                        _ctx.PlaySfx(Playeble.Scripts.Gameplay.Audio.SfxType.DragonCoil);
                    }
                }

                wind.Progress01 += dt / secondsPerScale;
                var visible = 1f - wind.Progress01;
                target.SetCutout(visible);

                if (wind.Progress01 >= 1f)
                {
                    target.SetCutout(0f);
                    target.SetUnwinding(false);
                    target.DestroyKeepingEffects();
                    _world.DelEntity(targetEntity);

                    spool.Current = spool.Current + 1;
                    spoolDense[spoolIdx] = spool;

                    wind.TargetEntity = -1;
                    wind.Progress01 = 0f;

                    if (spool.Current >= spool.Max)
                    {
                        state.Status = SlotStates.Dispose;
                        stateDense[stateIdx] = state;
                    }
                }

                windDense[windIdx] = wind;
            }

            AdvanceFirstFrameStates(partDense, partSparse, reachDense, reachSparse, markerDense, markerSparse);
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
            ev.ShiftDistance = _ctx != null ? _ctx.DragonSegmentSpacing : 0f;
            ev.Duration = duration;
            rebukeDense[rebukeIdx] = ev;
        }

        private DragonScaleMarker GetMarkerByEntity(int entity, DragonScaleMarkerRef[] markerDense, int[] markerSparse)
        {
            if (entity < 0 || entity >= markerSparse.Length)
            {
                return null;
            }

            var idx = markerSparse[entity];
            if (idx <= 0)
            {
                return null;
            }

            return markerDense[idx].Value;
        }

        private void AdvanceFirstFrameStates(DragonPart[] partDense, int[] partSparse, DragonScaleReachState[] reachDense, int[] reachSparse,
            DragonScaleMarkerRef[] markerDense, int[] markerSparse)
        {
            var entities = _scaleCandidates.GetRawEntities();
            var count = _scaleCandidates.GetEntitiesCount();
            for (var i = 0; i < count; i++)
            {
                var entity = entities[i];
                if (entity < 0 || entity >= partSparse.Length || entity >= reachSparse.Length || entity >= markerSparse.Length)
                {
                    continue;
                }

                var partIdx = partSparse[entity];
                var reachIdx = reachSparse[entity];
                var markerIdx = markerSparse[entity];
                if (partIdx <= 0 || reachIdx <= 0 || markerIdx <= 0 || partDense[partIdx].Kind != DragonPartKind.Body)
                {
                    continue;
                }

                var marker = markerDense[markerIdx].Value;
                if (marker == null)
                {
                    continue;
                }

                var reach = reachDense[reachIdx];
                if (!reach.FirstFrameSkipped)
                {
                    reach.FirstFrameSkipped = true;
                    reachDense[reachIdx] = reach;
                }
            }
        }

        private int FindBestTargetEntity(
            Colors spoolColor,
            DragonScaleMarkerRef[] markerDense,
            int[] markerSparse,
            DragonScaleColor[] scaleColorDense,
            int[] scaleColorSparse,
            DragonPart[] partDense,
            int[] partSparse,
            int[] reachSparse,
            DragonPathPosition[] pathPositionDense,
            int[] pathPositionSparse,
            bool windGateEnabled,
            float windLineScreenY,
            float windMinScreenX,
            float windMaxScreenX,
            Camera worldCamera)
        {
            var entities = _scaleCandidates.GetRawEntities();
            var count = _scaleCandidates.GetEntitiesCount();
            var bestEntity = -1;
            var bestDistance = float.MinValue;

            for (var i = 0; i < count; i++)
            {
                var e = entities[i];
                if (e < 0
                    || e >= markerSparse.Length
                    || e >= scaleColorSparse.Length
                    || e >= partSparse.Length
                    || e >= reachSparse.Length
                    || e >= pathPositionSparse.Length)
                {
                    continue;
                }

                var markerIdx = markerSparse[e];
                var colorIdx = scaleColorSparse[e];
                var partIdx = partSparse[e];
                if (markerIdx <= 0 || colorIdx <= 0 || partIdx <= 0)
                {
                    continue;
                }

                var part = partDense[partIdx];
                if (part.Kind != DragonPartKind.Body || scaleColorDense[colorIdx].Type != spoolColor)
                {
                    continue;
                }

                var positionIdx = pathPositionSparse[e];
                var reachIdx = reachSparse[e];
                if (positionIdx <= 0 || reachIdx <= 0)
                {
                    continue;
                }

                var marker = markerDense[markerIdx].Value;
                if (marker == null || marker.IsUnwinding)
                {
                    continue;
                }

                var p = marker.transform.position;

                // Центр чешуйки должен быть в зоне смотки (см. Run).
                if (windGateEnabled)
                {
                    var screen = worldCamera.WorldToScreenPoint(p);
                    if (screen.z < 0f
                        || screen.y > windLineScreenY
                        || screen.x < windMinScreenX
                        || screen.x > windMaxScreenX)
                    {
                        continue;
                    }
                }

                var distance = pathPositionDense[positionIdx].Distance;
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    bestEntity = e;
                }
            }

            return bestEntity;
        }
        private struct SlotCandidate
        {
            public int Entity;
            public int SlotIndex;
            public int Remaining;
        }

        private static int CompareSlotCandidates(SlotCandidate a, SlotCandidate b)
        {
            if (a.Remaining < b.Remaining)
            {
                return -1;
            }

            if (a.Remaining > b.Remaining)
            {
                return 1;
            }

            if (a.SlotIndex < b.SlotIndex)
            {
                return -1;
            }

            if (a.SlotIndex > b.SlotIndex)
            {
                return 1;
            }

            return 0;
        }
        private int GetBodyIndexByEntity(int entity, DragonPart[] partDense, int[] partSparse)
        {
            if (entity < 0 || entity >= partSparse.Length)
            {
                return -1;
            }

            var idx = partSparse[entity];
            if (idx <= 0)
            {
                return -1;
            }

            var part = partDense[idx];
            if (part.Kind != DragonPartKind.Body)
            {
                return -1;
            }

            return part.Index;
        }

        private int EnsureWindState(int entity, int[] windSparse, ReelWindState[] windDense)
        {
            if (entity < 0 || entity >= windSparse.Length)
            {
                return 0;
            }

            var idx = windSparse[entity];
            if (idx > 0)
            {
                return idx;
            }

            _windPool.Add(entity);
            idx = windSparse[entity];
            if (idx > 0)
            {
                var w = windDense[idx];
                w.TargetEntity = -1;
                w.Progress01 = 0f;
                w.DisposeTimer = 0f;
                windDense[idx] = w;
            }

            return idx;
        }
    }
}
