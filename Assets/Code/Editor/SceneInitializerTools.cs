using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneInitializerTools
{
    [MenuItem("Tools/Scene Lifecycle/Refresh Active Scene")]
    private static void RefreshActiveScene()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Não existe uma cena ativa válida.");
            return;
        }

        SceneInitializer initializer = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            initializer = root.GetComponentInChildren<SceneInitializer>(true);

            if (initializer != null)
            {
                break;
            }
        }

        if (initializer == null)
        {
            Debug.LogWarning(
                $"A cena '{scene.name}' não possui um SceneInitializer."
            );

            return;
        }

        EditorApplication.delayCall += () =>
        {
            if (initializer != null)
            {
                EditorUtility.SetDirty(initializer);
                SceneView.lastActiveSceneView?.Repaint();
                Debug.Log("Selecione o SceneInitializer e use Refresh Managers From Scene.");
                Selection.activeObject = initializer;
            }
        };
    }
}