using System;

namespace EasyFramework
{
    internal interface IInputProvider : IDisposable
    {
        void Update();
    }
}
