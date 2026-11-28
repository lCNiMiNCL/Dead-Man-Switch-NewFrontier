using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using DMSNF.SpaceProject;

namespace DMSNF.SpaceProject.Program
{
    /// <summary>
    /// 存档级航天计划状态：全局航天数据池，以及每个航天活动的完成次数。
    /// 完成次数既用于判断试验记录，也用于计算重复完成时的递减数据奖励。
    /// </summary>
    public sealed class GameComponent_DMSNFAerospaceProgram : GameComponent
    {
        private float aerospaceData;
        private Dictionary<AerospaceActivityDef, int> completionCounts =
            new Dictionary<AerospaceActivityDef, int>();

        private List<AerospaceActivityDef>? keysWorkingList;
        private List<int>? valuesWorkingList;

        private static GameComponent_DMSNFAerospaceProgram? cached;
        private static Game? cachedGame;

        public GameComponent_DMSNFAerospaceProgram(Game game)
        {
        }

        public static GameComponent_DMSNFAerospaceProgram? CompSafe
        {
            get
            {
                Game? game = Current.Game;
                if (game == null)
                {
                    cached = null;
                    cachedGame = null;
                    return null;
                }

                if (cachedGame != game)
                {
                    cachedGame = game;
                    cached = game.GetComponent<GameComponent_DMSNFAerospaceProgram>();
                }

                return cached;
            }
        }

        public float AerospaceData => aerospaceData;

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            EnsureInitialized();
            cached = this;
            cachedGame = Current.Game;
        }

        public int GetCompletionCount(AerospaceActivityDef activity)
        {
            if (activity == null)
            {
                return 0;
            }

            return completionCounts.TryGetValue(activity, out int count) ? count : 0;
        }

        public bool HasTestRecord(AerospaceActivityDef activity)
        {
            return activity != null
                && activity.grantsTestRecord
                && GetCompletionCount(activity) > 0;
        }

        public float AddData(float amount)
        {
            if (amount <= 0f)
            {
                return 0f;
            }

            aerospaceData += amount;
            return amount;
        }

        /// <summary>开发者菜单：直接加数据。</summary>
        public void DebugAddData(float amount)
        {
            AddData(amount);
        }

        /// <summary>开发者菜单：给所有带记录的试验补上第一条记录。</summary>
        public void DebugGrantAllRecords()
        {
            EnsureInitialized();
            foreach (AerospaceActivityDef activity in DefDatabase<AerospaceActivityDef>.AllDefsListForReading)
            {
                if (activity.grantsTestRecord && GetCompletionCount(activity) == 0)
                {
                    completionCounts[activity] = 1;
                }
            }
        }

        /// <summary>开发者菜单：清空数据池与完成次数。</summary>
        public void DebugReset()
        {
            aerospaceData = 0f;
            EnsureInitialized();
            completionCounts.Clear();
        }

        /// <summary>
        /// 记录一次活动完成，并返回本次获得的航天数据。
        /// 首次完成使用 firstCompletionData；之后第 n 次重复使用 multiplier^n 递减。
        /// </summary>
        public float RegisterActivityCompletion(AerospaceActivityDef activity)
        {
            return RegisterActivityCompletion(activity, 1f);
        }

        /// <summary>
        /// 带装药倍率的完成登记：装药越高数据越多，倍率由试车台按本次装药给出。
        /// </summary>
        public float RegisterActivityCompletion(AerospaceActivityDef activity, float rewardMultiplier)
        {
            if (activity == null)
            {
                return 0f;
            }

            EnsureInitialized();
            int priorCount = GetCompletionCount(activity);
            float awarded = AerospaceProgramMath.CalculateCompletionReward(
                activity.firstCompletionData,
                activity.repeatDataMultiplier,
                priorCount);

            if (rewardMultiplier > 0f)
            {
                awarded *= rewardMultiplier;
            }

            if (awarded > 0f)
            {
                AddData(awarded);
            }

            completionCounts[activity] = priorCount + 1;
            return awarded;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref aerospaceData, "dmsnfAerospaceData", 0f);
            Scribe_Collections.Look(
                ref completionCounts,
                "dmsnfActivityCompletionCounts",
                LookMode.Def,
                LookMode.Value,
                ref keysWorkingList,
                ref valuesWorkingList);

            if (completionCounts == null)
            {
                completionCounts = new Dictionary<AerospaceActivityDef, int>();
            }
        }

        private void EnsureInitialized()
        {
            if (completionCounts == null)
            {
                completionCounts = new Dictionary<AerospaceActivityDef, int>();
            }
        }
    }
}
