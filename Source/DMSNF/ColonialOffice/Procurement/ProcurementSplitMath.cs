using System;
using UnityEngine;

namespace DMSNF.ColonialOffice
{
    /// <summary>
    /// 三项收益比例纠偏：总和 100，每项 ≥ 0（允许两项为 0，如 100/0/0）；至少一项 &gt; 0。
    /// 调节步长由调用方传入（合约特许采办页使用 ±10）。
    /// </summary>
    internal static class ProcurementSplitMath
    {
        internal const int MinPercentPerSlot = 0;

        internal static void ClampTriplet(ref int a, ref int b, ref int c)
        {
            a = Mathf.Clamp(a, 0, 100);
            b = Mathf.Clamp(b, 0, 100);
            c = Mathf.Clamp(c, 0, 100);
            BalanceTo100(ref a, ref b, ref c);
        }

        internal static void AdjustPrimary(ref int primary, ref int otherA, ref int otherB, int deltaPercent)
        {
            int newPrimary = Mathf.Clamp(primary + deltaPercent, 0, 100);
            int remainder = 100 - newPrimary;
            int sumOthers = otherA + otherB;
            int newA;
            int newB;
            if (sumOthers <= 0)
            {
                newA = remainder / 2;
                newB = remainder - newA;
            }
            else
            {
                float wA = otherA / (float)sumOthers;
                newA = (int)Math.Round(remainder * (double)wA, MidpointRounding.AwayFromZero);
                newB = remainder - newA;
            }

            newA = Mathf.Clamp(newA, 0, remainder);
            newB = remainder - newA;

            primary = newPrimary;
            otherA = newA;
            otherB = newB;
            BalanceTo100(ref primary, ref otherA, ref otherB);
        }

        private static void BalanceTo100(ref int a, ref int b, ref int c)
        {
            int sum = a + b + c;
            if (sum == 100)
            {
                return;
            }

            if (sum <= 0)
            {
                a = 50;
                b = 30;
                c = 20;
                return;
            }

            for (int guard = 0; guard < 48 && a + b + c != 100; guard++)
            {
                sum = a + b + c;
                if (sum > 100)
                {
                    TakeFromLargest(ref a, ref b, ref c, sum - 100);
                }
                else
                {
                    GiveToSmallest(ref a, ref b, ref c, 100 - sum);
                }
            }
        }

        private static void TakeFromLargest(ref int a, ref int b, ref int c, int amount)
        {
            while (amount > 0)
            {
                int maxVal = Mathf.Max(a, Mathf.Max(b, c));
                if (maxVal <= 0)
                {
                    break;
                }

                if (a == maxVal)
                {
                    int take = Mathf.Min(amount, a);
                    a -= take;
                    amount -= take;
                    continue;
                }

                if (b == maxVal)
                {
                    int take = Mathf.Min(amount, b);
                    b -= take;
                    amount -= take;
                    continue;
                }

                int takeC = Mathf.Min(amount, c);
                c -= takeC;
                amount -= takeC;
            }
        }

        private static void GiveToSmallest(ref int a, ref int b, ref int c, int amount)
        {
            while (amount > 0)
            {
                int minVal = Mathf.Min(a, Mathf.Min(b, c));
                if (a == minVal)
                {
                    a++;
                    amount--;
                    continue;
                }

                if (b == minVal)
                {
                    b++;
                    amount--;
                    continue;
                }

                c++;
                amount--;
            }
        }
    }
}
