using System.Collections.Generic;
using Azur.PlayableTemplate.LunaPlayable;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KittyJam
{
    public sealed class MazeGame : MonoBehaviour
    {
        private const float WinCardDelay = 2.5f;
        private const float LoseCardDelay = 2f;
        private const float TapRadius = 0.85f;

        [Tooltip("Котик, на которого укажет палец в начале игры. Пусто: выбирается сам.")]
        [SerializeField] private Kitten _tutorialKitten;
        [SerializeField] private LevelRules _rules = new LevelRules();
        [SerializeField] private KittenGrid _grid = new KittenGrid();
        [SerializeField] private Kitten[] _kittens;
        [SerializeField] private SlotView[] _slots;
        [SerializeField] private Scarf _scarf;
        [SerializeField] private ConveyorEnd _conveyorEnd;
        [SerializeField] private Hud _hud;
        [SerializeField] private GameSounds _sounds;
        [SerializeField] private CameraFit _camera;
        [SerializeField] private LunaSettings _luna;
        [SerializeField] private Color[] _palette;

        private readonly List<ScarfRow> _finished = new List<ScarfRow>();
        private readonly List<SlotView> _winders = new List<SlotView>();
        private SlotView[] _targets;
        private bool[] _left;
        private Stage _stage;
        private float _stageTime;
        private bool _tutorialDone;
        private bool _paused;
        private int _hinted;
        private bool _cardShown;

        private enum Stage
        {
            Playing,
            Annihilating,
            Won,
            Lost,
        }

        public bool IsWon => _stage == Stage.Won;
        public bool IsLost => _stage == Stage.Lost;
        public KittenGrid Grid => _grid;
        public Kitten[] Kittens => _kittens;
        public Kitten TutorialKitten => _tutorialKitten;
        public SlotView[] Slots => _slots;
        public Scarf Scarf => _scarf;

        public void Bind(LevelRules rules, KittenGrid grid, Kitten[] kittens, SlotView[] slots, Scarf scarf, ConveyorEnd conveyorEnd, Hud hud,
            GameSounds sounds, CameraFit fit, LunaSettings luna, Color[] palette)
        {
            _rules = rules;
            _grid = grid;
            _kittens = kittens;
            _slots = slots;
            _scarf = scarf;
            _conveyorEnd = conveyorEnd;
            _hud = hud;
            _sounds = sounds;
            _camera = fit;
            _luna = luna;
            _palette = palette;
        }

        public void Place(Vector2Int[] cells, Vector2Int[] empty, Kitten[] kittens)
        {
            _grid.Cells = cells;
            _grid.Empty = empty;
            _kittens = kittens;
        }

        public bool TryTap(int index)
        {
            var kitten = _kittens[index];
            if (_stage != Stage.Playing || kitten.HasLeft)
            {
                return false;
            }

            if (kitten.IsClosed)
            {
                kitten.PlayClosedTap();
                return false;
            }

            var slot = FindFreeSlot();
            if (slot == null)
            {
                kitten.PlayRefusal();
                return false;
            }

            Send(index, slot);
            return true;
        }

        private void Start()
        {
            _camera.Apply();
            _hud.Begin();
            _conveyorEnd.Begin();
            var positions = _grid.WorldPositions();
            var plan = new ColorPlan(_rules);
            var colors = plan.PaintKittens(positions);
            _left = new bool[_kittens.Length];
            _targets = new SlotView[_kittens.Length];
            for (var i = 0; i < _kittens.Length; i++)
            {
                _kittens[i].Begin(colors[i], _palette[colors[i]], positions[i], _grid.CellSize);
            }

            _scarf.Begin(_rules, plan.PaintScarf(_grid, colors, IndexOf(_tutorialKitten)));
            OpenReachable();
        }

        private void Update()
        {
            var deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
            _stageTime += deltaTime;
            switch (_stage)
            {
                case Stage.Playing:
                    ReadInput();
                    PauseForTutorial();
                    if (!_paused)
                    {
                        LandKittens();
                        Play(deltaTime);
                    }

                    break;
                case Stage.Annihilating:
                    Annihilate(deltaTime);
                    break;
                case Stage.Won:
                    ShowCardAfter(WinCardDelay);
                    break;
                case Stage.Lost:
                    ShowCardAfter(LoseCardDelay);
                    break;
            }

            Present(deltaTime);
        }

        private void ReadInput()
        {
            if (!Input.GetMouseButtonDown(0))
            {
                return;
            }

            EndTutorial();
            if (IsOverUi())
            {
                return;
            }

            var index = KittenAt(Input.mousePosition);
            if (index >= 0)
            {
                TryTap(index);
            }
        }

        private void PauseForTutorial()
        {
            if (_tutorialDone || _stageTime < _rules.TutorialDelay)
            {
                return;
            }

            _tutorialDone = true;
            _paused = true;
            _hinted = FindHinted();
        }

        private void EndTutorial()
        {
            _tutorialDone = true;
            _paused = false;
        }

        private int FindHinted()
        {
            var chosen = IndexOf(_tutorialKitten);
            if (chosen >= 0 && _kittens[chosen].IsOpen)
            {
                return chosen;
            }

            for (var i = 0; i < _kittens.Length; i++)
            {
                if (_kittens[i].IsOpen && _kittens[i].Color == _scarf.Rows[0].Color)
                {
                    return i;
                }
            }

            return 0;
        }

        private int IndexOf(Kitten kitten)
        {
            for (var i = 0; i < _kittens.Length; i++)
            {
                if (_kittens[i] == kitten)
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool IsOverUi()
        {
            var events = EventSystem.current;
            if (events == null)
            {
                return false;
            }

            return Input.touchCount > 0 ? events.IsPointerOverGameObject(Input.GetTouch(0).fingerId) : events.IsPointerOverGameObject();
        }

        private int KittenAt(Vector3 screen)
        {
            var view = _camera.View;
            var best = -1;
            var bestDistance = TapRadius * _grid.CellSize;
            for (var i = 0; i < _kittens.Length; i++)
            {
                if (_kittens[i].HasLeft)
                {
                    continue;
                }

                var ray = view.ScreenPointToRay(screen);
                var center = _kittens[i].Position + Vector3.up * (_grid.CellSize * 0.4f);
                var distance = Vector3.Cross(ray.direction, center - ray.origin).magnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            return best;
        }

        private SlotView FindFreeSlot()
        {
            for (var i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsFree)
                {
                    return _slots[i];
                }
            }

            return null;
        }

        private void Send(int index, SlotView slot)
        {
            var kitten = _kittens[index];
            var cells = _grid.FindExit(index, _left);
            var way = new List<Vector3>();
            for (var i = 0; i < cells.Count; i++)
            {
                way.Add(_grid.World(cells[i]));
            }

            var last = way.Count > 0 ? way[way.Count - 1] : kitten.Position;
            way.Add(last + Vector3.forward * _rules.ExitOffset);
            slot.Reserve();
            _targets[index] = slot;
            _left[index] = true;
            var forward = _camera.View.transform.forward;
            kitten.Run(way, SlotPoint(slot, kitten.Position.y, forward), -forward, _rules.KittenSpeed);
            _sounds.Play(GameSound.KittenRun);
            OpenReachable();
        }

        private static Vector3 SlotPoint(SlotView slot, float height, Vector3 forward)
        {
            var center = slot.WorldCenter;
            return center + forward * ((height - center.y) / forward.y);
        }

        private void OpenReachable()
        {
            var reachable = new List<int>();
            _grid.CollectReachable(_left, reachable);
            for (var i = 0; i < reachable.Count; i++)
            {
                _kittens[reachable[i]].Open();
            }
        }

        private void LandKittens()
        {
            for (var i = 0; i < _kittens.Length; i++)
            {
                if (_targets[i] == null || !_kittens[i].IsGone)
                {
                    continue;
                }

                _targets[i].Occupy(_kittens[i].Color, _rules.ChargesPerKitten);
                _targets[i] = null;
            }
        }

        private void Play(float deltaTime)
        {
            var waiting = CountWaiting();
            var clearing = AreAllKittensLanded();
            var duration = clearing ? _rules.AutoWindDuration : _rules.WindDuration;
            _finished.Clear();
            _scarf.Tick(deltaTime, (float)waiting / _kittens.Length, duration, _finished);
            FinishRows();
            MarkReachable(clearing);
            AssignRows();
            if (_scarf.IsEmpty)
            {
                Win();
            }
            else if (_scarf.HasReachedEnd)
            {
                Enter(Stage.Annihilating);
                _scarf.BeginAnnihilation();
            }
        }

        private int CountWaiting()
        {
            var count = 0;
            for (var i = 0; i < _left.Length; i++)
            {
                count += _left[i] ? 0 : 1;
            }

            return count;
        }

        private bool AreAllKittensLanded()
        {
            for (var i = 0; i < _left.Length; i++)
            {
                if (!_left[i] || _targets[i] != null)
                {
                    return false;
                }
            }

            return true;
        }

        private void FinishRows()
        {
            for (var i = 0; i < _finished.Count; i++)
            {
                for (var s = 0; s < _slots.Length; s++)
                {
                    if (_slots[s].Target != _finished[i])
                    {
                        continue;
                    }

                    _slots[s].FinishWind();
                    _sounds.Play(GameSound.Coil);
                    break;
                }
            }
        }

        private void MarkReachable(bool borderless)
        {
            var view = _camera.View;
            var limit = _camera.ToScreenFraction(_rules.LimitLine);
            for (var i = 0; i < _scarf.Rows.Count; i++)
            {
                var row = _scarf.Rows[i];
                if (row.IsTail)
                {
                    continue;
                }

                var point = view.WorldToViewportPoint(row.Position);
                row.Reachable = row.Skipped && (borderless
                    || point.x >= _rules.SideMargin && point.x <= 1f - _rules.SideMargin && point.y <= limit);
                row.Skipped = true;
            }
        }

        private void AssignRows()
        {
            _winders.Clear();
            for (var i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsOccupied && _slots[i].Target == null)
                {
                    Insert(_slots[i]);
                }
            }

            for (var i = 0; i < _winders.Count; i++)
            {
                var row = FindRow(_winders[i].Color);
                if (row != null)
                {
                    row.Pull = 0f;
                    _winders[i].BeginWind(row);
                }
            }
        }

        private void Insert(SlotView slot)
        {
            var index = _winders.Count;
            while (index > 0 && slot.Remaining < _winders[index - 1].Remaining)
            {
                index--;
            }

            _winders.Insert(index, slot);
        }

        private ScarfRow FindRow(int color)
        {
            for (var i = 0; i < _scarf.Rows.Count - 1; i++)
            {
                var row = _scarf.Rows[i];
                if (row.Color == color && row.Reachable && !row.IsPulled)
                {
                    return row;
                }
            }

            return null;
        }

        private void Annihilate(float deltaTime)
        {
            _scarf.TickAnnihilation(deltaTime);
            if (_scarf.Rows.Count > 0 && !_scarf.Rows[0].IsTail)
            {
                _conveyorEnd.SetDestroyColor(_palette[FirstVisibleColor()]);
            }

            if (_scarf.IsAnnihilated)
            {
                Enter(Stage.Lost);
                _hud.ShowLose();
                _sounds.Play(GameSound.Lose);
            }
        }

        private int FirstVisibleColor()
        {
            for (var i = 0; i < _scarf.Rows.Count; i++)
            {
                var row = _scarf.Rows[i];
                if (!row.IsTail && row.Distance < _scarf.Track.Total)
                {
                    return row.Color;
                }
            }

            return _scarf.Rows[0].Color;
        }

        private void Win()
        {
            Enter(Stage.Won);
            _hud.ShowWin();
            _sounds.Play(GameSound.Win);
        }

        private void Enter(Stage stage)
        {
            _stage = stage;
            _stageTime = 0f;
        }

        private void ShowCardAfter(float delay)
        {
            if (_cardShown || _stageTime < delay)
            {
                return;
            }

            _cardShown = true;
            _hud.ShowEndCard();
            _luna.GameEnded();
        }

        private void Present(float deltaTime)
        {
            var view = _camera.View;
            for (var i = 0; i < _slots.Length; i++)
            {
                _slots[i].Tick(view, deltaTime);
            }

            var playing = _stage == Stage.Playing;
            var endangered = playing && _scarf.IsEndangered;
            _conveyorEnd.Tick(deltaTime, endangered, _stage == Stage.Annihilating, playing && !_scarf.IsRushing);
            _hud.Tick(deltaTime, endangered, _camera.ToScreenFraction(_rules.LimitLine), AreAllKittensLanded());
            _hud.ShowTutorial(view, _kittens[_hinted].Position, _paused);
        }
    }
}
