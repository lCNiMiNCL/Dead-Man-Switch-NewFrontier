using System;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 叠加层绘制的兜底诊断（用来抓"没有托管堆栈"的那次崩溃）。
    ///
    /// 背景：选中铺轨建筑或开着全局方向叠加层时，游戏曾在绘制阶段抛过一次空引用异常，
    /// 但 Unity 的未处理异常上报（RegisterUECatcher）没有留下托管堆栈，排查时完全没有线索。
    /// 所以给这几个高频绘制入口套一层 try/catch：
    /// - 出错时用 <see cref="Log.ErrorOnce"/> 打出**带堆栈**的错误，同一对象只报一次，不刷屏；
    /// - 顺手把这一层叠加图丢掉，不让它把整局游戏带走（丢的只是画线，不影响任何模拟逻辑）。
    ///
    /// 刻意保持"哑"：只写日志，不改任何游戏状态。确认没有崩溃后可以整体移除。
    /// </summary>
    internal static class RailDrawGuard
    {
        /// <summary>上报一个绘制异常：带堆栈记录一次（同一对象只报一次），并让这一层叠加图当帧不画。</summary>
        public static void Report(string label, Thing? context, Exception ex)
        {
            string what = context == null
                ? label
                : label + "（" + (context.def?.defName ?? "?") + " #" + context.thingIDNumber + "）";

            Log.ErrorOnce("[DMSNF] 轨道叠加层绘制异常：" + what + "：" + ex, ("DMSNF.RailDrawGuard." + what).GetHashCode());
        }
    }
}
