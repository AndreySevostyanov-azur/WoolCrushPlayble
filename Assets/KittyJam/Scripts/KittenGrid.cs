using System;
using System.Collections.Generic;
using UnityEngine;

namespace KittyJam
{
    [Serializable]
    public sealed class KittenGrid
    {
        public Vector3 Origin;
        public float CellSize = 1.62f;
        public Vector2Int[] Cells = new Vector2Int[0];
        public Vector2Int[] Empty = new Vector2Int[0];

        private static readonly Vector2Int[] _steps = { new Vector2Int(-1, 0), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(0, 1) };

        public Vector3 World(Vector2Int cell)
        {
            return Origin + new Vector3(cell.x * CellSize, 0f, -cell.y * CellSize);
        }

        public Vector3[] WorldPositions()
        {
            var positions = new Vector3[Cells.Length];
            for (var i = 0; i < Cells.Length; i++)
            {
                positions[i] = World(Cells[i]);
            }

            return positions;
        }

        public void CollectReachable(bool[] free, List<int> result)
        {
            for (var i = 0; i < Cells.Length; i++)
            {
                if (!free[i] && FindExit(i, free) != null)
                {
                    result.Add(i);
                }
            }
        }

        public List<Vector2Int> FindExit(int start, bool[] free)
        {
            var from = new int[Cells.Length + Empty.Length];
            for (var i = 0; i < from.Length; i++)
            {
                from[i] = -1;
            }

            var queue = new List<int> { start };
            from[start] = start;
            for (var head = 0; head < queue.Count; head++)
            {
                var current = queue[head];
                if (CellAt(current).y == 0)
                {
                    return Restore(from, start, current);
                }

                for (var s = 0; s < _steps.Length; s++)
                {
                    var next = IndexOf(CellAt(current) + _steps[s]);
                    if (next >= 0 && from[next] < 0 && (next >= Cells.Length || free[next]))
                    {
                        from[next] = current;
                        queue.Add(next);
                    }
                }
            }

            return null;
        }

        private List<Vector2Int> Restore(int[] from, int start, int end)
        {
            var path = new List<Vector2Int>();
            for (var index = end; index != start; index = from[index])
            {
                path.Insert(0, CellAt(index));
            }

            return path;
        }

        private Vector2Int CellAt(int index)
        {
            return index < Cells.Length ? Cells[index] : Empty[index - Cells.Length];
        }

        private int IndexOf(Vector2Int cell)
        {
            var index = IndexOf(Cells, cell);
            if (index >= 0)
            {
                return index;
            }

            index = IndexOf(Empty, cell);
            return index >= 0 ? Cells.Length + index : -1;
        }

        private static int IndexOf(Vector2Int[] cells, Vector2Int cell)
        {
            for (var i = 0; i < cells.Length; i++)
            {
                if (cells[i].x == cell.x && cells[i].y == cell.y)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
