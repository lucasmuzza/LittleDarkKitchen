using UnityEngine.SceneManagement;

public sealed class SceneContext
{
    public Scene Scene { get; }
    public SceneLifecycleSystem Lifecycle { get; }

    public string SceneName => Scene.name;

    public SceneContext(Scene scene, SceneLifecycleSystem lifecycle)
    {
        Scene = scene;
        Lifecycle = lifecycle;
    }
}