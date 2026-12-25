using System.Collections.Generic;
using UnityEngine;

namespace KittyJam
{
    public sealed class Scarf : MonoBehaviour
    {
        private const float BendAngle = 30f;
        private const float LengthOnBend = 0.5f;

        [SerializeField] private PathTrack _track;
        [SerializeField] private GameObject _rowPrefab;

        private readonly List<ScarfRow> _rows = new List<ScarfRow>();
        private readonly List<ScarfRow> _finished = new List<ScarfRow>();
        private readonly Stack<Transform> _pool = new Stack<Transform>();
        private readonly Queue<int> _queue = new Queue<int>();
        private LevelRules _rules;
        private float _annihilation = -1f;
        private float _annihilationStart;

        public List<ScarfRow> Rows => _rows;
        public PathTrack Track => _track;
        public bool IsEmpty => _queue.Count == 0 && _rows.Count <= 1 && (_rows.Count == 0 || _rows[0].IsTail);
        public float HeadDistance => _rows.Count > 0 ? _rows[0].Distance : 0f;
        public bool IsEndangered => !IsEmpty && HeadDistance >= _track.Total * _rules.FinishZoneStart;
        public bool IsRushing => HeadDistance < _track.Total * _rules.StartZoneEnd;
        public bool HasReachedEnd => !IsEmpty && HeadDistance >= _track.Total - 0.001f;
        public bool IsAnnihilating => _annihilation >= 0f;
        public bool IsAnnihilated => _annihilation >= _rules.AnnihilationDuration;

        public void Bind(PathTrack track, GameObject rowPrefab)
        {
            _track = track;
            _rowPrefab = rowPrefab;
        }

        public void Begin(LevelRules rules, List<int> colors)
        {
            _rules = rules;
            for (var i = 0; i < colors.Count; i++)
            {
                _queue.Enqueue(colors[i]);
            }

            Grow();
        }

        public void Tick(float deltaTime, float kittensLeft, float windDuration, List<ScarfRow> finished)
        {
            if (_rows.Count == 0)
            {
                return;
            }

            Push(Speed(kittensLeft) * deltaTime);
            Pull(deltaTime, windDuration, finished);
            Grow();
            Place();
        }

        public void BeginAnnihilation()
        {
            _annihilation = 0f;
            _annihilationStart = _rows[_rows.Count - 1].Distance;
        }

        public void TickAnnihilation(float deltaTime)
        {
            _annihilation += deltaTime;
            var progress = Mathf.Clamp01(_annihilation / _rules.AnnihilationDuration);
            var target = _track.Total + _rules.RowLength;
            _rows[_rows.Count - 1].Distance = Mathf.Lerp(_annihilationStart, target, progress);
            Chain();
            Place();
            for (var i = 0; i < _rows.Count; i++)
            {
                if (!_rows[i].IsTail)
                {
                    _rows[i].View.gameObject.SetActive(_rows[i].Distance < _track.Total);
                }
            }
        }

        private float Speed(float kittensLeft)
        {
            var speed = _rules.ScarfSpeed * Mathf.Lerp(_rules.LastKittenSpeed, 1f, kittensLeft);
            if (IsRushing)
            {
                return speed * _rules.StartSpeed;
            }

            return IsEndangered ? speed * _rules.FinishSpeed : speed;
        }

        private void Push(float distance)
        {
            var step = Mathf.Min(distance, _track.Total - HeadDistance);
            for (var i = 0; i < _rows.Count; i++)
            {
                _rows[i].Distance += step;
            }
        }

        private void Pull(float deltaTime, float duration, List<ScarfRow> finished)
        {
            _finished.Clear();
            for (var i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                if (!row.IsPulled)
                {
                    continue;
                }

                row.Pull += deltaTime / duration;
                row.Body.SetCutout(1f - Mathf.Clamp01(row.Pull));
                if (row.Pull >= 1f)
                {
                    _finished.Add(row);
                }
            }

            Chain();
            for (var i = 0; i < _finished.Count; i++)
            {
                _rows.Remove(_finished[i]);
                Release(_finished[i]);
                finished.Add(_finished[i]);
            }
        }

        private void Chain()
        {
            for (var i = _rows.Count - 2; i >= 0; i--)
            {
                var row = _rows[i];
                var gap = row.IsPulled ? row.Gap * (1f - Curves.Pull.Evaluate(Mathf.Clamp01(row.Pull))) : row.Gap;
                row.Distance = _rows[i + 1].Distance + gap;
            }
        }

        private void Grow()
        {
            var next = _rows.Count > 0 ? _rows[_rows.Count - 1].Distance - _rules.RowLength : 0f;
            while (next >= 0f && (_rows.Count == 0 || !_rows[_rows.Count - 1].IsTail))
            {
                if (_rows.Count > 0)
                {
                    _rows[_rows.Count - 1].Gap = _rules.RowLength;
                }

                var row = new ScarfRow { Distance = next, Gap = _rules.RowLength };
                if (_queue.Count > 0)
                {
                    row.Color = _queue.Dequeue();
                    row.View = Rent(row);
                }

                _rows.Add(row);
                next -= _rules.RowLength;
            }
        }

        private void Place()
        {
            for (var i = 0; i < _rows.Count; i++)
            {
                if (!_rows[i].IsTail)
                {
                    Place(_rows[i]);
                }
            }
        }

        private void Place(ScarfRow row)
        {
            Vector3 front;
            Vector3 frontTangent;
            Vector3 back;
            Vector3 backTangent;
            _track.Evaluate(row.Distance, out front, out frontTangent);
            _track.Evaluate(row.Distance - _rules.RowLength, out back, out backTangent);
            var bend = Mathf.Clamp01(Vector3.Angle(frontTangent, backTangent) / BendAngle);
            row.View.position = front;
            row.View.rotation = Quaternion.LookRotation(front - back, Vector3.up);
            row.View.localScale = new Vector3(1f, 1f, 1f + LengthOnBend * bend);
            row.Position = front;
            row.Side = row.View.right;
        }

        private Transform Rent(ScarfRow row)
        {
            var view = _pool.Count > 0 ? _pool.Pop() : Instantiate(_rowPrefab, transform).transform;
            view.gameObject.SetActive(true);
            row.Body = new KittyMaterial(view.GetComponentInChildren<Renderer>());
            row.Body.SetColor(row.Color);
            row.Body.SetCutout(1f);
            row.View = view;
            Place(row);
            return view;
        }

        private void Release(ScarfRow row)
        {
            row.View.gameObject.SetActive(false);
            _pool.Push(row.View);
        }
    }
}
