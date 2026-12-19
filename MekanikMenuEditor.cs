#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mekanik3D.EditorTools
{
    public static class MekanikMenuEditor
    {
        [MenuItem("Mekanik 3D/Ana Menü Sahnesini Aç")]
        public static void OpenMainMenuScene()
        {
            string path = "Assets/Scenes/MainMenu.unity";
            if (System.IO.File.Exists(path))
            {
                EditorSceneManager.OpenScene(path);
            }
            else
            {
                EditorUtility.DisplayDialog("Mekanik 3D", "MainMenu.unity bulunamadı. Play butonuna bastığınızda menü otomatik olarak kurulacaktır.", "Tamam");
            }
        }

        [MenuItem("Mekanik 3D/Menü Tercihlerini Sıfırla")]
        public static void ClearMenuPreferences()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("[Mekanik 3D] Menü ses/gamma tercihleri sıfırlandı.");
        }
    }
}
#endif
