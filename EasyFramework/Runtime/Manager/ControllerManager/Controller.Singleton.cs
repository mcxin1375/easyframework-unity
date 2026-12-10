namespace EasyFramework
{
    public abstract partial class Controller<T> where T : Controller<T>, new()
    {
        private static T _instance;
        public static T Instance
        {
            get
            {
                _instance ??= ControllerManager.Instance.GetOrCreateController<T>();
                return _instance;
            }
        }
    }
}
