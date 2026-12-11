namespace EasyFramework
{
    public abstract partial class Scene<T> where T : Scene<T>, new()
    {
        public static T Instance => SceneManager.Instance.GetOrCreateScene<T>();
    }
}
