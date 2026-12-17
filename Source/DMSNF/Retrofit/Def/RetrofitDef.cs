using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 改造定义 - 定义一种改造方案及其效果。
    /// </summary>
    public class RetrofitDef : Def
    {
        private static readonly List<string> EmptyCapabilityTags = new List<string>();

        /// <summary>改造所需的物品（组件）</summary>
        public ThingDef requiredPart = null!;

        /// <summary>需要的数量（默认1）</summary>
        public int requiredCount = 1;

        /// <summary>研究工作需求（可选）</summary>
        public ResearchProjectDef requiredResearch = null!;

        /// <summary>工作效率因子加成</summary>
        public float workSpeedFactor = 0f;

        /// <summary>电力消耗增加值（瓦特），用于非自动工作台或 SetUpPowerVars 的固定叠加</summary>
        public float powerConsumptionOffset = 0f;

        /// <summary>工作时额外电力消耗乘数（例如 1.5 表示增加 50%，或者 -0.5 表示减少 50%）</summary>
        public float powerConsumptionFactorWork = 0f;

        /// <summary>空闲时额外电力消耗乘数</summary>
        public float powerConsumptionFactorIdle = 0f;

        /// <summary>产出数量加成比例（如 0.25 表示每批产出 +25%，供 CompFuelAndPowerSpawner 等使用）</summary>
        public float outputFactor = 0f;

        /// <summary>安装工作量（ticks）</summary>
        public int workAmount = 1000;

        /// <summary>UI显示的属性描述</summary>
        public List<string> stats = new List<string>();

        /// <summary>浮动菜单等 UI 用图标纹理路径（相对各包 Textures/）；为空则回退到 requiredPart.uiIcon</summary>
        public string uiIconPath = null!;

        [Unsaved(false)]
        private Texture2D cachedMenuUiIcon = null!;

        [Unsaved(false)]
        private bool menuUiIconResolved;

        /// <summary>
        /// 需要命中的工作台能力标签组合：
        /// - 外层列表为 OR（任意一组满足即可）
        /// - 内层列表为 AND（工作台标签需同时包含该组内全部标签）
        /// </summary>
        public List<List<string>> requiredTagGroups = null!;

        /// <summary>可选的分类标签，用于UI分组或后续扩展</summary>
        public List<string> categories = null!;

        /// <summary>
        /// 是否可对此建筑展示/应用改造：需有 <see cref="CompRetrofittable"/> 与 <see cref="RetrofitWorkbenchProfile"/>，
        /// <see cref="requiredTagGroups"/> 命中能力标签；未完成 <see cref="requiredResearch"/> 时在非 God Mode 下为 false。
        /// </summary>
        public bool CanApplyTo(Thing building)
        {
            var comp = (building as ThingWithComps)?.GetComp<CompRetrofittable>();
            if (comp == null)
                return false;

            if (requiredResearch != null && !requiredResearch.IsFinished && !DebugSettings.godMode)
                return false;

            var profile = building.def.GetModExtension<RetrofitWorkbenchProfile>();
            if (profile == null)
                return false;

            var tags = profile.capabilityTags ?? EmptyCapabilityTags;

            // 使用 requiredTagGroups（支持 OR-of-AND）
            if (requiredTagGroups != null && requiredTagGroups.Count > 0)
            {
                bool anyGroupMatched = false;
                foreach (var group in requiredTagGroups)
                {
                    if (group == null || group.Count == 0)
                        continue;

                    // 组内 AND：该组所有标签都必须被工作台 capabilityTags 包含
                    if (group.All(t => tags.Contains(t)))
                    {
                        anyGroupMatched = true;
                        break;
                    }
                }

                if (!anyGroupMatched)
                    return false;
            }
            // 未配置任何标签组时，视为不限制工作台能力标签

            return true;
        }

        /// <summary>改造在浮动菜单等处的图标；优先 uiIconPath，否则 requiredPart.uiIcon，最后 BadTex</summary>
        public Texture2D GetMenuUiIcon()
        {
            if (!menuUiIconResolved)
            {
                menuUiIconResolved = true;
                if (!uiIconPath.NullOrEmpty())
                    cachedMenuUiIcon = ContentFinder<Texture2D>.Get(uiIconPath, false);
                if (cachedMenuUiIcon == null)
                    cachedMenuUiIcon = requiredPart?.uiIcon!;
            }
            return cachedMenuUiIcon ?? BaseContent.BadTex;
        }

        /// <summary>获取统计信息文本（仅使用 Def 中配置的 stats，不自动生成效率与电力消耗行以避免重复与术语不一致）</summary>
        public string GetStatsText()
        {
            if (stats == null || stats.Count == 0)
                return string.Empty;
            return string.Join("\n", stats);
        }
    }
}
