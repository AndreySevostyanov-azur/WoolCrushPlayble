using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace KittyJam.LevelEditing
{
    public sealed class LevelLayout
    {
        public static readonly RectInt Region = new RectInt(-1, 0, 9, 8);

        private static readonly Vector2Int[] _steps = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };

        public readonly List<Vector2Int> Kittens = new List<Vector2Int>();
        public readonly List<Vector2Int> Blocked = new List<Vector2Int>();
        public readonly List<Vector2Int> Empty = new List<Vector2Int>();

        public static Vector3Int ToTile(Vector2Int cell)
        {
            return new Vector3Int(cell.x, -cell.y, 0);
        }

        public static LevelLayout Read(Tilemap tilemap, BoardPieces pieces)
        {
            var painted = new List<Vector2Int>();
            var open = new HashSet<Vector2Int>();
            for (var y = Region.yMin; y < Region.yMax; y++)
            {
                for (var x = Region.xMin; x < Region.xMax; x++)
                {
                    var cell = new Vector2Int(x, y);
                    var tile = tilemap.GetTile(ToTile(cell));
                    if (tile != null && tile != pieces.KittenTile)
                    {
                        continue;
                    }

                    open.Add(cell);
                    if (tile != null)
                    {
                        painted.Add(cell);
                    }
                }
            }

            var layout = new LevelLayout();
            var connected = CollectConnected(open);
            foreach (var cell in painted)
            {
                (connected.Contains(cell) ? layout.Kittens : layout.Blocked).Add(cell);
            }

            layout.Empty.AddRange(open.Where(cell => !layout.Kittens.Contains(cell)));
            return layout;
        }

        public bool IsSame(LevelLayout other)
        {
            return other != null && Kittens.SequenceEqual(other.Kittens) && Blocked.SequenceEqual(other.Blocked) && Empty.SequenceEqual(other.Empty);
        }

        private static HashSet<Vector2Int> CollectConnected(HashSet<Vector2Int> open)
        {
            var connected = new HashSet<Vector2Int>(open.Where(cell => cell.y == 0));
            var queue = new Queue<Vector2Int>(connected);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var step in _steps)
                {
                    if (open.Contains(cell + step) && connected.Add(cell + step))
                    {
                        queue.Enqueue(cell + step);
                    }
                }
            }

            return connected;
        }
    }
}
