using Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace Playeble.Scripts.Gameplay.Dragon
{
    /// <summary>
    /// Keeps the dragon path on the track drawn by the UI image (LevelField), as WoolCrush SplineRebuilder does.
    /// The track is an Image in a Screen Space - Camera canvas with a CanvasScaler. The path was authored at an
    /// aspect where the canvas scales with screen height (Expand, screens wider than the reference resolution).
    /// On narrower screens the scaler switches to width, the image shrinks around its anchor while the 3D path
    /// stays as authored, so the dragon drifts below and outside the track. This scales the authored waypoints
    /// by the same factor around the anchor projected onto the path plane (screen -> plane is affine for the
    /// orthographic camera, so a uniform scale around a screen point is a uniform scale around its projection).
    /// The factor is measured from the canvas as it is laid out (reference height / canvas height), not from
    /// Screen size, so it stays right inside ad containers whose reported screen differs from the canvas.
    /// </summary>
    public sealed class DragonPathUiFitter
    {
        private readonly CinemachinePath _path;
        private readonly RectTransform _track;
        private readonly Camera _camera;
        private readonly CinemachinePath.Waypoint[] _baseWaypoints;
        private readonly RectTransform _canvasRect;
        private readonly float _referenceHeight;
        private readonly Vector3[] _corners = new Vector3[4];
        private bool _applied;
        private float _appliedScale;
        private Vector3 _appliedAnchorLocal;
        private Vector3 _anchorLocal;
        private Vector3 _anchorWorld;
        private readonly System.Collections.Generic.List<Transform> _followers = new System.Collections.Generic.List<Transform>();
        private readonly System.Collections.Generic.List<Vector3> _followerBasePositions = new System.Collections.Generic.List<Vector3>();

        private DragonPathUiFitter(CinemachinePath path, RectTransform track, Camera camera)
        {
            _path = path;
            _track = track;
            _camera = camera;

            var source = path.m_Waypoints;
            _baseWaypoints = new CinemachinePath.Waypoint[source.Length];
            for (var i = 0; i < source.Length; i++)
            {
                _baseWaypoints[i] = source[i];
            }

            // The path was authored while this canvas scaled with screen height, i.e. while the canvas was
            // reference-height units tall. Without a ScaleWithScreenSize scaler the track keeps its world size.
            var scaler = track.GetComponentInParent<CanvasScaler>();
            if (scaler != null
                && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
                && scaler.referenceResolution.y > 0f)
            {
                _canvasRect = scaler.transform as RectTransform;
                _referenceHeight = scaler.referenceResolution.y;
            }
        }

        public static DragonPathUiFitter Create(CinemachinePath path, RectTransform track, Camera camera)
        {
            if (path == null || path.m_Waypoints == null || path.m_Waypoints.Length == 0)
            {
                return null;
            }

            if (track == null)
            {
                track = FindTrack();
            }

            if (camera == null)
            {
                camera = Camera.main;
            }

            if (track == null || camera == null || !camera.orthographic)
            {
                return null;
            }

            return new DragonPathUiFitter(path, track, camera);
        }

        /// <summary>
        /// A world object placed against the track (the kitten at the path end): it is moved on screen
        /// by the same scale around the track anchor, keeping its depth and size.
        /// </summary>
        public void AddFollower(Transform follower)
        {
            if (follower == null || _followers.Contains(follower))
            {
                return;
            }

            _followers.Add(follower);
            _followerBasePositions.Add(follower.position);
        }

        /// <summary>Fits the path for the current canvas layout.</summary>
        public bool Refit()
        {
            return Fit(true);
        }

        /// <summary>
        /// Cheap per-frame check: re-fits only when the measured canvas scale or the track anchor changed
        /// (canvas settling after start, container resize, rotation). Returns true if the path changed.
        /// </summary>
        public bool FitIfChanged()
        {
            return Fit(false);
        }

        private bool Fit(bool force)
        {
            float scale;
            if (!TryGetTrackScaleRelativeToAuthored(out scale))
            {
                return false;
            }

            if (!TryUpdateAnchorOnPathPlane())
            {
                return false;
            }

            if (!force
                && _applied
                && Mathf.Abs(scale - _appliedScale) < 0.0001f
                && (_anchorLocal - _appliedAnchorLocal).sqrMagnitude < 0.000001f)
            {
                return false;
            }

            _applied = true;
            _appliedScale = scale;
            _appliedAnchorLocal = _anchorLocal;

            var centerLocal = _anchorLocal;

            var waypoints = _path.m_Waypoints;
            if (waypoints == null || waypoints.Length != _baseWaypoints.Length)
            {
                waypoints = new CinemachinePath.Waypoint[_baseWaypoints.Length];
            }

            for (var i = 0; i < _baseWaypoints.Length; i++)
            {
                var source = _baseWaypoints[i];
                var position = source.position;
                position.x = centerLocal.x + (position.x - centerLocal.x) * scale;
                position.z = centerLocal.z + (position.z - centerLocal.z) * scale;

                var waypoint = new CinemachinePath.Waypoint();
                waypoint.position = position;
                waypoint.tangent = source.tangent * scale;
                waypoint.roll = source.roll;
                waypoints[i] = waypoint;
            }

            _path.m_Waypoints = waypoints;
            _path.InvalidateDistanceCache();

            var anchorScreen = _camera.WorldToScreenPoint(_anchorWorld);
            for (var i = 0; i < _followers.Count; i++)
            {
                var follower = _followers[i];
                if (follower == null)
                {
                    continue;
                }

                var baseScreen = _camera.WorldToScreenPoint(_followerBasePositions[i]);
                var targetScreen = new Vector3(
                    anchorScreen.x + (baseScreen.x - anchorScreen.x) * scale,
                    anchorScreen.y + (baseScreen.y - anchorScreen.y) * scale,
                    baseScreen.z);
                follower.position = _followerBasePositions[i] + (_camera.ScreenToWorldPoint(targetScreen) - _camera.ScreenToWorldPoint(baseScreen));
            }

            return true;
        }

        /// <summary>
        /// Track size now / track size at the authored (height-driven) canvas scale. The camera canvas always
        /// spans the view height, so one canvas unit is (view height / canvas height in units) in world space:
        /// the ratio to the authored state is reference height / current canvas height.
        /// </summary>
        private bool TryGetTrackScaleRelativeToAuthored(out float scale)
        {
            scale = 1f;
            if (_canvasRect == null)
            {
                return true;
            }

            var height = _canvasRect.rect.height;
            if (height <= 0.0001f)
            {
                return false;
            }

            scale = _referenceHeight / height;
            return true;
        }

        /// <summary>The point the track scales around (its anchor in the parent rect), projected onto the path plane.</summary>
        private bool TryUpdateAnchorOnPathPlane()
        {
            var parent = _track.parent as RectTransform;
            Vector3 anchorWorld;
            if (parent != null)
            {
                var corners = _corners;
                parent.GetWorldCorners(corners);
                var anchor = (_track.anchorMin + _track.anchorMax) * 0.5f;
                var bottom = Vector3.Lerp(corners[0], corners[3], anchor.x);
                var top = Vector3.Lerp(corners[1], corners[2], anchor.x);
                anchorWorld = Vector3.Lerp(bottom, top, anchor.y);
            }
            else
            {
                anchorWorld = _track.position;
            }

            _anchorWorld = anchorWorld;
            var pathTransform = _path.transform;
            var plane = new Plane(pathTransform.up, pathTransform.position);
            var ray = _camera.ScreenPointToRay(_camera.WorldToScreenPoint(anchorWorld));
            float enter;
            if (!plane.Raycast(ray, out enter))
            {
                return false;
            }

            _anchorLocal = pathTransform.InverseTransformPoint(ray.GetPoint(enter));
            return true;
        }

        private static RectTransform FindTrack()
        {
            var images = Object.FindObjectsOfType<Image>();
            for (var i = 0; i < images.Length; i++)
            {
                var image = images[i];
                if (image != null && image.gameObject.name == "LevelField")
                {
                    return image.rectTransform;
                }
            }

            return null;
        }
    }
}
