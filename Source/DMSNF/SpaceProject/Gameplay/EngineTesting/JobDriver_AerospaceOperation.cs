using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 研究员在**控制台**前推进被连线试车台的试车。工作量仍存在试车台的 comp 上，
    /// 因此换人/吃饭/睡觉打断后都能继续，进度不会因为换操作员而丢失。
    /// </summary>
    public sealed class JobDriver_AerospaceOperation : JobDriver
    {
        private Comp_AerospaceConsole? Console =>
            job.targetA.Thing?.TryGetComp<Comp_AerospaceConsole>();

        private Comp_AerospaceFacility? Facility => Console?.LinkedStand;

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

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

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
