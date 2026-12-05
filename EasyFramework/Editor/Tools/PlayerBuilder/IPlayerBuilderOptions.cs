/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using UnityEditor;

namespace EasyFramework.Editor
{
    public interface IPlayerBuilderOptions : IToolExtension
    {
        BuildPlayerOptions GetOptions(bool exportAndroidProject);
    }
}
