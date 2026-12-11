using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[CustomEditor(typeof(SceneInitializer))]
public sealed class SceneInitializerEditor : Editor
{
    private SerializedProperty sceneManagersProperty;

    private void OnEnable()
    {
        sceneManagersProperty = serializedObject.FindProperty("sceneManagers");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(
            sceneManagersProperty,
            includeChildren: true
        );

        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space(10);

        if (GUILayout.Button("Refresh Managers From Scene"))
        {
            RefreshManagers();
        }

        EditorGUILayout.HelpBox(
            "Refreshes the manager references from the current scene. " +
            "Managers are ordered by their InitializationOrder property.",
            MessageType.Info
        );
    }

    private void RefreshManagers()
    {
        SceneInitializer initializer = (SceneInitializer)target;
        Scene scene = initializer.gameObject.scene;

        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("SceneInitializer não pertence a uma cena válida.", initializer);
            return;
        }

        List<MonoBehaviour> managers = new List<MonoBehaviour>();
        HashSet<MonoBehaviour> uniqueManagers = new HashSet<MonoBehaviour>();

        GameObject[] rootObjects = scene.GetRootGameObjects();

        foreach (GameObject root in rootObjects)
        {
            MonoBehaviour[] behaviours =
                root.GetComponentsInChildren<MonoBehaviour>(true);

            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour == null || behaviour == initializer)
                {
                    continue;
                }

                if (behaviour is not ISceneManager sceneManager)
                {
                    continue;
                }

                if (!uniqueManagers.Add(behaviour))
                {
                    continue;
                }

                managers.Add(behaviour);
            }
        }

        managers = managers
            .OrderBy(manager => ((ISceneManager)manager).InitializationOrder)
            .ThenBy(manager => GetHierarchyPath(manager.transform))
            .ToList();

        Undo.RecordObject(initializer, "Refresh Scene Managers");

        SerializedObject serializedInitializer = new SerializedObject(initializer);
        SerializedProperty property =
            serializedInitializer.FindProperty("sceneManagers");

        property.arraySize = managers.Count;

        for (int i = 0; i < managers.Count; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = managers[i];
        }

        serializedInitializer.ApplyModifiedProperties();

        EditorUtility.SetDirty(initializer);
        EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log(
            $"SceneInitializer atualizado: {managers.Count} managers encontrados na cena '{scene.name}'.",
            initializer
        );
    }

    private static string GetHierarchyPath(Transform targetTransform)
    {
        string path = targetTransform.name;
        Transform parent = targetTransform.parent;

        while (parent != null)
        {
            path = $"{parent.name}/{path}";
            parent = parent.parent;
        }

        return path;
    }
}