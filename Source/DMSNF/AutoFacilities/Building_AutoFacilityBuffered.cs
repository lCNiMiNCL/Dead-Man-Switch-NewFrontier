using UnityEngine;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 带蓄能缓冲的自动化设施建筑：在模型上叠加黄/灰充能条（与 DMSL 频段增幅装置风格一致）。
    /// </summary>
    [StaticConstructorOnStartup]
    public class Building_AutoFacilityBuffered : Building
    {
        private static readonly Vector2 DefaultBarSize = new Vector2(0.9f, 0.055f);
        private static readonly Vector3 DefaultBarOffset = new Vector3(-0.5f, 0.1f, 0.15f);

        private static readonly Material BarFilledMat =
            SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.9f, 0.85f, 0.2f));

        private static readonly Material BarUnfilledMat =
            SolidColorMaterials.SimpleSolidColorMaterial(new Color(38f / 255f, 38f / 255f, 38f / 255f));

        private CompPowerBuffer bufferComp = null!;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            bufferComp = GetComp<CompPowerBuffer>();
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);

            // 兜底：读档/重建时序下若缓存为空则回退一次查询
            CompPowerBuffer buffer = bufferComp ?? GetComp<CompPowerBuffer>();
            if (buffer == null)
                return;

            int maxCharge = buffer.MaxChargeTicks;
            float fillPercent = maxCharge > 0 ? Mathf.Clamp01(buffer.ChargeTicks / (float)maxCharge) : 0f;
            ModExtension_PowerBufferBarDraw ext = def.GetModExtension<ModExtension_PowerBufferBarDraw>();
            Vector2 size = ext?.size ?? DefaultBarSize;
            Vector3 center = drawLoc + (ext?.offset ?? DefaultBarOffset);

            var r = new GenDraw.FillableBarRequest
            {
                center = center,
                size = size,
                fillPercent = fillPercent,
                filledMat = BarFilledMat,
                unfilledMat = BarUnfilledMat
            };

            Rot4 rot = Rotation;
            if (ext == null || ext.rotateClockwise)
                rot.Rotate(RotationDirection.Clockwise);
            r.rotation = rot;
            GenDraw.DrawFillableBar(r);
        }
    }
}
