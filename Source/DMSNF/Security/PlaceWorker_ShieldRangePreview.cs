using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    public class PlaceWorker_ShieldRangePreview : PlaceWorker
    {
        public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing thing = null!)
        {
            base.DrawGhost(def, center, rot, ghostCol, thing);

            CompProperties_ProjectileInterceptor proj = def.GetCompProperties<CompProperties_ProjectileInterceptor>();
            if (proj == null)
                return;

            GenDraw.DrawCircleOutline(center.ToVector3Shifted(), proj.radius);
        }
    }
}
