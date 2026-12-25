using UnityEngine;

namespace KittyJam
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class RopeStrip : MonoBehaviour
    {
        private const int Segments = 32;
        private const float Unit = 1.696f;
        private const float Wavelength = 6f;
        private const float WaveSpeed = 16f;
        private const float WaveAmplitude = 1f;
        private const float PeakPosition = 0.75f;
        private const float PeakFalloff = 0.33f;
        private const float NoiseSpeed = 12f;
        private const float NoiseAmount = 0.5f;
        private const float NoisePerWave = 0.5f;
        private const float AnchorLength = 2f;
        private const float StartInfluence = 0.1f;
        private const float EndAmplitude = 0.5f;
        private const float EndSpeed = 16f;
        private const float EndHarmonicRatio = 2.3f;
        private const float EndHarmonicWeight = 0.4f;
        private const float CapUv = 0.135f;
        private const float CapLength = 0.54f;
        private const float RevealFraction = 0.33f;
        private const float RevealDuration = 0.15f;

        [SerializeField] private float _startThickness = 0.4f;
        [SerializeField] private float _endThickness = 0.355f;

        private readonly Vector3[] _centers = new Vector3[Segments + 1];
        private readonly Vector3[] _vertices = new Vector3[(Segments + 1) * 2];
        private readonly Vector2[] _uvs = new Vector2[(Segments + 1) * 2];
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private KittyMaterial _material;
        private float _phase;
        private float _endPhase;
        private float _harmonicPhase;
        private float _noiseSeed;
        private float _appear;
        private float _hide = 1f;
        private bool _shown;
        private Vector3 _start;
        private Vector3 _end;
        private Vector3 _endAxis;

        public void Show(int color)
        {
            Initialize();
            if (_shown)
            {
                return;
            }

            _shown = true;
            if (!_renderer.enabled)
            {
                _appear = 0f;
            }

            _hide = 0f;
            _renderer.enabled = true;
            _material.SetColor(color);
        }

        public void Hide()
        {
            _shown = false;
        }

        public void SetPose(Vector3 start, Vector3 end, Vector3 endAxis)
        {
            _start = start;
            _end = end;
            _endAxis = endAxis;
        }

        public void Tick(Transform view, float deltaTime)
        {
            if (_renderer == null || !_renderer.enabled)
            {
                return;
            }

            _appear = Mathf.MoveTowards(_appear, 1f, deltaTime / RevealDuration);
            _hide = Mathf.MoveTowards(_hide, _shown ? 0f : 1f, deltaTime / RevealDuration);
            if (!_shown && _hide >= 1f)
            {
                _renderer.enabled = false;
                return;
            }

            Rebuild(view.forward);
        }

        private void Rebuild(Vector3 viewForward)
        {
            var span = _end - _start;
            var length = span.magnitude;
            if (length < 0.1f)
            {
                return;
            }

            var direction = span / length;
            var side = Vector3.Cross(direction, viewForward).normalized;
            var from = 1f - Mathf.Lerp(RevealFraction, 1f, _appear);
            var to = Mathf.Lerp(1f, RevealFraction, _hide);
            var units = length / Unit;
            var lengthFactor = Mathf.Lerp(0.2f, 1f, Mathf.InverseLerp(1f, 20f, units));
            var endOffset = _endAxis.normalized * EndWave();
            for (var i = 0; i <= Segments; i++)
            {
                var progress = Progress(i, length * (to - from));
                var fraction = Mathf.Lerp(from, to, progress);
                var wave = Wave(fraction * units, progress, (to - from) * units) * lengthFactor * Unit;
                var pull = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1f, progress));
                _centers[i] = _start + span * fraction + side * wave + endOffset * pull;
            }

            WriteMesh(viewForward, length * (to - from));
        }

        private void WriteMesh(Vector3 viewForward, float length)
        {
            for (var i = 0; i <= Segments; i++)
            {
                var previous = _centers[Mathf.Max(0, i - 1)];
                var next = _centers[Mathf.Min(Segments, i + 1)];
                var normal = Vector3.Cross(next - previous, viewForward).normalized;
                var progress = Progress(i, length);
                var half = normal * (Mathf.Lerp(_startThickness, _endThickness, progress) * 0.5f);
                _vertices[i * 2] = _centers[i] - half;
                _vertices[i * 2 + 1] = _centers[i] + half;
                var u = i == 0 ? 0f : i == Segments ? 1f : Mathf.Lerp(CapUv, 1f - CapUv, (i - 1f) / (Segments - 2f));
                _uvs[i * 2] = new Vector2(u, 0f);
                _uvs[i * 2 + 1] = new Vector2(u, 1f);
            }

            _mesh.vertices = _vertices;
            _mesh.uv = _uvs;
            _mesh.RecalculateBounds();
        }

        private float Progress(int index, float length)
        {
            if (index == 0 || index == Segments)
            {
                return index == 0 ? 0f : 1f;
            }

            var cap = Mathf.Min(0.3f, _startThickness * CapLength / Mathf.Max(0.01f, length));
            return Mathf.Lerp(cap, 1f - cap, (index - 1f) / (Segments - 2f));
        }

        private float Wave(float distance, float progress, float drawn)
        {
            var wave = Mathf.Sin(Mathf.PI * 2f / Wavelength * distance - WaveSpeed * Time.time + _phase);
            var noise = (Mathf.PerlinNoise(_noiseSeed + distance / Wavelength * NoisePerWave, Time.time * NoiseSpeed) - 0.5f) * 2f;
            var fromStart = progress * drawn;
            var startEnvelope = Mathf.Lerp(StartInfluence, 1f, Mathf.SmoothStep(0f, 1f, fromStart / AnchorLength));
            var endEnvelope = Mathf.SmoothStep(0f, 1f, (drawn - fromStart) / AnchorLength);
            var toPeak = progress < PeakPosition ? (PeakPosition - progress) / PeakPosition : (progress - PeakPosition) / (1f - PeakPosition);
            var peakEnvelope = Mathf.Lerp(1f, Mathf.SmoothStep(0f, 1f, 1f - toPeak), PeakFalloff);
            return wave * WaveAmplitude * startEnvelope * endEnvelope * peakEnvelope * Mathf.Max(0f, 1f + noise * NoiseAmount);
        }

        private float EndWave()
        {
            var phase = Time.time * EndSpeed + _endPhase;
            var wave = (Mathf.Sin(phase) + EndHarmonicWeight * Mathf.Sin(phase * EndHarmonicRatio + _harmonicPhase)) / (1f + EndHarmonicWeight);
            return wave * EndAmplitude * Unit;
        }

        private void Initialize()
        {
            if (_mesh != null)
            {
                return;
            }

            _renderer = GetComponent<MeshRenderer>();
            _material = new KittyMaterial(_renderer);
            _renderer.enabled = false;
            _phase = Random.Range(0f, Mathf.PI * 2f);
            _endPhase = Random.Range(0f, Mathf.PI * 2f);
            _harmonicPhase = Random.Range(0f, Mathf.PI * 2f);
            _noiseSeed = Random.Range(0f, 100f);
            _mesh = new Mesh { name = "Rope" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.uv = _uvs;
            _mesh.triangles = Triangles();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private static int[] Triangles()
        {
            var triangles = new int[Segments * 6];
            for (var i = 0; i < Segments; i++)
            {
                var vertex = i * 2;
                var index = i * 6;
                triangles[index] = vertex;
                triangles[index + 1] = vertex + 1;
                triangles[index + 2] = vertex + 2;
                triangles[index + 3] = vertex + 2;
                triangles[index + 4] = vertex + 1;
                triangles[index + 5] = vertex + 3;
            }

            return triangles;
        }
    }
}
