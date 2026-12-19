using UnityEngine;

namespace Mekanik3D
{
    public class MenuBootstrap : MonoBehaviour
    {
        [Tooltip("Başla butonuna basıldığında yüklenecek sahne adı. Boş bırakılırsa yerleşik 3D mekanik önizleme açılır.")]
        [SerializeField] private string gameSceneName = "";

        private static bool _initialized = false;

        private void Awake()
        {
            if (_initialized)
            {
                Destroy(gameObject);
                return;
            }
            _initialized = true;

            MainMenuController controller = GetComponent<MainMenuController>();
            if (controller == null)
                controller = gameObject.AddComponent<MainMenuController>();

            controller.ConfigureAndBuild(gameSceneName);
        }

        private void OnDestroy()
        {
            _initialized = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureMenuInAnyScene()
        {
            if (_initialized) return;

#if UNITY_2023_1_OR_NEWER
            MenuBootstrap existing = FindFirstObjectByType<MenuBootstrap>();
#else
            MenuBootstrap existing = FindObjectOfType<MenuBootstrap>();
#endif
            if (existing != null) return;

            GameObject go = new GameObject("Mekanik3D_MenuBootstrap");
            go.AddComponent<MenuBootstrap>();
        }
    }
}
