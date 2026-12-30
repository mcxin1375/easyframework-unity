using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace EasyFramework.Editor
{
    public class CIBuilder : ToolBase<CIBuilder>
    {
        public override int Order => ToolOrder.CIBuilder;

        protected override void OnSelfExecute()
        {
            var settings = CIBuilderSettings.Instance;
            var steps = GetSteps(settings).ToArray();
            FDebug.Log($"CIBuilder 计划  {string.Join(" → ", steps.Select(step => step.Name))}");
            foreach (var warning in GetWarnings(settings)) FDebug.LogWarning(warning);
            foreach (var step in steps) step.Run();
        }

        internal static IEnumerable<(string Name, Action Run)> GetSteps(CIBuilderSettings settings)
        {
            if (settings.assetImporter) yield return (nameof(AssetImporter), () => AssetImporter.Instance.Execute());
            if (settings.excelImporter) yield return (nameof(ExcelImporter), () => ExcelImporter.Instance.Execute());
            if (settings.assetCreator) yield return (nameof(AssetCreator), () => AssetCreator.Instance.Execute());
            if (settings.assetBuilder) yield return ("AssetBuilder (含 AB、DLC)", () => AssetBuilder.Instance.Execute());
            else
            {
                if (settings.assetBundleBuilder) yield return (nameof(AssetBundleBuilder), () => AssetBundleBuilder.Instance.Execute());
                if (settings.dlcBuilder) yield return (nameof(DLCBuilder), () => DLCBuilder.Instance.Execute());
            }
            if (settings.playerBuilder) yield return (nameof(PlayerBuilder), () => PlayerBuilder.Instance.Execute());
            if (settings.sshUploaderSync) yield return ("SSH 同步上传", () => SSHUploader.Instance.ExecuteSync());
            if (settings.sshUploaderWindow) yield return ("SSH 窗口上传", () => SSHUploader.Instance.Execute());
        }

        internal static IEnumerable<string> GetWarnings(CIBuilderSettings settings)
        {
            if (settings.assetBuilder && (settings.assetBundleBuilder || settings.dlcBuilder))
                yield return "AssetBuilder 已执行 AB、DLC，跳过单独勾选的重复步骤。";
            if (settings.sshUploaderSync && settings.sshUploaderWindow)
                yield return "两个 SSH 入口使用同一份配置，将先同步上传再启动窗口上传。";
        }

        [MenuItem("EasyFramework/Tools/CIBuilder - Execute", priority = ToolOrder.CIBuilder)]
        public static void MenuItem() => Instance.Execute();
    }
}
