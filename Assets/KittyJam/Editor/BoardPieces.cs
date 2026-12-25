using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace KittyJam.LevelEditing
{
    public sealed class BoardPieces : ScriptableObject
    {
        public Vector2Int FilledMin;
        public Vector2Int FilledMax;
        public float BorderScale;
        public BoardPiece[] BordersByNeighbours;
        public Mesh SlotMesh;
        public Vector3 SlotScale;
        public float SlotDrop;
        public Material SlotMaterial;
        public Mesh Grass;
        public Material GrassMaterial;
        public Kitten Kitten;
        public GameObject Palette;
        public TileBase KittenTile;
        public TileBase GrassTile;
    }

    [Serializable]
    public struct BoardPiece
    {
        public Mesh Mesh;
        public float Yaw;
        public Material[] Materials;
    }
}
