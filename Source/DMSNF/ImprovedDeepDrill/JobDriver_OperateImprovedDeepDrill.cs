using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF
{
    public class JobDriver_OperateImprovedDeepDrill : JobDriver
    {
        private CompImprovedDeepDrill CompImprovedDeepDrill =>
            job.targetA.Thing.TryGetComp<CompImprovedDeepDrill>();

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil workToil = new Toil();
            workToil.tickAction = delegate
            {
                CompImprovedDeepDrill comp = CompImprovedDeepDrill;
                if (comp == null)
                {
                    Log.Error("OperateImprovedDeepDrill: CompImprovedDeepDrill is null!");
                    EndJobWith(JobCondition.Errored);
                    return;
                }

                comp.DrillWorkDone(pawn, 1);
                pawn.skills.Learn(SkillDefOf.Mining, 0.065f);
            };

            workToil.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            workToil.FailOnCannotTouch(TargetIndex.A, PathEndMode.InteractionCell);

            workToil.FailOn(() => {
                CompImprovedDeepDrill comp = CompImprovedDeepDrill;
                return comp == null || !comp.CanDrillNow();
            });

            workToil.defaultCompleteMode = ToilCompleteMode.Never;
            workToil.WithProgressBar(TargetIndex.A, () => {
                CompImprovedDeepDrill comp = CompImprovedDeepDrill;
                return comp?.ProgressToNextPortionPercent ?? 0f;
            });

            yield return workToil;
        }
    }
}
