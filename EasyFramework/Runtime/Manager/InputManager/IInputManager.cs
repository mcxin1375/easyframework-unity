/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:
//----------------------------------------------------------------*/

using System;
using UnityEngine;

namespace EasyFramework
{
    public interface IInputManager
    {
        /// <summary>主线程派发阶段、指针 ID 和屏幕像素坐标。触摸 ID 在一次接触期间稳定，鼠标为 1001 至 1003，取消按 Up 派发。停用时解绑。</summary>
        event Action<EInputType, int, Vector2> OnInputEvent;
    }
}