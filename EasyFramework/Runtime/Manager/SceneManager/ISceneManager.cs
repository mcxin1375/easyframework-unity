using System.Collections.Generic;

namespace EasyFramework
{
    public interface ISceneManager
    {
        IScene ActiveScene { get; }
        IReadOnlyList<IScene> EnterList { get; }

        bool HasEnter<T>() where T : class, IScene, new();
        bool HasActive<T>() where T : class, IScene, new();
        T GetScene<T>() where T : class, IScene;

        ETask<T> EnterAsync<T>() where T : class, IScene, new();
        ETask<T> EnterAsync<T, T1>(in T1 p1) where T : class, IScene, ITParams<T1>, new();
        ETask<T> EnterAsync<T, T1, T2>(in T1 p1, in T2 p2) where T : class, IScene, ITParams<T1, T2>, new();
        ETask<T> EnterAsync<T, T1, T2, T3>(in T1 p1, in T2 p2, in T3 p3) where T : class, IScene, ITParams<T1, T2, T3>, new();

        ETask ExitAsync<T>() where T : class, IScene;

        ETask ExitAllAsync();
    }
}
