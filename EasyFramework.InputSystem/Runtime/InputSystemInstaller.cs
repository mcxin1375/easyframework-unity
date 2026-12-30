using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("EasyFramework.InputSystem.Tests")]

namespace EasyFramework.InputSystem
{
    internal static class InputSystemInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            InputManager.CreateInputSystemProvider = dispatch => new InputSystemProvider(dispatch);
            UIRootBehaviour.ConfigureInputModule = system =>
            {
                if (!system.TryGetComponent<InputSystemUIInputModule>(out var module))
                    module = system.gameObject.AddComponent<InputSystemUIInputModule>();
                module.enabled = true;
            };
        }
    }
}
