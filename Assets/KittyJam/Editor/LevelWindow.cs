using System;
using System.Linq;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace KittyJam.LevelEditing
{
    public sealed class LevelWindow : EditorWindow
    {
        private const string ScenePath = "Assets/Playable/Scenes/KittyJamMaze.unity";
        private const string PaletteMenu = "Window/2D/Tile Palette";
        private const double CheckInterval = 0.1;

        private static readonly Color _gridColor = new Color(1f, 1f, 1f, 0.35f);
        private static readonly Color _blockedColor = new Color(1f, 0.15f, 0.1f, 0.6f);
        private static readonly Color _chosenColor = new Color(1f, 0.85f, 0.1f, 0.45f);

        private static LevelWindow _current;

        [SerializeField] private Tilemap _tilemap;
        [SerializeField] private bool _isResumeNeeded;

        private LevelLayout _layout;
        private int _outside;
        private double _nextCheck;

        public static bool IsPainting => _current != null && _current._tilemap != null;
        public Tilemap Tilemap => _tilemap;
        public LevelLayout Layout => _layout;

        [MenuItem("Tools/KittyJam/Level Palette")]
        public static void Open()
        {
            GetWindow<LevelWindow>("KittyJam Level");
        }

        public static void SetPainting(bool isPainting)
        {
            if (isPainting)
            {
                Open();
                _current.StartPainting();
            }
            else if (_current != null)
            {
                _current.StopPainting();
            }
        }

        public void StartPainting()
        {
            var game = LevelBuilder.FindGame();
            var pieces = LevelBuilder.Pieces;
            StopPainting();
            _tilemap = CreateTilemap(game);
            Fill(game.Grid, pieces);
            Check();
            OpenPalette(pieces);
            LookAtBoard(game.Grid);
        }

        public void StopPainting()
        {
            if (_tilemap != null)
            {
                DestroyImmediate(_tilemap.transform.parent.gameObject);
                ToolManager.RestorePreviousPersistentTool();
            }

            _layout = null;
        }

        public void Check()
        {
            var layout = LevelLayout.Read(_tilemap, LevelBuilder.Pieces);
            if (layout.IsSame(_layout))
            {
                return;
            }

            var isFirst = _layout == null;
            _layout = layout;
            _outside = CountOutside();
            var game = LevelBuilder.FindGame();
            if (!isFirst || !game.Grid.Cells.SequenceEqual(layout.Kittens) || !game.Grid.Empty.SequenceEqual(layout.Empty))
            {
                LevelBuilder.Build(game, layout);
            }

            Repaint();
            SceneView.RepaintAll();
        }

        private void OnEnable()
        {
            _current = this;
            minSize = new Vector2(300f, 220f);
            EditorApplication.update += Watch;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorSceneManager.sceneOpening += OnSceneOpening;
            EditorSceneManager.sceneClosing += OnSceneClosing;
            SceneView.duringSceneGui += DrawBoard;
        }

        private void OnDisable()
        {
            _current = null;
            EditorApplication.update -= Watch;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorSceneManager.sceneOpening -= OnSceneOpening;
            EditorSceneManager.sceneClosing -= OnSceneClosing;
            SceneView.duringSceneGui -= DrawBoard;
        }

        private void OnDestroy()
        {
            StopPainting();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("Во время игры уровень не редактируется.", MessageType.Info);
                return;
            }

            var game = LevelBuilder.FindGame();
            if (game == null)
            {
                DrawSceneButton();
                return;
            }

            if (_tilemap == null)
            {
                if (GUILayout.Button("Рисовать уровень", GUILayout.Height(32f)))
                {
                    StartPainting();
                }

                DrawTutorialKitten(game);
                return;
            }

            DrawBrushes(LevelBuilder.Pieces);
            DrawState();
            DrawTutorialKitten(game);
            if (GUILayout.Button("Закончить", GUILayout.Height(32f)))
            {
                StopPainting();
            }
        }

        private void DrawSceneButton()
        {
            EditorGUILayout.HelpBox("Откройте сцену KittyJamMaze.", MessageType.Info);
            if (GUILayout.Button("Открыть сцену", GUILayout.Height(32f)) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        private static void DrawBrushes(BoardPieces pieces)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Котик", GUILayout.Height(32f)))
                {
                    UseTile(pieces.KittenTile);
                }

                if (GUILayout.Button("Трава", GUILayout.Height(32f)))
                {
                    UseTile(pieces.GrassTile);
                }

                if (GUILayout.Button("Проход", GUILayout.Height(32f)))
                {
                    ToolManager.SetActiveTool<EraseTool>();
                }
            }
        }

        private static void UseTile(TileBase tile)
        {
            var brush = (GridBrush)GridPaintingState.brushes.First(item => item.GetType() == typeof(GridBrush));
            GridPaintingState.gridBrush = brush;
            brush.UpdateSizeAndPivot(Vector3Int.one, Vector3Int.zero);
            brush.SetTile(Vector3Int.zero, tile);
            ToolManager.SetActiveTool<PaintTool>();
        }

        private static void DrawTutorialKitten(MazeGame game)
        {
            EditorGUILayout.Space();
            var data = new SerializedObject(game);
            EditorGUILayout.PropertyField(data.FindProperty("_tutorialKitten"), new GUIContent("Котик для пальца"));
            if (data.ApplyModifiedProperties())
            {
                GUIUtility.ExitGUI();
            }

            if (game.TutorialKitten == null)
            {
                EditorGUILayout.HelpBox("Перетащите котика из Hierarchy. Если поле пустое, палец выберет котика сам.", MessageType.None);
                return;
            }

            var index = Array.IndexOf(game.Kittens, game.TutorialKitten);
            if (index < 0 || game.Grid.FindExit(index, new bool[game.Kittens.Length]) == null)
            {
                EditorGUILayout.HelpBox("У этого котика нет выхода наверх в начале игры, палец выберет другого.", MessageType.Warning);
            }
        }

        private void DrawState()
        {
            EditorGUILayout.HelpBox("Выберите плитку здесь или в Tile Palette и рисуйте в окне Scene внутри рамки. Трава служит стеной, по проходу котики уходят наверх.\n\nПоле обновляется сразу. Уровень сохраняется вместе со сценой.", MessageType.None);
            if (_layout == null)
            {
                return;
            }

            EditorGUILayout.LabelField("Котиков", _layout.Kittens.Count.ToString());
            EditorGUILayout.LabelField("Пустых клеток", _layout.Empty.Except(_layout.Blocked).Count().ToString());
            if (_layout.Kittens.Count == 0)
            {
                EditorGUILayout.HelpBox("Нет ни одного котика, который может выйти. Играть в такой уровень нельзя.", MessageType.Error);
            }

            if (_layout.Blocked.Count > 0)
            {
                EditorGUILayout.HelpBox("Заперто котиков: " + _layout.Blocked.Count + ". Они отмечены красным и не попадут в уровень, пока к верхнему ряду нет прохода.", MessageType.Warning);
            }

            if (_outside > 0)
            {
                EditorGUILayout.HelpBox("Плиток за рамкой поля: " + _outside + ". Они не учитываются.", MessageType.Warning);
            }
        }

        private void Watch()
        {
            if (_tilemap == null || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.timeSinceStartup < _nextCheck)
            {
                return;
            }

            _nextCheck = EditorApplication.timeSinceStartup + CheckInterval;
            if (LevelBuilder.FindGame() == null)
            {
                StopPainting();
                return;
            }

            Check();
            var outside = CountOutside();
            if (outside != _outside)
            {
                _outside = outside;
                Repaint();
            }
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                _isResumeNeeded = _tilemap != null;
                StopPainting();
            }
            else if (state == PlayModeStateChange.EnteredEditMode && _isResumeNeeded)
            {
                _isResumeNeeded = false;
                StartPainting();
            }
        }

        private void OnSceneOpening(string path, OpenSceneMode mode)
        {
            StopPainting();
        }

        private void OnSceneClosing(Scene scene, bool removing)
        {
            StopPainting();
        }

        private static Tilemap CreateTilemap(MazeGame game)
        {
            var cell = game.Grid.CellSize;
            var root = new GameObject("KittyJam Level (not saved)", typeof(Grid)) { hideFlags = HideFlags.DontSave };
            SceneManager.MoveGameObjectToScene(root, game.gameObject.scene);
            root.transform.position = game.Grid.Origin - new Vector3(cell * 0.5f, 0f, cell * 0.5f);
            var grid = root.GetComponent<Grid>();
            grid.cellSize = new Vector3(cell, cell, 1f);
            grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
            var layer = new GameObject("Level", typeof(Tilemap), typeof(TilemapRenderer)) { hideFlags = HideFlags.DontSave };
            layer.transform.SetParent(root.transform, false);
            layer.GetComponent<TilemapRenderer>().enabled = false;
            var tilemap = layer.GetComponent<Tilemap>();
            tilemap.orientation = Tilemap.Orientation.XZ;
            return tilemap;
        }

        private void Fill(KittenGrid grid, BoardPieces pieces)
        {
            foreach (var position in LevelLayout.Region.allPositionsWithin)
            {
                _tilemap.SetTile(LevelLayout.ToTile(position), pieces.GrassTile);
            }

            foreach (var cell in grid.Empty)
            {
                _tilemap.SetTile(LevelLayout.ToTile(cell), null);
            }

            foreach (var cell in grid.Cells)
            {
                _tilemap.SetTile(LevelLayout.ToTile(cell), pieces.KittenTile);
            }
        }

        private int CountOutside()
        {
            var count = 0;
            foreach (var position in _tilemap.cellBounds.allPositionsWithin)
            {
                if (_tilemap.HasTile(position) && !LevelLayout.Region.Contains(new Vector2Int(position.x, -position.y)))
                {
                    count++;
                }
            }

            return count;
        }

        private void OpenPalette(BoardPieces pieces)
        {
            EditorApplication.ExecuteMenuItem(PaletteMenu);
            GridPaintingState.scenePaintTarget = _tilemap.gameObject;
            if (GridPaintingState.palettes.Contains(pieces.Palette))
            {
                GridPaintingState.palette = pieces.Palette;
            }

            UseTile(pieces.KittenTile);
        }

        private static void LookAtBoard(KittenGrid grid)
        {
            var view = SceneView.lastActiveSceneView;
            if (view != null && Camera.main != null)
            {
                var center = (grid.World(LevelLayout.Region.min) + grid.World(LevelLayout.Region.max - Vector2Int.one)) * 0.5f;
                view.LookAt(center, Camera.main.transform.rotation, LevelLayout.Region.width * grid.CellSize * 0.6f, true);
            }
        }

        private void DrawBoard(SceneView view)
        {
            if (_tilemap == null || _layout == null)
            {
                return;
            }

            var game = LevelBuilder.FindGame();
            var chosen = game == null ? -1 : Array.IndexOf(game.Kittens, game.TutorialKitten);
            foreach (var position in LevelLayout.Region.allPositionsWithin)
            {
                var isBlocked = _layout.Blocked.Contains(position);
                var isChosen = chosen >= 0 && game.Grid.Cells[chosen] == position;
                var center = _tilemap.GetCellCenterWorld(LevelLayout.ToTile(position));
                var half = _tilemap.layoutGrid.cellSize.x * 0.5f;
                var corners = new[]
                {
                    center + new Vector3(-half, 0f, -half), center + new Vector3(-half, 0f, half),
                    center + new Vector3(half, 0f, half), center + new Vector3(half, 0f, -half),
                };
                var color = isBlocked ? _blockedColor : isChosen ? _chosenColor : Color.clear;
                Handles.DrawSolidRectangleWithOutline(corners, color, isBlocked || isChosen ? color : _gridColor);
            }
        }
    }
}
