using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF.SpaceResearch
{
    /// <summary>
    /// 研究员在试车台上推进空天试验。工作量存在 Comp 上，因此小人吃饭/睡觉打断后
    /// 换人或回来都能继续，不会丢失进度。
    /// </summary>
    public sealed class JobDriver_AerospaceOperation : JobDriver
    {
        private Comp_AerospaceFacility? Facility =>
            job.targetA.Thing?.TryGetComp<Comp_AerospaceFacility>();

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() =>
            {
                Comp_AerospaceFacility? facility = Facility;
                return facility == null
                    || !facility.IsRunning
                    || facility.ActiveActivity == null
                    || !facility.CanStart(facility.ActiveActivity);
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil work = ToilMaker.MakeToil("DMSNF_AerospaceOperation");
            work.defaultCompleteMode = ToilCompleteMode.Never;
            work.tickIntervalAction = TickWork;
            work.WithProgressBar(TargetIndex.A, () => Facility?.Progress01 ?? 0f);
            work.activeSkill = () => SkillDefOf.Intellectual;
            work.AddEndCondition(() =>
                Facility != null && Facility.IsRunning
                    ? JobCondition.Ongoing
                    : JobCondition.Incompletable);
            yield return work;
        }

        private void TickWork(int delta)
        {
            Comp_AerospaceFacility? facility = Facility;
            if (facility == null || !facility.IsRunning)
            {
                ReadyForNextToil();
                return;
            }

            float speed = pawn.GetStatValue(StatDefOf.ResearchSpeed);
            facility.DoWork(speed * delta);
            pawn.skills?.Learn(SkillDefOf.Intellectual, 0.05f * delta);

            if (facility.WorkLeft <= 0f)
            {
                facility.Complete();
                ReadyForNextToil();
            }
        }
    }
}
