using RimWorld;
using UnityEngine;
using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 改造主 Gizmo 默认贴图：Textures/UI/DMSNF_RetrofitGizmo（无则回退原版安装图标）
    /// </summary>
    [StaticConstructorOnStartup]
    public static class RetrofitGizmoTextures
    {
        public static readonly Texture2D DefaultMainGizmo =
            ContentFinder<Texture2D>.Get("UI/DMSNF_RetrofitGizmo", false) ?? (Texture2D)TexCommand.Install;
    }
}
