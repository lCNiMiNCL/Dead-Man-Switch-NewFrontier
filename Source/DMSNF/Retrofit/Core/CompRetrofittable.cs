using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 可改造建筑组件：状态字典、统计缓存、改造菜单 Gizmo；<see cref="RecacheStats"/> 同步自动化缓存并与设施 <c>Notify_ThingChanged</c> 去重。
    /// </summary>
    public class CompRetrofittable : ThingComp
    {
        /// <summary>改造状态字典：改造Def -> 状态</summary>
        public Dictionary<RetrofitDef, RetrofitState> RetrofitStates = new Dictionary<RetrofitDef, RetrofitState>();
        
        private System.Text.StringBuilder sb = new System.Text.StringBuilder();
        
        public CompProperties_Retrofittable Props => (CompProperties_Retrofittable)this.props;

        private void EnsureRetrofitStates()
        {
            if (RetrofitStates == null)
                RetrofitStates = new Dictionary<RetrofitDef, RetrofitState>();
        }

        private float cachedWorkSpeedFactor = 0f;
        private float cachedPowerOffset = 0f;
        private float cachedPowerFactorWork = 0f;
        private float cachedPowerFactorIdle = 0f;
        private float cachedOutputFactor = 0f;

        private Texture2D cachedMainGizmoIcon = null!;

        /// <summary>
        /// 重算已安装改造的数值缓存；更新 <c>AutomatableBenches</c>（仅成员变化时通知设施）；若自动化路径未通知则此处兜底 <c>Notify_ThingChanged</c>。
        /// </summary>
        public void RecacheStats(bool notifyFacilities = true)
        {
            EnsureRetrofitStates();
            cachedWorkSpeedFactor = 0f;
            cachedPowerOffset = 0f;
            cachedPowerFactorWork = 0f;
            cachedPowerFactorIdle = 0f;
            cachedOutputFactor = 0f;

            int installedCount = 0;
            foreach (var kvp in RetrofitStates)
            {
                if (kvp.Value != RetrofitState.Installed)
                    continue;

                var retrofit = kvp.Key;
                cachedWorkSpeedFactor += retrofit.workSpeedFactor;
                cachedPowerOffset += retrofit.powerConsumptionOffset;
                cachedPowerFactorWork += retrofit.powerConsumptionFactorWork;
                cachedPowerFactorIdle += retrofit.powerConsumptionFactorIdle;
                cachedOutputFactor += retrofit.outputFactor;
                installedCount++;
            }

            bool automationNotifiedFacilities = DMS.NF.Retrofit.Harmony.DMS_Operate_AutomationRetrofitHelper.UpdateAutomationCache(this);

            // 安装/拆除时显式通知；首次生成/读档只有确有已安装改装时才兜底，
            // 避免无改装建筑在 PostSpawnSetup 阶段触发多余的 RelinkAll。
            if (!automationNotifiedFacilities && (notifyFacilities || installedCount > 0))
            {
                var facilityComp = parent.GetComp<RimWorld.CompAffectedByFacilities>();
                if (facilityComp != null)
                    facilityComp.Notify_ThingChanged();
            }
        }
        
        /// <summary>是否有等待安装的改造</summary>
        public bool NeedsRetrofit
        {
            get
            {
                if (RetrofitStates == null)
                    return false;

                foreach (var kvp in RetrofitStates)
                {
                    if (kvp.Value == RetrofitState.Install)
                        return true;
                }

                return false;
            }
        }

        /// <summary>获取需要安装的改造列表</summary>
        public IEnumerable<RetrofitDef> RetrofitsToInstall()
        {
            foreach (var kvp in RetrofitStates)
            {
                if (kvp.Value == RetrofitState.Install)
                    yield return kvp.Key;
            }
        }

        // 是否有等待卸载的改造
        public bool NeedsUninstall
        {
            get
            {
                if (RetrofitStates == null)
                    return false;

                foreach (var kvp in RetrofitStates)
                {
                    if (kvp.Value == RetrofitState.Uninstall)
                        return true;
                }

                return false;
            }
        }

        // 获取需要卸载的改造列表
        public IEnumerable<RetrofitDef> RetrofitsToUninstall()
        {
            foreach (var kvp in RetrofitStates)
            {
                if (kvp.Value == RetrofitState.Uninstall)
                    yield return kvp.Key;
            }
        }
        
        /// <summary>检查是否已安装某改造</summary>
        public bool HasRetrofit(RetrofitDef retrofit)
        {
            return RetrofitStates.TryGetValue(retrofit, out var state) && state == RetrofitState.Installed;
        }
        
        /// <summary>获取所有已安装的改造</summary>
        public IEnumerable<RetrofitDef> GetInstalledRetrofits()
        {
            foreach (var kvp in RetrofitStates)
            {
                if (kvp.Value == RetrofitState.Installed)
                    yield return kvp.Key;
            }
        }
        
        /// <summary>计算总工作效率加成</summary>
        public float GetWorkSpeedFactor() => cachedWorkSpeedFactor;
        
        /// <summary>计算总电力消耗增加值（固定值，用于 SetUpPowerVars 等）</summary>
        public float GetPowerConsumptionOffset() => cachedPowerOffset;

        /// <summary>计算工作时改造带来的额外电力消耗乘数，用于 Building_WorkTableAutonomous 两档耗电</summary>
        public float GetPowerConsumptionFactorWork() => cachedPowerFactorWork;

        /// <summary>计算空闲时改造带来的额外电力消耗乘数，用于 Building_WorkTableAutonomous 两档耗电</summary>
        public float GetPowerConsumptionFactorIdle() => cachedPowerFactorIdle;

        /// <summary>计算总产出数量加成比例（供 CompFuelAndPowerSpawner 等使用，每批数量乘 (1 + factor)）</summary>
        public float GetOutputFactor() => cachedOutputFactor;

        /// <summary>参与原版 Stat 计算：WorkTableWorkSpeedFactor 乘算 (1 + 改造因子)，与工具柜等 comp 一致，单次计算内只被调一次，无需 Harmony 补丁。</summary>
        public override float GetStatFactor(StatDef stat)
        {
            if (stat == StatDefOf.WorkTableWorkSpeedFactor)
            {
                float factor = GetWorkSpeedFactor();
                if (factor != 0f)
                    return 1f + factor;
            }
            return 1f;
        }
        
        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            
            RecacheStats(notifyFacilities: false);
            // 初始化/读档后主动广播一次，确保依赖 "retrofitted" 的组件（如 FuelSpawner）刷新本地缓存。
            parent.BroadcastCompSignal("retrofitted");

            var mapComp = parent.Map.GetComponent<MapComponent_DMSNF>();
            if (mapComp != null)
            {
                mapComp.Retrofittables.Add(parent);
                mapComp.SyncPendingWork(this);
            }
        }
        
        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);

            if (mode == DestroyMode.Deconstruct && map != null)
                DropInstalledRetrofitPartsOnDeconstruct(map);

            // PostDeSpawn 阶段 map 参数可能为 null（地图销毁/迷你化路径），此处统一判空。
            if (map != null)
            {
                var mapComp = map.GetComponent<MapComponent_DMSNF>();
                if (mapComp != null)
                {
                    mapComp.Retrofittables.Remove(parent);
                    mapComp.RemoveFromPendingWork(parent);
                }
            }

            DMS.NF.Retrofit.Harmony.DMS_Operate_AutomationRetrofitHelper.RemoveFromCache(parent);
        }

        /// <summary>
        /// 拆除建筑时在交互格附近掉落已安装改造的零件；小人卸载会先 <see cref="RemoveRetrofit"/>，不会与此重复掉件。
        /// </summary>
        private void DropInstalledRetrofitPartsOnDeconstruct(Map map)
        {
            if (!(parent is Building) || map == null)
                return;

            EnsureRetrofitStates();
            // PostDeSpawn 阶段 parent.Map 可能已为 null，不能再用 building.InteractionCell。
            // 使用传入 map + 静态计算交互格；失败时回退到 parent.Position，避免拆除时报空引用。
            IntVec3 placeNear = ThingUtility.InteractionCellWhenAt(parent.def, parent.Position, parent.Rotation, map);
            if (!placeNear.IsValid || !placeNear.InBounds(map))
                placeNear = parent.Position;

            foreach (RetrofitDef retrofit in GetInstalledRetrofits())
            {
                ThingDef partDef = retrofit.requiredPart;
                if (partDef == null)
                    continue;

                int remaining = Mathf.Max(retrofit.requiredCount, 1);
                int stackLimit = Mathf.Max(partDef.stackLimit, 1);

                while (remaining > 0)
                {
                    int chunk = Mathf.Min(remaining, stackLimit);
                    Thing part = ThingMaker.MakeThing(partDef);
                    part.stackCount = chunk;
                    GenPlace.TryPlaceThing(part, placeNear, map, ThingPlaceMode.Near);
                    remaining -= chunk;
                }
            }
        }
        
        public override void PostExposeData()
        {
            base.PostExposeData();
            
            Scribe_Collections.Look(ref RetrofitStates, "retrofitStates", LookMode.Def, LookMode.Value);
            
            if (RetrofitStates == null)
                RetrofitStates = new Dictionary<RetrofitDef, RetrofitState>();
        }
        
        /// <summary>安装改造</summary>
        public void InstallRetrofit(RetrofitDef retrofit)
        {
            EnsureRetrofitStates();
            RetrofitStates[retrofit] = RetrofitState.Installed;
            SyncPendingWorkCaches();

            RecacheStats(notifyFacilities: true);

            // 发送信号通知建筑更新
            parent.BroadcastCompSignal("retrofitted");
        }
        
        /// <summary>移除改造</summary>
        public void RemoveRetrofit(RetrofitDef retrofit)
        {
            if (RetrofitStates == null || !RetrofitStates.ContainsKey(retrofit))
                return;
            RetrofitStates[retrofit] = RetrofitState.None;
            SyncPendingWorkCaches();
            RecacheStats(notifyFacilities: true);
            parent.BroadcastCompSignal("retrofitted");
        }
        
        /// <summary>设置改造状态</summary>
        public void SetRetrofitState(RetrofitDef retrofit, RetrofitState state)
        {
            EnsureRetrofitStates();
            RetrofitStates.TryGetValue(retrofit, out var oldState);
            RetrofitStates[retrofit] = state;
            SyncPendingWorkCaches();

            if (oldState != state && (oldState == RetrofitState.Installed || state == RetrofitState.Installed))
            {
                RecacheStats(notifyFacilities: true);
            }
        }

        /// <summary>同步所在 MapComponent 的待安装/待卸载工作集合。</summary>
        private void SyncPendingWorkCaches()
        {
            if (parent?.Map == null)
                return;

            parent.Map.GetComponent<MapComponent_DMSNF>()?.SyncPendingWork(this);
        }

        private string GetRetrofitMenuLabel(RetrofitDef retrofit, RetrofitState state)
        {
            sb.Clear();

            sb.Append(retrofit.label);

            sb.Append(" - ");

            switch (state)
            {
                case RetrofitState.Installed:
                    sb.Append("DMSNF_Retrofit_State_Installed".Translate());
                    break;
                case RetrofitState.Install:
                    sb.Append("DMSNF_Retrofit_State_Install".Translate());
                    break;
                case RetrofitState.None:
                    sb.Append("DMSNF_Retrofit_State_None".Translate());
                    break;
                case RetrofitState.Uninstall:
                    sb.Append("DMSNF_Retrofit_State_Uninstall".Translate());
                    break;
            }
            sb.Append("\n");
            sb.Append("DMSNF_Retrofit_Stats".Translate());
            sb.Append("\n");
            sb.Append(retrofit.GetStatsText());

            return sb.ToString();
        }

        private void HandleRetrofitAction(RetrofitDef retrofit, RetrofitState state)
        {
            // GodMode：直接执行
            if (DebugSettings.godMode)
            {
                if (state == RetrofitState.Installed)
                {
                    RemoveRetrofit(retrofit);
                    return;
                }
                else if (state == RetrofitState.None)
                {
                    InstallRetrofit(retrofit);
                    return;
                }

            }

            // 正常模式：安排工作
            switch (state)
            {
                case RetrofitState.Installed:
                    // 已安装 -> 等待卸载
                    SetRetrofitState(retrofit, RetrofitState.Uninstall);
                    break;

                case RetrofitState.Install:
                    // 取消
                    SetRetrofitState(retrofit, RetrofitState.None);
                    break;

                case RetrofitState.None:
                    // 安装
                    SetRetrofitState(retrofit, RetrofitState.Install);
                    break;
                
                case RetrofitState.Uninstall:
                    // 取消卸载
                    SetRetrofitState(retrofit, RetrofitState.Installed);
                    break;
            }
        }
        private void OpenRetrofitMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();

            foreach (var retrofit in GetApplicableRetrofits())
            {
                EnsureRetrofitStates();
                if (!RetrofitStates.TryGetValue(retrofit, out var state))
                {
                    RetrofitStates[retrofit] = RetrofitState.None;
                    state = RetrofitState.None;
                }

                string label = GetRetrofitMenuLabel(retrofit, state);
                Texture2D icon = retrofit.GetMenuUiIcon();
                options.Add(new FloatMenuOption(label, () =>
                {
                    // 菜单停留期间状态可能已被其他小人改变，点击时重读当前状态，避免按旧快照误操作。
                    EnsureRetrofitStates();
                    RetrofitStates.TryGetValue(retrofit, out var currentState);
                    HandleRetrofitAction(retrofit, currentState);
                },
                icon,
                Color.white
                ));
            }

            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption("DMSNF_Retrofit_Float_Menu_Empty".Translate(), null));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private Texture2D MainGizmoIcon()
        {
            if (cachedMainGizmoIcon == null)
            {
                if (!Props.mainGizmoIconPath.NullOrEmpty())
                    cachedMainGizmoIcon = ContentFinder<Texture2D>.Get(Props.mainGizmoIconPath, false);
                if (cachedMainGizmoIcon == null)
                    cachedMainGizmoIcon = RetrofitGizmoTextures.DefaultMainGizmo;
            }
            return cachedMainGizmoIcon;
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (var gizmo in base.CompGetGizmosExtra())
                yield return gizmo;

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_Retrofit_Gizmo_Label".Translate(),
                defaultDesc = "DMSNF_Retrofit_Gizmo_Desc".Translate(),
                icon = MainGizmoIcon(),
                action = OpenRetrofitMenu
            };
        }
        
        /// <summary>获取适用于此建筑的改造（经 <see cref="RetrofitDef.CanApplyTo"/>，含研究与 God Mode 规则）。</summary>
        private IEnumerable<RetrofitDef> GetApplicableRetrofits()
        {
            // 如果配置了特定改造列表，使用它
            if (Props.retrofits != null && Props.retrofits.Count > 0)
            {
                foreach (var retrofit in Props.retrofits)
                {
                    if (retrofit != null && retrofit.CanApplyTo(parent))
                        yield return retrofit;
                }
            }
            
            // 如果允许任意改造（测试模式），返回所有改造
            if (Props.allowAnyRetrofit)
            {
                foreach (var retrofit in DefDatabase<RetrofitDef>.AllDefs)
                {
                    if (retrofit == null)
                        continue;
                    
                    if (Props.retrofits != null && Props.retrofits.Contains(retrofit))
                        continue;
                    
                    if (retrofit.CanApplyTo(parent))
                        yield return retrofit;
                }
            }
        }
        
        /// <summary>获取安装所需的工作量</summary>
        public int GetWorkAmount(RetrofitDef retrofit)
        {
            return retrofit.workAmount;
        }
    }
}
