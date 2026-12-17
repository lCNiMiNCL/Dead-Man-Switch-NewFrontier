using UnityEngine;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 蓄能条绘制参数扩展，供 Building_AutoFacilityBuffered 从 Def 读取。
    /// </summary>
    public class ModExtension_PowerBufferBarDraw : DefModExtension
    {
        public Vector2 size = new Vector2(0.9f, 0.055f);
        public Vector3 offset = new Vector3(-0.5f, 0.1f, 0.15f);
        public bool rotateClockwise = true;
    }
}
