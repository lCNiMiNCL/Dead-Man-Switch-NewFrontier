using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 火箭试车台：试车进行中显示「装了发动机」的贴图，其余时候显示空机座（闲置）贴图。
    /// 两张图轮廓完全一致（content bbox 都是 352x445），所以共用 def 里的 drawSize/drawOffset，
    /// 切换贴图不会让底座或选中框错位。
    /// 以后若加「安装发动机」步骤，把 <see cref="HasEngine"/> 接上即可变成三态。
    /// </summary>
    public sealed class Building_EngineTestStand : Building
    {
        private const string IdleTexPath = "Things/Building/SpaceProject/EngineTesting/EngineTestStand_Idle";

        private Graphic? idleGraphic;
        private Comp_AerospaceFacility? facility;

        /// <summary>def 的 texPath 是「装了发动机」那张；闲置时切到 _Idle。</summary>
        public override Graphic Graphic
        {
            get
            {
                if (HasEngine || Testing)
                {
                    return base.Graphic;
                }

                if (idleGraphic == null)
                {
                    // 必须把 def 的 GraphicData 一起传进去：drawOffset 是从 GraphicData 取的，
                    // 少了它闲置图按 (0,0,0) 画，和试车图差 0.5 格高度，切换时整台建筑会跳一下。
                    GraphicData? data = def.graphicData;
                    idleGraphic = GraphicDatabase.Get<Graphic_Single>(
                        IdleTexPath,
                        data?.shaderType?.Shader ?? ShaderDatabase.Cutout,
                        data?.drawSize ?? Vector2.one,
                        Color.white,
                        Color.white,
                        data);
                }

                return idleGraphic;
            }
        }

        /// <summary>是否装了发动机。目前没有安装流程，恒为 false；接上安装机制后改成读状态。</summary>
        private bool HasEngine => false;

        /// <summary>是否正在试车。</summary>
        private bool Testing
        {
            get
            {
                if (facility == null)
                {
                    facility = GetComp<Comp_AerospaceFacility>();
                }

                return facility != null && facility.IsRunning;
            }
        }
    }
}
