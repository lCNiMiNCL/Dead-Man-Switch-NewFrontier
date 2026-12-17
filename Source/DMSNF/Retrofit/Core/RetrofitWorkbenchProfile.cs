using System.Collections.Generic;
using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 工作台能力画像（Workbench Profile）
    /// 在 ThingDef.modExtensions 中声明，用于 Retrofit 白名单匹配。
    /// </summary>
    public class RetrofitWorkbenchProfile : DefModExtension
    {
        /// <summary>
        /// 能力/环境标签，例如：
        /// WorkTable.Bills / Power.Electric / Process.Smith / Cleanliness.Sensitive 等
        /// </summary>
        public List<string> capabilityTags = new List<string>();
    }
}

