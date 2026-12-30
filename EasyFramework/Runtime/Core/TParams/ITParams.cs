namespace EasyFramework
{
    /// <summary>窗口、场景和流程的参数接收方。每次实际打开或进入时应用参数。</summary>
    public interface ITParams
    {
        /// <summary>无参泛型调用时执行。生成器默认清空参数字段，手写实现需明确自身的重置规则。</summary>
        void SetParamsDefault() { }
        /// <summary>接收动态调用传入的原数组，允许为 null。自动实现按位置转换，缺少的项使用默认值。</summary>
        void SetParams(object[] tObjects);
    }

    /// <summary>接收一个强类型参数。在 partial 类中可自动生成字段和赋值方法。</summary>
    public interface ITParams<TValue1> : ITParams
    {
        ref readonly TValue1 T1 { get; }
        void SetParams(in TValue1 t1);
    }

    /// <summary>接收两个强类型参数。自动生成的多种重载共享同一位置的参数类型。</summary>
    public interface ITParams<TValue1, TValue2> : ITParams
    {
        ref readonly TValue1 T1 { get; }
        ref readonly TValue2 T2 { get; }
        void SetParams(in TValue1 t1, in TValue2 t2);
    }

    /// <summary>接收三个强类型参数。更多相关数据可封装为一个业务参数类型。</summary>
    public interface ITParams<TValue1, TValue2, TValue3> : ITParams
    {
        ref readonly TValue1 T1 { get; }
        ref readonly TValue2 T2 { get; }
        ref readonly TValue3 T3 { get; }
        void SetParams(in TValue1 t1, in TValue2 t2, in TValue3 t3);
    }
}
