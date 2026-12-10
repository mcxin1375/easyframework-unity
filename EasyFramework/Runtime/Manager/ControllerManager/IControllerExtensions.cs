namespace EasyFramework
{
    public static class IControllerExtensions
    {
        public static ETask<T> EnterAsync<T>(this T controller) where T : class, IController => ControllerManager.Instance.EnterAsync(controller);

        public static ETask<T> EnterAsync<T, T1>(this T controller, in T1 p1) where T : class, IController, ITParams<T1>
            => ControllerManager.Instance.EnterAsync<T, T1>(controller, in p1);

        public static ETask<T> EnterAsync<T, T1, T2>(this T controller, in T1 p1, in T2 p2) where T : class, IController, ITParams<T1, T2>
            => ControllerManager.Instance.EnterAsync<T, T1, T2>(controller, in p1, in p2);

        public static ETask<T> EnterAsync<T, T1, T2, T3>(this T controller, in T1 p1, in T2 p2, in T3 p3) where T : class, IController, ITParams<T1, T2, T3>
            => ControllerManager.Instance.EnterAsync<T, T1, T2, T3>(controller, in p1, in p2, in p3);

        public static ETask ExitAsync(this IController controller) => ControllerManager.Instance.ExitAsync(controller);
    }
}
