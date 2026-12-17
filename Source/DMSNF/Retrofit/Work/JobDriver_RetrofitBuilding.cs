using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 改造工作执行器
    /// </summary>
    public class JobDriver_RetrofitBuilding : JobDriver
    {
        private const TargetIndex BuildingInd = TargetIndex.A;
        private const TargetIndex PartInd = TargetIndex.B;
        
        private Building Building => (Building)this.job.GetTarget(BuildingInd).Thing;
        private Thing Part => this.job.GetTarget(PartInd).Thing;
        
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            int requiredCount = this.job.count > 0 ? this.job.count : 1;
            return this.pawn.Reserve(this.job.targetA, this.job, 1, -1, null, errorOnFailed, false)
                && this.pawn.Reserve(this.job.targetB, this.job, requiredCount, -1, null, errorOnFailed, false);
        }
        
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(BuildingInd);
            
            // 1. 预留建筑
            yield return Toils_Reserve.Reserve(BuildingInd, 1, -1, null, false);
            
            // 2. 预留部件
            yield return Toils_Reserve.Reserve(PartInd, job.count > 0 ? job.count : 1, -1, null, false);
            
            // 3. 前往部件
            yield return Toils_Goto.GotoThing(PartInd, PathEndMode.Touch, false)
                .FailOnDespawnedNullOrForbidden(PartInd)
                .FailOnSomeonePhysicallyInteracting(PartInd);
            
            // 4. 拾取部件
            yield return Toils_Haul.StartCarryThing(PartInd, false, false, false, true, false);
            
            // 5. 前往建筑
            yield return Toils_Goto.GotoThing(BuildingInd, PathEndMode.Touch, false)
                .FailOnDespawnedOrNull(BuildingInd);
            
            // 6. 获取工作量
            CompRetrofittable comp = Building.GetComp<CompRetrofittable>();
            int workAmount = 1000;
            if (comp != null)
            {
                foreach (var retrofit in comp.RetrofitsToInstall())
                {
                    if (retrofit.requiredPart == Part.def)
                    {
                        workAmount = retrofit.workAmount;
                        break;
                    }
                }
            }
            
            // 7. 执行改造工作
            Toil work = Toils_General.Wait(workAmount, TargetIndex.None);
            work.FailOnDespawnedOrNull(BuildingInd);
            work.FailOnCannotTouch(BuildingInd, PathEndMode.Touch);
            work.WithEffect(EffecterDefOf.ConstructMetal, BuildingInd);
            work.WithProgressBarToilDelay(BuildingInd, false, -0.5f);
            work.activeSkill = () => SkillDefOf.Construction;
            yield return work;
            
            // 8. 完成安装
            yield return new Toil
            {
                initAction = delegate
                {
                    // 查找对应的改造定义
                    CompRetrofittable retrofitComp = this.Building.GetComp<CompRetrofittable>();
                    if (retrofitComp != null)
                    {
                        foreach (var retrofit in retrofitComp.RetrofitsToInstall())
                        {
                            if (retrofit.requiredPart == this.Part.def)
                            {
                                int requiredCount = Mathf.Max(retrofit.requiredCount, 1);
                                Thing carried = this.pawn.carryTracker?.CarriedThing!;
                                Thing consumeTarget = carried != null && carried.def == retrofit.requiredPart ? carried : this.Part;
                                if (consumeTarget == null || consumeTarget.stackCount < requiredCount)
                                {
                                    this.EndJobWith(JobCondition.Incompletable);
                                    return;
                                }

                                if (consumeTarget.stackCount == requiredCount)
                                    consumeTarget.Destroy(DestroyMode.Vanish);
                                else
                                    consumeTarget.stackCount -= requiredCount;
                                retrofitComp.InstallRetrofit(retrofit);
                                return;
                            }
                        }
                    }
                    
                    // 如果没找到对应的改造定义，销毁部件并发送信号
                    this.Part.Destroy(DestroyMode.Vanish);
                    this.Building.BroadcastCompSignal("retrofitted");
                },
                defaultCompleteMode = ToilCompleteMode.Instant
            };
        }
    }
}
