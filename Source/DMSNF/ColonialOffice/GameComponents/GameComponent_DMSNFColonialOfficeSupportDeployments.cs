using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>支援服务持久化：工人队结束 tick、火力支援独立冷却（与 DMS permit cooldownDays 对齐）；无监视列表 UI。</summary>
	public sealed class GameComponent_DMSNFColonialOfficeSupportDeployments : GameComponent
	{
		private int laborerEndTick;
		private int mortarFireSupportEndTick;
		private int artilleryFireSupportEndTick;

		public GameComponent_DMSNFColonialOfficeSupportDeployments(Game game)
		{
		}

		internal bool HasActiveLaborers => laborerEndTick > Find.TickManager.TicksGame;

		internal float LaborerDaysRemaining
		{
			get
			{
				int rem = laborerEndTick - Find.TickManager.TicksGame;
				if (rem <= 0)
				{
					return 0f;
				}

				return rem / (float)GenDate.TicksPerDay;
			}
		}

		internal void SetLaborerEndTick(int endTick)
		{
			laborerEndTick = endTick;
		}

		internal void ClearLaborerEndTick()
		{
			laborerEndTick = 0;
		}

		internal void MarkFireSupportUsed(ColonialOfficeFireSupportKind kind, int cooldownTicks)
		{
			int endTick = Find.TickManager.TicksGame + cooldownTicks;
			if (kind == ColonialOfficeFireSupportKind.Artillery)
			{
				artilleryFireSupportEndTick = endTick;
			}
			else
			{
				mortarFireSupportEndTick = endTick;
			}
		}

		internal int FireSupportCooldownTicksRemaining(ColonialOfficeFireSupportKind kind)
		{
			int endTick = kind == ColonialOfficeFireSupportKind.Artillery
				? artilleryFireSupportEndTick
				: mortarFireSupportEndTick;
			int rem = endTick - Find.TickManager.TicksGame;
			return rem > 0 ? rem : 0;
		}

		internal static GameComponent_DMSNFColonialOfficeSupportDeployments TryGet()
		{
			return Current.Game?.GetComponent<GameComponent_DMSNFColonialOfficeSupportDeployments>()!;
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref laborerEndTick, "laborerEndTick", 0);
			Scribe_Values.Look(ref mortarFireSupportEndTick, "mortarFireSupportEndTick", 0);
			Scribe_Values.Look(ref artilleryFireSupportEndTick, "artilleryFireSupportEndTick", 0);
		}
	}
}
