using DMSNF.ColonialOffice;
using UnityEngine;
using Verse;

namespace DMSNF
{
	/// <summary>
	/// 物资配给调参门面：从 <c>DMSNF.ColonialOffice.MaterielAllowanceTuningDef</c>（<c>1.6/Defs/ColonialOffice/DMSNF_MaterielAllowanceTuning.xml</c>）读取运行期数值。
	/// 置于根级 <c>DMSNF</c> 命名空间，供根级 <see cref="DMSNF_ModSettings"/> 与配给子系统（<c>DMSNF.ColonialOffice</c>）共用，避免根级反向依赖子系统。
	/// </summary>
	[StaticConstructorOnStartup]
	internal static class MaterielAllowanceTuning
	{
		private const string DefaultDefName = "DMSNF_MaterielAllowanceTuning";

		private static MaterielAllowanceTuningDef _resolved = null!;

		internal static MaterielAllowanceTuningDef Resolved
		{
			get
			{
				if (_resolved == null)
				{
					_resolved = DefDatabase<MaterielAllowanceTuningDef>.GetNamedSilentFail(DefaultDefName);
				}

				return _resolved;
			}
		}

		internal static float HighValueCertStep => Resolved?.highValueCertStep ?? 0.5f;

		internal static float SmallCaliberAllowanceFactor => Resolved?.smallCaliberAllowanceFactor ?? 1.5f;

		internal static float LargeCaliberShellAllowanceFactor => Resolved?.largeCaliberShellAllowanceFactor ?? 0.5f;

		internal static int DefaultRestockIntervalDays
		{
			get
			{
				int d = Resolved?.defaultRestockIntervalDays ?? 7;
				return Mathf.Clamp(d, 1, 30);
			}
		}
	}
}
