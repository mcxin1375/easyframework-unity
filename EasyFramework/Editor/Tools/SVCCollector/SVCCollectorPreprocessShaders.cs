/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace EasyFramework.Editor
{

    class SVCCollectorPreprocessShaders : IPreprocessShaders
    {
        private static readonly List<string> ShaderVariantsBuildList = new();
        private static SVCInfo ShaderBuildInfo;
        public static bool Enabled => ShaderBuildInfo != null;
        public int callbackOrder => 0;

        internal static void BeginBuild()
        {
            if (SVCCollectorSettings.Instance.preprocessShaders)
                ShaderBuildInfo = SVCCollectorUtility.CreateShaderVariantCollectionInfo();
        }

        internal static void EndBuild()
        {
            ShaderBuildInfo = null;
            ShaderVariantsBuildList.Clear();
        }

        internal static void WriteReport()
        {
            if (!Enabled) return;
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("---------------------------------- BuildAllVariantsShaderHashSet");
            foreach (var s in ShaderBuildInfo.BuildAllVariantsShaderHashSet) sb.AppendLine(s);
            sb.AppendLine("---------------------------------- ShaderVariantsHashSet");
            foreach (var s in ShaderBuildInfo.ShaderVariantsHashSet) sb.AppendLine(s);

            sb.AppendLine("---------------------------------- ShaderVariantsBuildList");
            foreach (string s in ShaderVariantsBuildList) sb.AppendLine(s);

            FileHelper.CreateDirectory(AssetBundleBuilder.Instance.DebugPlatformPath);
            string debugFile = $"{AssetBundleBuilder.Instance.DebugPlatformPath}/ShaderVariantsBuildDebug.txt";
            File.WriteAllText(debugFile, sb.ToString());
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (!Enabled) return;

            ShaderVariantsBuildList.Add($"----------- OnProcessShader Start: {shader.name} : {snippet.passType} : {data.Count}");

            for (int i = data.Count - 1; i >= 0; i--)
            {
                var cd = data[i];
                if (!ShaderBuildInfo.Contains(shader, snippet, cd)) data.RemoveAt(i);
                else ShaderVariantsBuildList.Add(SVCHelper.ShaderVariantToString(shader, snippet, cd));
            }

            ShaderVariantsBuildList.Add($"----------- OnProcessShader End: {shader.name} : {snippet.passType} : {data.Count}");
        }
    }
}
