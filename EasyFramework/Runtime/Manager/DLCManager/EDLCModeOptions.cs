/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

using System;

namespace EasyFramework
{
    [Flags]
    public enum EDLCModeOptions
    {
        None = 0,
        
        /// <summary>
        /// 基础模式
        /// </summary>
        ResList = 1,

        [Obsolete("Use ResList.")]
        DLC = ResList,
        
        // DLCZip = 2,
    }
}
