using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace DMS.NF.Retrofit
{
    // 改造卸载工作执行器
    public class JobDriver_RetrofitUninstallBuilding : JobDriver
    {
        private const TargetIndex BuildingInd = TargetIndex.A;

        private Building Building => (Building)this.job.GetTarget(BuildingInd).Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return this.pawn.Reserve(this.job.targetA, this.job, 1, -1, null, errorOnFailed, false);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(BuildingInd);

            yield return Toils_Reserve.Reserve(BuildingInd, 1, -1, null, false);

            yield return Toils_Goto.GotoThing(BuildingInd, PathEndMode.Touch, false)
                .FailOnDespawnedOrNull(BuildingInd);

            CompRetrofittable comp = Building.GetComp<CompRetrofittable>();
            RetrofitDef targetRetrofit = null!;
            int workAmount = 1000;
            if (comp != null)
            {
                foreach (var retrofit in comp.RetrofitsToUninstall())
                {
                    targetRetrofit = retrofit;
                    workAmount = retrofit.workAmount;
                    break;
                }
            }

            this.FailOn(() => targetRetrofit == null);

            Toil work = Toils_General.Wait(workAmount, TargetIndex.None);
            work.FailOnDespawnedOrNull(BuildingInd);
            work.FailOnCannotTouch(BuildingInd, PathEndMode.Touch);
            work.WithEffect(EffecterDefOf.ConstructMetal, BuildingInd);
            work.WithProgressBarToilDelay(BuildingInd, false, -0.5f);
            work.activeSkill = () => SkillDefOf.Construction;
            yield return work;

            yield return new Toil
            {
                initAction = delegate
                {
                    CompRetrofittable retrofitComp = Building.GetComp<CompRetrofittable>();
                    if (retrofitComp != null && targetRetrofit != null)
                    {
                        retrofitComp.RemoveRetrofit(targetRetrofit);

                        if (targetRetrofit.requiredPart != null)
                        {
                            int remaining = Mathf.Max(targetRetrofit.requiredCount, 1);
                            int stackLimit = Mathf.Max(targetRetrofit.requiredPart.stackLimit, 1);
                            while (remaining > 0)
                            {
                                int chunk = Mathf.Min(remaining, stackLimit);
                                Thing part = ThingMaker.MakeThing(targetRetrofit.requiredPart);
                                part.stackCount = chunk;
                                GenPlace.TryPlaceThing(part, Building.InteractionCell, Building.Map, ThingPlaceMode.Near);
                                remaining -= chunk;
                            }
                        }
                    }
                },
                defaultCompleteMode = ToilCompleteMode.Instant
            };
        }
    }
}
