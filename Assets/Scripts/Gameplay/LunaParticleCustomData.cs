using UnityEngine;

namespace Playeble.Scripts.Gameplay
{
    /// <summary>
    /// Шейдеры Sprite_alpha_Luna / Sprite_add_Luna (копии шейдер-графов оригинала) читают Custom Data частиц
    /// из вершинных потоков: Custom1.x — TEXCOORD0.z, Custom2 — TEXCOORD2. Luna эти потоки не передаёт,
    /// поэтому вне редактора компонент заводит слою свой экземпляр материала и подставляет постоянные значения.
    /// Кривые по времени жизни заменены средним значением. В редакторе ничего не делает.
    /// </summary>
    [RequireComponent(typeof(ParticleSystemRenderer))]
    public sealed class LunaParticleCustomData : MonoBehaviour
    {
        [Tooltip("Только для Luna: значение, которое шейдер получил бы в TEXCOORD0.z (обычно Custom1.x).")]
        [SerializeField] private float _custom1X;

        [Tooltip("Только для Luna: значение, которое шейдер получил бы в TEXCOORD2 (Custom2 в режиме Color).")]
        [ColorUsage(false, true)]
        [SerializeField] private Color _custom2 = new Color(0f, 0f, 0f, 0f);

        private void Awake()
        {
            if (Application.isEditor)
            {
                return;
            }

            var particleRenderer = GetComponent<ParticleSystemRenderer>();
            if (particleRenderer == null)
            {
                return;
            }

            var material = particleRenderer.material;
            if (material == null)
            {
                return;
            }

            material.SetFloat("_LunaUseConstants", 1f);
            material.SetFloat("_LunaCustom1X", _custom1X);
            // SetVector, а не SetColor: значения взяты из линейного проекта оригинала и должны дойти до шейдера как есть.
            material.SetVector("_LunaCustom2", new Vector4(_custom2.r, _custom2.g, _custom2.b, _custom2.a));
        }
    }
}
