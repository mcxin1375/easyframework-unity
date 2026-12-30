/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:
//----------------------------------------------------------------*/

using UnityEngine;

namespace EasyFramework
{
    /// <summary>按包加载并常驻持有 Shader。普通业务无需单独卸载。</summary>
    public interface IShaderLoader
    {
        /// <summary>同步注册包内全部 Shader，热更包应先下载。</summary>
        void Load(string abName);
        /// <summary>等待包内 Shader 加载并完成注册。没有匹配项时不增加注册。</summary>
        ETask LoadAsync(string abName);
        /// <summary>按 Shader 名查找，未命中时使用 Shader.Find。Editor 直接使用 Shader.Find，可能返回 null。</summary>
        Shader GetShader(string shaderName);
    }
}
