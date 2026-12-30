
namespace EasyFramework
{
    /// <summary>按传入的文件系统路径读写，裸文件名相对当前工作目录。读取不存在的文件返回 null。</summary>
    public interface ILocalStorage
    {
        /// <summary>默认实现的 iOS Player 使用临时缓存目录，不适合保存永久存档。</summary>
        string DataPath { get; }
        
        bool Exists(string path);
        void Delete(string path);
        void ClearDirectory(string path);
        
        void WriteAllBytes(string path, byte[] bytes);
        void WriteAllText(string path, string contents);
        
        byte[] ReadAllBytes(string path);
        string ReadAllText(string path);
    }
}
