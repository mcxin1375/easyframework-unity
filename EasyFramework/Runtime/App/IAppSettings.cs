/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

using System;

namespace EasyFramework
{
    [Reflection(ReflectionMode.Attribute)]
    public partial interface IAppSettings
    {
        string CompanyName { get; }
        string ProductName { get; }
        string AppName { get; }
        string BundleVersion { get; }
        string BundleIdentifier { get; }
        int BuildIndex { get; }
        string DLCBuilderUrl { get; }
        string DLCVersionUrl { get; }
    }

    // // 自动生成
    // public partial interface IAppSettings
    // {
    //     static Type[] Types = new Type[]
    //     {
    //         typeof(TestApp1),
    //         typeof(TestApp2),
    //     };
    // }
}
