using System.Collections.Generic;
using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 可改造建筑的组件属性
    /// </summary>
    public class CompProperties_Retrofittable : CompProperties
    {
        /// <summary>该建筑支持的改造列表</summary>
        public List<RetrofitDef> retrofits = new List<RetrofitDef>();
        
        /// <summary>是否允许任意改造（测试模式）</summary>
        public bool allowAnyRetrofit = false;

        /// <summary>「改装组件管理」主按钮图标路径（相对 Textures/）；为空则用模组默认 UI/DMSNF_RetrofitGizmo，再不行用原版安装图标</summary>
        public string mainGizmoIconPath = null!;

        public CompProperties_Retrofittable()
        {
            this.compClass = typeof(CompRetrofittable);
        }
    }
}
