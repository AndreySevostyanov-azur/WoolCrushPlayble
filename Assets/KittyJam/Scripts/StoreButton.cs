using UnityEngine;
using UnityEngine.UI;

namespace KittyJam
{
    [RequireComponent(typeof(Button))]
    public sealed class StoreButton : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(OpenStore);
        }

        private static void OpenStore()
        {
            Luna.Unity.Playable.InstallFullGame();
        }
    }
}
