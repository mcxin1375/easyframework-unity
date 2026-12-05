/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using UnityEditor.Build.Reporting;

namespace EasyFramework.Editor
{
    public interface IPlayerBuilderReport : IToolExtension
    {
        void OnBuildReport(BuildReport report);
    }
}
