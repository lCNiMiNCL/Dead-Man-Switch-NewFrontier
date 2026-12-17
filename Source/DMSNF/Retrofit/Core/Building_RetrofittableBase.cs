using RimWorld;
using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 可改造建筑的基类示例 - 展示如何响应改造信号
    /// 如果不想继承，可以在任何Building中重写ReceiveCompSignal
    /// </summary>
    public class Building_RetrofittableBase : Building
    {
        private CompRetrofittable retrofitComp = null!;
        private CompPowerTrader powerComp = null!;
        
        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            retrofitComp = GetComp<CompRetrofittable>();
            powerComp = GetComp<CompPowerTrader>();
        }
        
        protected override void ReceiveCompSignal(string signal)
        {
            base.ReceiveCompSignal(signal);
            
            if (signal == "retrofitted")
            {
                OnRetrofitted();
            }
        }
        
        /// <summary>
        /// 改造完成后的回调 - 可以在这里添加自定义逻辑
        /// </summary>
        protected virtual void OnRetrofitted()
        {
            // 刷新电力消耗显示
            if (powerComp != null)
            {
                powerComp.SetUpPowerVars();
            }
            
            // 可以在这里添加更多自定义逻辑
            // 例如：更新工作效率、改变外观、添加额外功能等
        }
        
        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            
            if (retrofitComp != null)
            {
                var installed = retrofitComp.GetInstalledRetrofits();
                foreach (var retrofit in installed)
                {
                    baseStr += "\n" + "DMSNF_Retrofit_InspectLine".Translate(retrofit.LabelCap);
                }
            }
            
            return baseStr;
        }
    }
}
