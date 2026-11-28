using System;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 试车台环境危害（高温、浓烟、烧伤）的纯计算，便于独立测试。
    /// 距离单位为格；伤害为「每秒」的燃烧伤害，实际施加时用 <see cref="DamagePerInterval"/> 换算。
    /// </summary>
    public static class EngineTestHazardMath
    {
        /// <summary>线性衰减：中心 1.0，边缘 0；超出半径或半径非正返回 0。</summary>
        public static float FalloffAt(float distanceCells, float radiusCells)
        {
            if (radiusCells <= 0f)
            {
                return 0f;
            }

            if (distanceCells <= 0f)
            {
                return 1f;
            }

            if (distanceCells >= radiusCells)
            {
                return 0f;
            }

            return 1f - distanceCells / radiusCells;
        }

        /// <summary>某点每秒受到的燃烧伤害；中心满伤，按距离线性衰减到 0。</summary>
        public static float BurnDamagePerSecondAt(float distanceCells, float radiusCells, float centerDamagePerSecond)
        {
            if (centerDamagePerSecond <= 0f)
            {
                return 0f;
            }

            return centerDamagePerSecond * FalloffAt(distanceCells, radiusCells);
        }

        /// <summary>秒伤害换算成「每 intervalTicks 施加一次」的单次伤害量（60 tick = 1 秒）。</summary>
        public static float DamagePerInterval(float damagePerSecond, int intervalTicks)
        {
            if (damagePerSecond <= 0f || intervalTicks <= 0)
            {
                return 0f;
            }

            return damagePerSecond * intervalTicks / 60f;
        }

        /// <summary>
        /// 热浪对建筑内房间的注热量：按「每秒能量 × 已过 tick」换算，供
        /// <c>GenTemperature.PushHeat</c> 使用（原版 heater 为 21，蒸汽间歇泉为 120）。
        /// </summary>
        public static float HeatEnergyPerInterval(float heatPerSecond, int intervalTicks)
        {
            if (heatPerSecond <= 0f || intervalTicks <= 0)
            {
                return 0f;
            }

            return heatPerSecond * intervalTicks / 60f;
        }

        /// <summary>
        /// 点到矩形的最短距离是否落在 radius 内。按 8 邻格算：取 dx、dz 中较大的一个，
        /// 所以半径 1 恰好覆盖紧贴台体的那一圈（含四个斜角）。
        /// </summary>
        public static bool WithinSquareRadius(float dx, float dz, float radius)
        {
            if (radius <= 0f)
            {
                return false;
            }

            return Math.Max(dx, dz) <= radius;
        }

        /// <summary>
        /// 朝目标温度推进的单次温升：不超过「能量 / 格数」，也不越过目标。
        /// 已经到顶或超过目标返回 0（试车台不会反过来给房间降温）。
        /// </summary>
        public static float HeatStepTowardTarget(
            float energyPerInterval,
            int cellCount,
            float currentTemperature,
            float targetTemperature)
        {
            if (energyPerInterval <= 0f || cellCount <= 0 || targetTemperature <= 0f)
            {
                return 0f;
            }

            float need = targetTemperature - currentTemperature;
            if (need <= 0f)
            {
                return 0f;
            }

            return Math.Min(energyPerInterval / cellCount, need);
        }

        /// <summary>点火浓烟段占试车总进度的比例。</summary>
        public const float IgnitionSmokeFraction = 0.02f;

        /// <summary>收尾收细段占试车总进度的比例。</summary>
        public const float TailSmokeFraction = 0.1f;

        /// <summary>
        /// 试车过程中的烟团生成速率（团/tick）：起步 2% 浓烟 ×4、平段稳定、最后 10% 线性收到 30%。
        /// </summary>
        public static float SmokeRateAt(float progress01, float steadyRatePerTick)
        {
            if (steadyRatePerTick <= 0f)
            {
                return 0f;
            }

            float progress = progress01 < 0f ? 0f : (progress01 > 1f ? 1f : progress01);
            if (progress < IgnitionSmokeFraction)
            {
                return steadyRatePerTick * 4f;
            }

            if (progress > 1f - TailSmokeFraction)
            {
                float tail = (progress - (1f - TailSmokeFraction)) / TailSmokeFraction;
                return steadyRatePerTick * (1f - 0.7f * tail);
            }

            return steadyRatePerTick;
        }
    }
}
