/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/11/7
// describe:
//----------------------------------------------------------------*/


namespace EasyFramework
{
    /// <summary>资源持有者。同一个持有者反复加载相同资源只登记一次。</summary>
    public interface IResRequest
    {
        /// <summary>为 true 时阻止自动卸载。变为 false 后还需等待缓存到期和其他持有者释放。</summary>
        bool Alive { get; }
    }
}
