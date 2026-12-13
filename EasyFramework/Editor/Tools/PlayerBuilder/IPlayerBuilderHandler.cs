/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2026/12/13
// describe:
//----------------------------------------------------------------*/

using UnityEditor.Build.Reporting;

namespace EasyFramework.Editor
{
    public interface IPlayerBuilderHandler : IToolExtension
    {
        BuildReport Build(bool exportAndroidProject = false);
    }
}
