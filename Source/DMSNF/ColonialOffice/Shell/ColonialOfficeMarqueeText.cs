using System;
using System.Collections.Generic;
using DMSNF;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
    internal static class ColonialOfficeMarqueeText
    {
        internal const string AncientCorpsPackageId = "Aoba.DeadManSwitch.AncientCorps";

        private const int SinglePatternCount = 4;
        private const int DualPatternCount = 4;

        // RenegadeClan 集成：脱序者派系定义名（PackageId: GoGaTio.DeadManSwitch.RenegadeClan）
        private static readonly HashSet<string> RenegadesFactionDefNames = new HashSet<string>
        {
            "DMSRC_RenegadeClan"
        };

        private static bool IsAncientCorpsActive => ModsConfig.IsActive(AncientCorpsPackageId);

        // ══ NEWS 体系（v4：Def 驱动三层解耦：Def 条目 → 新闻池 → 槽位拼装）══
        // 新闻条目改由 NewsEntryDef 维护（1.6/Defs/ColonialOffice/DMSNF_NewsEntries.xml），
        // 第三方模组可纯 XML 追加节点扩展；另预留 ColonialOfficeMarqueeExtension.ExtraNewsKeys 供 Harmony 注入。
        // 旧 Pattern 句型已由 NEWS 体系取代；Pattern 键（含旧 Pattern_1_1 与 Marquee_Fallback）保留于 XML 作注释备份，
        // 代码仅使用独立 Keyed 键 Marquee_Opener（固定开头）与 Marquee_Idle（无语料兜底）。
        // NewsScene / NewsCategory 已移至 Def/NewsEntryDef.cs（public）。

        // 池：按「场景 × 类别」聚合为运行时语料。
        // 单派系槽位使用 Fleet 池（{0}=他派系）；双派系槽位使用 Army 池（{0}=DMS，{1}=他派系）。
        // FriendlyMerged 为 Friendly + Neutral 静态预合并，替代运行时分配。
        private static readonly string[] FleetFriendlyNews = BuildNewsPool(NewsScene.Fleet, NewsCategory.Friendly);
        private static readonly string[] FleetNeutralNews = BuildNewsPool(NewsScene.Fleet, NewsCategory.Neutral);
        private static readonly string[] FleetFriendlyMergedNews = MergeArrays(FleetFriendlyNews, FleetNeutralNews);
        private static readonly string[] FleetHostileNews = BuildNewsPool(NewsScene.Fleet, NewsCategory.Hostile);
        private static readonly string[] FleetPirateNews = BuildNewsPool(NewsScene.Fleet, NewsCategory.PirateOnly);
        private static readonly string[] FleetRenegadesNews = BuildNewsPool(NewsScene.Fleet, NewsCategory.RenegadesOnly);
        private static readonly string[] ArmyFriendlyNews = BuildNewsPool(NewsScene.Army, NewsCategory.Friendly);
        private static readonly string[] ArmyNeutralNews = BuildNewsPool(NewsScene.Army, NewsCategory.Neutral);
        private static readonly string[] ArmyFriendlyMergedNews = MergeArrays(ArmyFriendlyNews, ArmyNeutralNews);
        private static readonly string[] ArmyHostileNews = BuildNewsPool(NewsScene.Army, NewsCategory.Hostile);

        private static string[] BuildNewsPool(NewsScene scene, NewsCategory category)
        {
            List<string> keys = new List<string>();
            foreach (NewsEntryDef entry in DefDatabase<NewsEntryDef>.AllDefsListForReading)
            {
                if (entry.key.NullOrEmpty())
                {
                    continue;
                }

                if (entry.category != category)
                {
                    continue;
                }

                if (entry.scene == scene)
                {
                    keys.Add(entry.key);
                }
            }

            return keys.ToArray();
        }

        private static string[] MergeArrays(string[] a, string[] b)
        {
            if (a.Length == 0) return b;
            if (b.Length == 0) return a;
            string[] merged = new string[a.Length + b.Length];
            a.CopyTo(merged, 0);
            b.CopyTo(merged, a.Length);
            return merged;
        }

        private static NewsCategory ResolveCategoryFor(Faction dmsFac, Faction target, bool useDynamic)
        {
            if (target != null && target.def != null && target.def.defName == "Pirate")
            {
                return NewsCategory.PirateOnly;
            }

            if (IsRenegadesFaction(target!))
            {
                return NewsCategory.RenegadesOnly;
            }

            if (IsHostileFaction(dmsFac, target!))
            {
                return NewsCategory.Hostile;
            }

            if (useDynamic)
            {
                FactionRelation rel = dmsFac.RelationWith(target, false);
                if (rel != null && rel.kind == FactionRelationKind.Ally)
                {
                    return NewsCategory.Friendly;
                }

                int goodwill = dmsFac.GoodwillWith(target);
                if (goodwill < GoodwillFriendlyThreshold)
                {
                    return NewsCategory.Neutral;
                }

                return NewsCategory.Friendly;
            }

            return NewsCategory.Friendly;
        }

        // 单派系槽位选池：Fleet 池（{0}=他派系）；默认模式下 Friendly 合并 Neutral 池（静态预构建）
        private static string[] ResolveFleetPool(NewsCategory category, bool useDynamic)
        {
            switch (category)
            {
                case NewsCategory.PirateOnly:
                    return FleetPirateNews;
                case NewsCategory.RenegadesOnly:
                    return FleetRenegadesNews;
                case NewsCategory.Hostile:
                    return FleetHostileNews;
                case NewsCategory.Neutral:
                    return FleetNeutralNews;
                case NewsCategory.Friendly:
                    return useDynamic ? FleetFriendlyNews : FleetFriendlyMergedNews;
                default:
                    return FleetFriendlyNews;
            }
        }

        // 双派系槽位选池：Army 池（{0}=DMS，{1}=他派系）；默认模式下 Friendly 合并 Neutral 池（静态预构建）；Pirate/Renegades 无专属双派系条目，回退 Hostile 池
        private static string[] ResolveArmyPool(NewsCategory category, bool useDynamic)
        {
            switch (category)
            {
                case NewsCategory.Friendly:
                    return useDynamic ? ArmyFriendlyNews : ArmyFriendlyMergedNews;
                case NewsCategory.Neutral:
                    return ArmyNeutralNews;
                default:
                    return ArmyHostileNews;
            }
        }

        private static readonly HashSet<string> NonHumanFactionDefNames = new HashSet<string>
        {
            "Mechanoid",
            "Insect"
        };

        private static readonly HashSet<string> PermanentEnemyFactionDefNames = new HashSet<string>
        {
            "Mechanoid",
            "Insect",
            "Pirate",
            "HoraxCult",
            "Entities"
        };

        private static readonly HashSet<string> BlacklistedFactionDefNames = new HashSet<string>
        {
            "DMS_AncientCorps",
            "Mechanoid",
            "Insect",
            "HoraxCult",
            "Entities"
        };

        private const int GoodwillFriendlyThreshold = 75;

        internal static string BuildMarquee(Dialog_DMSColonialOffice dlg)
        {
            if (!DMSNF_ModSettings.ResolveColonialOfficeMarqueeEnabled())
            {
                return null!;
            }

            List<string> parts = new List<string>();
            parts.Add("DMSNF_ColonialOffice_Marquee_Opener".Translate());

            string dmsDisplay = ResolveDmsDisplayName(dlg);
            Faction dmsFac = ResolveDmsFaction(dlg);

            if (!dmsDisplay.NullOrEmpty() && dmsFac != null)
            {
                List<Faction> presentFactions = GetAllPresentFactions(dmsFac);

                AppendDmsSinglePatterns(parts, dmsFac, presentFactions, SinglePatternCount);
                AppendDualFactionPatterns(parts, dmsFac, presentFactions, DualPatternCount);
            }

            // 第三方扩展点（Harmony 预留）：追加 ExtraNewsKeys 中的 Keyed 键
            foreach (string key in ColonialOfficeMarqueeExtension.ExtraNewsKeys)
            {
                if (key.NullOrEmpty())
                {
                    continue;
                }

                parts.Add(key.Translate());
            }

            if (parts.Count == 1)
            {
                parts.Add("DMSNF_ColonialOffice_Marquee_Idle".Translate());
            }

            for (int i = parts.Count - 1; i > 0; i--)
            {
                int j = Rand.Range(i, parts.Count);
                (parts[i], parts[j]) = (parts[j], parts[i]);
            }

            return string.Join("    |    ", parts);
        }

        private static void AppendDmsSinglePatterns(List<string> parts, Faction dmsFac, List<Faction> presentFactions, int count)
        {
            if (Find.FactionManager == null || presentFactions == null)
            {
                return;
            }

            List<Faction> candidates = presentFactions;
            List<Faction> targetCandidates;

            if (DMSNF_ModSettings.ResolveUseDynamicDiplomaticRelations())
            {
                // 动态外交关系模式：单派系新闻面向友好与中立派系（排除敌对/海盗，Renegades 例外）
                targetCandidates = candidates.FindAll(f => !IsHostileFaction(dmsFac, f) || IsRenegadesFaction(f));
            }
            else
            {
                // 默认模式：排除敌对派系，但保留 Pirate（PirateOnly 池）和 Renegades（RenegadesOnly 池）
                targetCandidates = candidates.FindAll(f => !IsHostileFaction(dmsFac, f) || IsRenegadesFaction(f) || (f.def != null && f.def.defName == "Pirate"));
            }

            if (targetCandidates.Count == 0)
            {
                return;
            }

            // 确定性选派系：洗牌后顺序取，保证槽位内派系唯一（候选充足时），避免概率性重复
            List<Faction> shuffled = new List<Faction>(targetCandidates);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = Rand.Range(i, shuffled.Count);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            int take = Math.Min(count, shuffled.Count);
            for (int i = 0; i < take; i++)
            {
                Faction target = shuffled[i];

                bool useDynamic = DMSNF_ModSettings.ResolveUseDynamicDiplomaticRelations();
                string[] poolKeys = ResolveFleetPool(ResolveCategoryFor(dmsFac, target, useDynamic), useDynamic);
                if (poolKeys.Length == 0)
                {
                    continue;
                }

                string selectedKey = poolKeys.RandomElement();
                parts.Add(selectedKey.Translate(target.Name));
            }
        }

        private static void AppendDualFactionPatterns(List<string> parts, Faction dmsFac, List<Faction> presentFactions, int count)
        {
            if (Find.FactionManager == null || presentFactions == null)
            {
                return;
            }

            List<Faction> candidates = presentFactions;
            if (candidates.Count == 0)
            {
                return;
            }

            // 确定性选派系：洗牌后顺序取，保证槽位内派系唯一（候选充足时），避免概率性重复
            List<Faction> shuffled = new List<Faction>(candidates);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = Rand.Range(i, shuffled.Count);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            int take = Math.Min(count, shuffled.Count);
            for (int i = 0; i < take; i++)
            {
                Faction target = shuffled[i];

                bool useDynamic = DMSNF_ModSettings.ResolveUseDynamicDiplomaticRelations();
                string[] poolKeys = ResolveArmyPool(ResolveCategoryFor(dmsFac, target, useDynamic), useDynamic);
                if (poolKeys.Length == 0)
                {
                    continue;
                }

                string selectedKey = poolKeys.RandomElement();
                parts.Add(selectedKey.Translate(dmsFac.Name, target.Name));
            }
        }

        private static bool IsBlacklistedFaction(Faction fac)
        {
            if (fac == null || fac.def == null)
            {
                return false;
            }

            string defName = fac.def.defName;

            if (defName == "DMS_AncientCorps" && !IsAncientCorpsActive)
            {
                return false;
            }

            return BlacklistedFactionDefNames.Contains(defName);
        }

        /// <summary>
        /// 检测派系是否为"脱序者"(Renegades)（RenegadeClan 集成：PackageId GoGaTio.DeadManSwitch.RenegadeClan）。
        /// 脱序者是殖民舰队中的分裂分子，私自启用封存科技，走 RenegadesOnly 专属新闻池。
        /// </summary>
        private static bool IsRenegadesFaction(Faction fac)
        {
            if (fac == null || fac.def == null)
            {
                return false;
            }

            return RenegadesFactionDefNames.Contains(fac.def.defName);
        }

        private static bool IsNonHumanFaction(Faction fac)
        {
            if (fac == null || fac.def == null)
            {
                return false;
            }

            return NonHumanFactionDefNames.Contains(fac.def.defName) || !fac.def.humanlikeFaction;
        }

        private static bool IsPermanentEnemyFaction(Faction fac)
        {
            if (fac == null || fac.def == null)
            {
                return false;
            }

            if (fac.def.permanentEnemy)
            {
                return true;
            }

            return PermanentEnemyFactionDefNames.Contains(fac.def.defName);
        }

        private static bool IsHostileFaction(Faction dmsFac, Faction other)
        {
            if (dmsFac == null || other == null)
            {
                return false;
            }

            if (IsNonHumanFaction(other))
            {
                return true;
            }

            if (IsPermanentEnemyFaction(other))
            {
                return true;
            }

            if (dmsFac.HostileTo(other))
            {
                return true;
            }

            if (dmsFac.def.PermanentlyHostileTo(other.def))
            {
                return true;
            }

            return false;
        }

        private static List<Faction> GetAllPresentFactions(Faction dmsFac)
        {
            List<Faction> result = new List<Faction>();
            if (Find.FactionManager == null || dmsFac == null)
            {
                return result;
            }

            HashSet<Faction> presentFactions = BuildPresentFactionSet();

            foreach (Faction fac in Find.FactionManager.AllFactionsListForReading)
            {
                if (fac.def == dmsFac.def)
                {
                    continue;
                }

                if (fac.IsPlayer)
                {
                    continue;
                }

                // 隐藏派系不参与新闻（Renegades 除外）
                if (fac.def.hidden && !IsRenegadesFaction(fac))
                {
                    continue;
                }

                if (IsBlacklistedFaction(fac))
                {
                    continue;
                }

                if (!presentFactions.Contains(fac) && !IsRenegadesFaction(fac))
                {
                    continue;
                }

                result.Add(fac);
            }

            return result;
        }

        private static HashSet<Faction> BuildPresentFactionSet()
        {
            HashSet<Faction> present = new HashSet<Faction>();

            if (Find.WorldObjects != null)
            {
                foreach (Settlement s in Find.WorldObjects.Settlements)
                {
                    if (s.Faction != null && (!s.Faction.def.hidden || IsRenegadesFaction(s.Faction)) && !IsBlacklistedFaction(s.Faction))
                    {
                        present.Add(s.Faction);
                    }
                }
            }

            if (Find.WorldPawns != null)
            {
                foreach (Pawn p in Find.WorldPawns.AllPawnsAlive)
                {
                    if (p.Faction != null && (!p.Faction.def.hidden || IsRenegadesFaction(p.Faction)) && !IsBlacklistedFaction(p.Faction))
                    {
                        present.Add(p.Faction);
                    }
                }
            }

            return present;
        }

        private static string ResolveDmsDisplayName(Dialog_DMSColonialOffice dlg)
        {
            Faction fac = ResolveDmsFaction(dlg);
            if (fac != null)
            {
                return fac.Name;
            }

            FactionDef def = DMSArmyFactionUtil.DMSArmyFactionDef;
            if (def == null)
            {
                return string.Empty;
            }

            return def.LabelCap.Resolve();
        }

        private static Faction ResolveDmsFaction(Dialog_DMSColonialOffice dlg)
        {
            if (DMSArmyFactionUtil.IsDMSArmyFaction(dlg.ContactFaction))
            {
                return dlg.ContactFaction;
            }

            FactionDef def = DMSArmyFactionUtil.DMSArmyFactionDef;
            if (def == null)
            {
                return null!;
            }

            if (Find.FactionManager == null)
            {
                return null!;
            }

            return Find.FactionManager.FirstFactionOfDef(def);
        }
    }
}
