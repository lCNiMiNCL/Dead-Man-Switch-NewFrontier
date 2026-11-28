using System;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>试车事故类型。概率曲线见 <see cref="EngineTestAccidentMath"/>。</summary>
    public enum EngineTestAccidentType
    {
        None = 0,
        Fire = 1,
        Explosion = 2,
        Separation = 3
    }

    /// <summary>
    /// 装药倍率与三类事故的纯数学。不引用 Verse，便于单元测试。
    /// 装药 c ∈ [0.5, 2.0]，数据 = 基础数据 × c。
    /// 火灾：c ≤ 1.0 为 0；1.0→1.5 升到上限的 25%；1.5→2.0 升到上限。
    /// 爆炸：c ≤ 1.5 为 0；之后线性升到上限。
    /// 脱落：c 低于阈值恒为 0，之后线性升到上限。
    /// </summary>
    public static class EngineTestAccidentMath
    {
        public const float MinCharge = 0.5f;
        public const float MaxCharge = 2.0f;

        /// <summary>装药 2.0 时的火灾概率上限。</summary>
        public const float FireCap = 0.40f;

        /// <summary>装药 2.0 时的爆炸概率上限。</summary>
        public const float ExplosionCap = 0.10f;

        /// <summary>装药 2.0 时的脱落概率上限。</summary>
        public const float SeparationCap = 0.04f;

        /// <summary>脱落开始出现的装药倍率。</summary>
        public const float SeparationThresholdCharge = 1.9f;

        /// <summary>黄区上沿（火灾升到上限 25% 的那个点）。</summary>
        private const float YellowTopCharge = 1.5f;

        public static float FireChance(float charge)
        {
            if (charge <= 1f)
            {
                return 0f;
            }

            if (charge <= YellowTopCharge)
            {
                return FireCap * 0.25f * ((charge - 1f) / (YellowTopCharge - 1f));
            }

            float t = (charge - YellowTopCharge) / (MaxCharge - YellowTopCharge);
            return FireCap * (0.25f + 0.75f * Clamp01(t));
        }

        public static float ExplosionChance(float charge)
        {
            if (charge <= YellowTopCharge)
            {
                return 0f;
            }

            float t = (charge - YellowTopCharge) / (MaxCharge - YellowTopCharge);
            return ExplosionCap * Clamp01(t);
        }

        public static float SeparationChance(float charge)
        {
            if (charge < SeparationThresholdCharge)
            {
                return 0f;
            }

            float t = (charge - SeparationThresholdCharge) / (MaxCharge - SeparationThresholdCharge);
            return SeparationCap * Clamp01(t);
        }

        public static float TotalChance(float charge)
        {
            return FireChance(charge) + ExplosionChance(charge) + SeparationChance(charge);
        }

        /// <summary>
        /// 单次掷骰定事故类型；先火后爆最后脱落，与概率从大到小一致。
        /// roll ∈ [0, 1)，由调用方提供以便测试。
        /// </summary>
        public static EngineTestAccidentType RollAccident(float roll, float charge)
        {
            float fire = FireChance(charge);
            if (roll < fire)
            {
                return EngineTestAccidentType.Fire;
            }

            float explosion = fire + ExplosionChance(charge);
            if (roll < explosion)
            {
                return EngineTestAccidentType.Explosion;
            }

            if (roll < explosion + SeparationChance(charge))
            {
                return EngineTestAccidentType.Separation;
            }

            return EngineTestAccidentType.None;
        }

        /// <summary>爆炸半径：装药 1.5 起才有爆炸，半径从 2 格长到 4 格。</summary>
        public static float ExplosionRadius(float charge)
        {
            if (charge <= YellowTopCharge)
            {
                return 0f;
            }

            float t = Clamp01((charge - YellowTopCharge) / (MaxCharge - YellowTopCharge));
            return 2f + 2f * t;
        }

        /// <summary>脱落后到坠落之间的延迟（tick）：装药越大越快砸下来。</summary>
        public static int SeparationCrashDelayTicks(float charge)
        {
            float t = Clamp01((charge - SeparationThresholdCharge) / (MaxCharge - SeparationThresholdCharge));
            return 600 - (int)(300f * t);
        }

        /// <summary>装药倍率吸附到 0.05 的整数倍，并夹在 [min, max]。</summary>
        public static float SnapCharge(float charge, float min, float max, float step)
        {
            if (step <= 0f)
            {
                return Math.Clamp(charge, min, max);
            }

            float snapped = (float)Math.Round(charge / step) * step;
            return Math.Clamp(snapped, min, max);
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}
