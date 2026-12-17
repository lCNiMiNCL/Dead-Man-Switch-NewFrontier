using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 持久化征购合约页三项收益比例与军事支援接收人；不参与白银/配额结算逻辑本身。
	/// </summary>
	public sealed class GameComponent_DMSNFColonialOfficeProcurementSplit : GameComponent
	{
		/// <summary>
		/// RimWorld 通过 <c>Activator.CreateInstance(type, game)</c> 为每个存档实例化全部 <see cref="GameComponent"/> 子类；基类无带参构造，勿写 <c>base(game)</c>。
		/// </summary>
		public GameComponent_DMSNFColonialOfficeProcurementSplit(Game game)
		{
		}

		private int silverPercent = 50;
		private int quotaPercent = 30;
		private int militaryPercent = 20;
		private Pawn favorRecipientPawn = null!;
		private Pawn lastOfficeNegotiatorPawn = null!;

		[Unsaved(false)]
		private bool warnedInvalidRecipient;

		internal int SilverPercent => silverPercent;
		internal int QuotaPercent => quotaPercent;
		internal int MilitaryPercent => militaryPercent;
		internal Pawn FavorRecipient => favorRecipientPawn;
		internal Pawn LastOfficeNegotiator => lastOfficeNegotiatorPawn;

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref silverPercent, "silverPct", 50);
			Scribe_Values.Look(ref quotaPercent, "quotaPct", 30);
			Scribe_Values.Look(ref militaryPercent, "militaryPct", 20);
			Scribe_References.Look(ref favorRecipientPawn, "favorRecipient");
			Scribe_References.Look(ref lastOfficeNegotiatorPawn, "lastOfficeNegotiator");
			ProcurementSplitMath.ClampTriplet(ref silverPercent, ref quotaPercent, ref militaryPercent);
			if (Scribe.mode == LoadSaveMode.PostLoadInit)
			{
				ColonialOfficeRoyaltyIntegration.RedistributeMilitaryPercentToSilverQuota(ref silverPercent, ref quotaPercent, ref militaryPercent);
				if (favorRecipientPawn != null && !ProcurementMilitaryRecipientUtility.IsEligible(favorRecipientPawn))
				{
					favorRecipientPawn = null!;
				}
			}
		}

		public override void GameComponentTick()
		{
			base.GameComponentTick();
			if (!ColonialOfficeRoyaltyIntegration.SupportsMilitaryPayoutSplit)
			{
				return;
			}

			TryWarnInvalidStoredRecipient();
		}

		internal static GameComponent_DMSNFColonialOfficeProcurementSplit TryGet()
		{
			return Current.Game?.GetComponent<GameComponent_DMSNFColonialOfficeProcurementSplit>()!;
		}

		internal void RecordOfficeNegotiator(Pawn negotiator)
		{
			if (negotiator != null && negotiator.Faction == Faction.OfPlayer)
			{
				lastOfficeNegotiatorPawn = negotiator;
			}
		}

		internal void SetFavorRecipient(Pawn pawn)
		{
			if (!ProcurementMilitaryRecipientUtility.IsEligible(pawn))
			{
				return;
			}

			favorRecipientPawn = pawn;
			warnedInvalidRecipient = false;
		}

		internal void TryWarnInvalidStoredRecipient()
		{
			if (favorRecipientPawn == null || ProcurementMilitaryRecipientUtility.IsEligible(favorRecipientPawn))
			{
				warnedInvalidRecipient = false;
				return;
			}

			if (warnedInvalidRecipient)
			{
				return;
			}

			GameComponent_DMSNFColonialOfficeProcurement proc = GameComponent_DMSNFColonialOfficeProcurement.TryGet();
			if (proc == null || proc.IsCompleted || proc.Defaulted || !proc.IsSigned)
			{
				return;
			}

			warnedInvalidRecipient = true;
			Pawn bad = favorRecipientPawn;
			favorRecipientPawn = null!;
			Messages.Message(
				"DMSNF_ColonialOffice_Contract_MilitaryRecipient_Invalid".Translate(bad.LabelShort),
				MessageTypeDefOf.CautionInput);
		}

		internal void AdjustSilver(int deltaPercent)
		{
			ProcurementSplitMath.AdjustPrimary(ref silverPercent, ref quotaPercent, ref militaryPercent, deltaPercent);
		}

		internal void AdjustQuota(int deltaPercent)
		{
			ProcurementSplitMath.AdjustPrimary(ref quotaPercent, ref silverPercent, ref militaryPercent, deltaPercent);
		}

		internal void AdjustMilitary(int deltaPercent)
		{
			ProcurementSplitMath.AdjustPrimary(ref militaryPercent, ref silverPercent, ref quotaPercent, deltaPercent);
		}

		/// <summary>
		/// 一次性写入三项比例（如 UI 确认后）；内部 <see cref="ProcurementSplitMath.ClampTriplet"/> 保证合法。
		/// </summary>
		internal void SetSplitTriplet(int silver, int quota, int military)
		{
			silverPercent = silver;
			quotaPercent = quota;
			militaryPercent = military;
			ProcurementSplitMath.ClampTriplet(ref silverPercent, ref quotaPercent, ref militaryPercent);
		}
	}
}
