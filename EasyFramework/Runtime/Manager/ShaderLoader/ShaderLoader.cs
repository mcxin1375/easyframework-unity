/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using UnityEngine;

namespace EasyFramework
{
    internal class ShaderLoader : Singleton<ShaderLoader>, IShaderLoader, IResRequest
    {
        public bool Alive { get; } = true;
        private readonly Dictionary<string, Shader> _shaderDict = new();
        
        public void Load(string abName)
        {
            FDebug.Log($"ShaderSystem.LoadShader(abName = {abName})");
            foreach (var shader in F.ResLoader.LoadAllAssets<Shader>(abName, this)) TryAdd(shader);
        }
        
        public async ETask LoadAsync(string abName)
        {
            FDebug.Log($"ShaderSystem.LoadShaderAsync(abName = {abName})");
            var shaders = await F.ResLoader.LoadAllAssetsAsync<Shader>(abName, this);
            foreach (var shader in shaders) TryAdd(shader);
        }
        
        public Shader GetShader(string shaderName)
        {
#if UNITY_EDITOR
            return Shader.Find(shaderName);
#else
            return _shaderDict.TryGetValue(shaderName, out var value) ? value : Shader.Find(shaderName);
#endif
        }

        private void TryAdd(Shader shader)
        {
            if (!_shaderDict.TryAdd(shader.name, shader))
            {
                FDebug.LogError($"ShaderManager shader name repeated. name: {shader.name}");
            }
        }
        
    }
}
