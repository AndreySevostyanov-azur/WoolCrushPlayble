using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace KittyJam.LevelEditing
{
    public static class BoardBuilder
    {
        private const float GrassMargin = 0.66f;
        private const int MaxSmallIndex = 65000;

        private static readonly Vector2Int[] _around =
        {
            new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(-1, 0),
            new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1),
        };

        public static void Build(Transform world, KittenGrid grid, BoardPieces pieces)
        {
            var open = new HashSet<Vector2Int>(grid.Cells.Concat(grid.Empty));
            var parts = pieces.BordersByNeighbours.SelectMany(piece => piece.Materials).Distinct().ToDictionary(material => material, material => new List<CombineInstance>());
            for (var y = pieces.FilledMin.y; y <= pieces.FilledMax.y; y++)
            {
                for (var x = pieces.FilledMin.x; x <= pieces.FilledMax.x; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!open.Contains(cell))
                    {
                        AddBorder(parts, world, grid.World(cell), pieces, PickBorder(cell, open, pieces));
                    }
                }
            }

            foreach (var pair in parts)
            {
                Combine(Holder(world, pair.Key), pair.Value);
            }

            var slots = Holder(world, pieces.SlotMaterial);
            Combine(slots, open.OrderBy(cell => cell.y).ThenBy(cell => cell.x).Select(cell => Slot(slots, grid.World(cell), pieces)).ToList());
            PlantGrass(Holder(world, pieces.GrassMaterial), grid, pieces.Grass, open);
        }

        public static bool IsBuilt(Transform world, KittenGrid grid, BoardPieces pieces)
        {
            var slots = Holder(world, pieces.SlotMaterial);
            var bounds = pieces.SlotMesh.bounds;
            var expected = grid.Cells.Concat(grid.Empty).Select(cell => Slot(slots, grid.World(cell), pieces).transform.MultiplyPoint3x4(bounds.center)).ToList();
            var vertices = slots.sharedMesh.vertices;
            var corners = pieces.SlotMesh.vertexCount;
            return vertices.Length == expected.Count * corners
                && Enumerable.Range(0, expected.Count).All(i => expected.Any(center => (Center(vertices, i * corners, corners) - center).sqrMagnitude < 0.01f));
        }

        public static IEnumerable<Mesh> Meshes(Transform world, BoardPieces pieces)
        {
            return pieces.BordersByNeighbours.SelectMany(piece => piece.Materials).Distinct()
                .Concat(new[] { pieces.SlotMaterial, pieces.GrassMaterial }).Select(material => Holder(world, material).sharedMesh);
        }

        private static MeshFilter Holder(Transform world, Material material)
        {
            return world.Find("Board_" + material.name.Replace(" ", "_")).GetComponent<MeshFilter>();
        }

        private static BoardPiece PickBorder(Vector2Int cell, HashSet<Vector2Int> open, BoardPieces pieces)
        {
            var neighbours = 0;
            for (var i = 0; i < _around.Length; i++)
            {
                var next = cell + _around[i];
                if (next.y >= 0 && !open.Contains(next))
                {
                    neighbours |= 1 << i;
                }
            }

            return pieces.BordersByNeighbours[neighbours];
        }

        private static void AddBorder(Dictionary<Material, List<CombineInstance>> parts, Transform world, Vector3 position, BoardPieces pieces, BoardPiece piece)
        {
            var matrix = Matrix4x4.TRS(position, Quaternion.Euler(0f, piece.Yaw, 0f), Vector3.one * pieces.BorderScale);
            for (var i = 0; i < piece.Materials.Length; i++)
            {
                var space = Holder(world, piece.Materials[i]).transform.worldToLocalMatrix;
                parts[piece.Materials[i]].Add(new CombineInstance { mesh = piece.Mesh, subMeshIndex = i, transform = space * matrix });
            }
        }

        private static CombineInstance Slot(MeshFilter holder, Vector3 position, BoardPieces pieces)
        {
            var matrix = Matrix4x4.TRS(position + Vector3.down * pieces.SlotDrop, Quaternion.Euler(90f, 0f, 0f), pieces.SlotScale);
            return new CombineInstance { mesh = pieces.SlotMesh, transform = holder.transform.worldToLocalMatrix * matrix };
        }

        private static void Combine(MeshFilter holder, List<CombineInstance> parts)
        {
            var mesh = holder.sharedMesh;
            mesh.Clear();
            mesh.indexFormat = parts.Sum(part => part.mesh.vertexCount) > MaxSmallIndex ? IndexFormat.UInt32 : IndexFormat.UInt16;
            if (parts.Count > 0)
            {
                mesh.CombineMeshes(parts.ToArray(), true, true);
            }

            Finish(holder);
        }

        private static void PlantGrass(MeshFilter holder, KittenGrid grid, Mesh source, HashSet<Vector2Int> open)
        {
            var origins = source.uv2;
            var half = grid.CellSize * 0.5f + GrassMargin;
            var centers = open.Select(grid.World).ToList();
            var kept = Enumerable.Range(0, origins.Length)
                .Where(i => !centers.Any(center => Mathf.Abs(origins[i].x - center.x) < half && Mathf.Abs(origins[i].y - center.z) < half)).ToList();
            var moved = new Dictionary<int, int>();
            foreach (var index in kept)
            {
                moved.Add(index, moved.Count);
            }

            var mesh = holder.sharedMesh;
            mesh.Clear();
            mesh.vertices = Pick(source.vertices, kept);
            mesh.normals = Pick(source.normals, kept);
            mesh.uv = Pick(source.uv, kept);
            mesh.uv2 = Pick(origins, kept);
            mesh.uv3 = Pick(source.uv3, kept);
            mesh.triangles = source.triangles.Where(moved.ContainsKey).Select(index => moved[index]).ToArray();
            mesh.RecalculateBounds();
            Finish(holder);
        }

        private static void Finish(MeshFilter holder)
        {
            EditorUtility.SetDirty(holder.sharedMesh);
            var isUsed = holder.sharedMesh.vertexCount > 0;
            if (holder.gameObject.activeSelf != isUsed)
            {
                holder.gameObject.SetActive(isUsed);
            }
        }

        private static T[] Pick<T>(T[] values, List<int> indices)
        {
            return indices.Select(index => values[index]).ToArray();
        }

        private static Vector3 Center(Vector3[] vertices, int start, int count)
        {
            var sum = Vector3.zero;
            for (var i = start; i < start + count; i++)
            {
                sum += vertices[i];
            }

            return sum / count;
        }
    }
}
