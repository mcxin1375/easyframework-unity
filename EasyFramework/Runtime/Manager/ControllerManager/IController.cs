namespace EasyFramework
{
    public interface IController
    {
        bool IsEnter { get; }
        bool IsActive { get; }
        void OnCreate();
        ETask OnEnterAsync();
        ETask OnExitAsync();
        void OnSetActive(bool active);
        void OnUpdate();
        void OnLateUpdate();
        void OnDestroy();
    }
}
