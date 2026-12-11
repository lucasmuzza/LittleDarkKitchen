using UnityEngine;

public interface ISceneManager
{
    int InitializationOrder { get; }

    void OnSceneInitialize(SceneContext context);
    void OnSceneShutdown();
}