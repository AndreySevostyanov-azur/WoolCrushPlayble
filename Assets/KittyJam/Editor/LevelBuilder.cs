using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KittyJam.LevelEditing
{
    public static class LevelBuilder
    {
        private const string PiecesPath = "Assets/KittyJam/Editor/BoardPieces.asset";

        public static BoardPieces Pieces => AssetDatabase.LoadAssetAtPath<BoardPieces>(PiecesPath);

        public static MazeGame FindGame()
        {
            return Object.FindAnyObjectByType<MazeGame>();
        }

        public static void Build(MazeGame game, LevelLayout layout)
        {
            var pieces = Pieces;
            var world = game.transform.parent;
            game.Place(layout.Kittens.ToArray(), layout.Empty.ToArray(), PlaceKittens(game, layout.Kittens, world.Find("Kittens"), pieces.Kitten));
            BoardBuilder.Build(world, game.Grid, pieces);
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        }

        private static Kitten[] PlaceKittens(MazeGame game, List<Vector2Int> cells, Transform holder, Kitten prefab)
        {
            var old = new Dictionary<Vector2Int, Kitten>();
            for (var i = 0; i < game.Kittens.Length; i++)
            {
                if (game.Kittens[i] != null)
                {
                    old[game.Grid.Cells[i]] = game.Kittens[i];
                }
            }

            foreach (var cell in old.Keys.Except(cells).ToArray())
            {
                Object.DestroyImmediate(old[cell].gameObject);
            }

            return cells.Select((cell, index) =>
            {
                if (!old.TryGetValue(cell, out var kitten))
                {
                    kitten = (Kitten)PrefabUtility.InstantiatePrefab(prefab, holder);
                    kitten.name = "Kitten " + cell.x + "," + cell.y;
                    kitten.transform.position = game.Grid.World(cell);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(kitten.gameObject);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(kitten.transform);
                }

                kitten.transform.SetSiblingIndex(index);
                return kitten;
            }).ToArray();
        }

        [InitializeOnLoadMethod]
        private static void Watch()
        {
            EditorSceneManager.sceneSaving += (scene, path) => SaveBoard(FindGame(scene));
            EditorSceneManager.sceneOpened += (scene, mode) => RestoreBoard(FindGame(scene));
        }

        private static MazeGame FindGame(Scene scene)
        {
            return scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<MazeGame>(true)).FirstOrDefault(game => game != null);
        }

        private static void SaveBoard(MazeGame game)
        {
            if (game == null)
            {
                return;
            }

            foreach (var mesh in BoardBuilder.Meshes(game.transform.parent, Pieces))
            {
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
        }

        private static void RestoreBoard(MazeGame game)
        {
            if (game != null && !BoardBuilder.IsBuilt(game.transform.parent, game.Grid, Pieces))
            {
                BoardBuilder.Build(game.transform.parent, game.Grid, Pieces);
            }
        }
    }
}
