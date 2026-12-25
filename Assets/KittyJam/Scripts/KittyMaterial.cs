using UnityEngine;

namespace KittyJam
{
    public sealed class KittyMaterial
    {
        public static readonly int ColorId = Shader.PropertyToID("_ColorOffset");
        private static readonly int _centerId = Shader.PropertyToID("_LocalBoundsCenter");
        private static readonly int _extentsId = Shader.PropertyToID("_LocalBoundsExtents");
        private static readonly int _cutoutId = Shader.PropertyToID("_cutout");
        private static readonly int _lightId = Shader.PropertyToID("_LightPower");

        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly Renderer _renderer;
        private readonly int _materialCount;

        public KittyMaterial(Renderer renderer)
        {
            _renderer = renderer;
            _materialCount = renderer.sharedMaterials.Length;
        }

        public void SetColor(int color)
        {
            var bounds = LocalBounds();
            _block.SetFloat(ColorId, color);
            _block.SetVector(_centerId, bounds.center);
            _block.SetVector(_extentsId, new Vector4(bounds.extents.x, bounds.extents.y, bounds.extents.z, 1f));
            Apply();
        }

        public void SetCutout(float cutout)
        {
            _block.SetFloat(_cutoutId, cutout);
            Apply();
        }

        public void SetLight(float light)
        {
            _block.SetFloat(_lightId, light);
            Apply();
        }

        private void Apply()
        {
            for (var i = 0; i < _materialCount; i++)
            {
                _renderer.SetPropertyBlock(_block, i);
            }
        }

        private Bounds LocalBounds()
        {
            var skinned = _renderer as SkinnedMeshRenderer;
            if (skinned != null)
            {
                return RootBoneBounds(skinned.sharedMesh.bounds);
            }

            var filter = _renderer.GetComponent<MeshFilter>();
            return filter != null ? filter.sharedMesh.bounds : new Bounds();
        }

        private static Bounds RootBoneBounds(Bounds mesh)
        {
            var center = new Vector3(mesh.center.x, mesh.center.z, -mesh.center.y);
            var size = new Vector3(mesh.size.x, mesh.size.z, mesh.size.y);
            return new Bounds(center, size);
        }
    }
}
