using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 物资配给页：目录基于 <see cref="ThingDef"/>；7 日周期库存 + 配额点数扣费；下单后以原版空投舱着陆。
	/// </summary>
	internal sealed class Page_MaterialAllocation : IColonialOfficePage
	{
		private const float MainAxisInset = 24f;
		private const float NavColW = 160f;
		private const float DividerNavW = 1f;
		private const float DividerCatalogCartW = 2f;
		private const float CartColW = 220f;
		private const float CartRightPad = 8f;
		private const float CatalogInsetWhenStripProtrudes = 2f;
		private const float CategoryRowH = 40f;
		private const float CategoryRowGap = 4f;
		private const float StripH = 28f;
		private const float StripWNormal = 4f;
		private const float StripWSelected = 6f;
		private const float CategoryLabelPadFromStrip = 10f;
		private const float CatalogRowMinHeight = 52f;
		private const float CatalogRowEdgePad = 3f;
		private const float CatalogRowVGap = 4f;
		private const float IconBox = 28f;
		private const float CatalogPad = 8f;
		private const float StepBtn = 20f;
		private const float NumDraftMinW = 24f;
		private const float AddBtnW = 36f;
		private const float AddBtnH = 22f;
		private const float CartHeaderH = 58f;
		private const float CartLineH = 38f;
		private const float CartLineGap = 4f;
		private const float CartFooterH = 128f;
		private const float ScrollbarReserve = 20f;
		private const float MinCatalogW = 160f;
		private const float LockGlyphReserve = 22f;

		private Vector2 catalogScroll;
		private Vector2 cartScroll;

		private int selectedCategoryIndex;
		private Dialog_DMSColonialOffice officeHost = null!;
		private int lastSeenCpcbMask = int.MinValue;

		private int[] draftQtyByItem;
		private readonly List<CartLine> cartLines = new List<CartLine>();

		private bool _tipShouldShow = true;
		private static readonly string BulkStepTipKey = "MaterielBulkStep";
		private readonly List<int> catalogIndicesScratch = new List<int>();
		private readonly List<CatalogRowLayoutInfo> catalogLayoutsScratch = new List<CatalogRowLayoutInfo>();
		private int catalogLayoutCacheFingerprint = int.MinValue;
		private readonly List<MaterielPendingStack> pendingStacksScratch = new List<MaterielPendingStack>();
		private int cartAllowanceFingerprint = int.MinValue;
		private bool cachedCartWithinAllowance;

		// A summary belongs to one Draw only; mutations rebuild it on the next read.
		private sealed class DrawSummary
		{
			private readonly Page_MaterialAllocation page;
			private readonly int[] cartQuantityByItem;
			private bool dirty = true;
			private float cartTotalQuota;
			private float draftTotalQuota;

			internal DrawSummary(Page_MaterialAllocation page)
			{
				this.page = page;
				cartQuantityByItem = new int[page.draftQtyByItem.Length];
			}

			internal float CartTotalQuota
			{
				get { EnsureCurrent(); return cartTotalQuota; }
			}

			internal float DraftTotalQuota
			{
				get { EnsureCurrent(); return draftTotalQuota; }
			}

			internal int GetCartQuantity(int itemIndex)
			{
				EnsureCurrent();
				return cartQuantityByItem[itemIndex];
			}

			internal void Invalidate()
			{
				dirty = true;
			}

			private void EnsureCurrent()
			{
				if (!dirty)
				{
					return;
				}

				System.Array.Clear(cartQuantityByItem, 0, cartQuantityByItem.Length);
				cartTotalQuota = 0f;
				for (int i = 0; i < page.cartLines.Count; i++)
				{
					CartLine line = page.cartLines[i];
					cartQuantityByItem[line.ItemIndex] += line.Quantity;
					cartTotalQuota += line.Quantity * MaterielCatalog.GetOffer(line.ItemIndex).QuotaPerUnit;
				}

				draftTotalQuota = page.ComputeTotalDraftQuotaCost();
				dirty = false;
			}
		}

		private readonly struct CartLine
		{
			internal readonly int ItemIndex;
			internal readonly int Quantity;

			internal CartLine(int itemIndex, int quantity)
			{
				ItemIndex = itemIndex;
				Quantity = quantity;
			}
		}

		/// <summary>
		/// 目录行纵向排版：用 <see cref="Text.CalcHeight"/> 计算标题/描述/剩余额度占位，避免 IMGUI 固定高度裁切造成的纵向侵占（对齐 VEF/USAC 等模组用法）。
		/// </summary>
		private struct CatalogRowLayoutInfo
		{
			internal float RowHeight;
			internal float TextLeft;
			internal float IconLeft;
			internal float Pad;
			internal float NameBlockW;
			internal float DescBlockW;
			internal float QuotaColLeft;
			internal float RemW;
			internal float LabelHeight;
			internal float DescHeight;
			internal float RemHeight;
			internal float ShortfallHeight;
			internal bool QuotaShort;
			internal bool HasDesc;
		}

		internal Page_MaterialAllocation()
		{
			draftQtyByItem = new int[MaterielCatalog.OfferCount];
			selectedCategoryIndex = PickDefaultCategoryIndex();
		}

		public string Title => "DMSNF_ColonialOffice_Nav_MaterialAllocation".Translate();

		public void Draw(Rect inRect, Dialog_DMSColonialOffice host)
		{
			officeHost = host;
			EnsureDraftArrays();
			TryRestoreCancelledOrder();
			if (selectedCategoryIndex >= MaterielCatalog.CategoryCount)
			{
				selectedCategoryIndex = MaterielCatalog.CategoryCount - 1;
			}

			int cpcbMask = GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGet()?.ObtainedMask ?? 0;
			if (cpcbMask != lastSeenCpcbMask)
			{
				lastSeenCpcbMask = cpcbMask;
				InvalidateCatalogLayoutCache();
				for (int i = 0; i < draftQtyByItem.Length; i++)
				{
					ClampDraftQtyToOfferCap(i);
				}
			}

			float cartW = CartColW;
			float catalogX = inRect.x + MainAxisInset + NavColW + DividerNavW + CatalogInsetWhenStripProtrudes;
			float catalogW = inRect.xMax - CartRightPad - cartW - DividerCatalogCartW - catalogX;
			if (catalogW < MinCatalogW)
			{
				float deficit = MinCatalogW - catalogW;
				cartW = Mathf.Max(160f, cartW - deficit);
				catalogW = inRect.xMax - CartRightPad - cartW - DividerCatalogCartW - catalogX;
			}

			Rect navRect = new Rect(inRect.x + MainAxisInset, inRect.y, NavColW, inRect.height);
			float dividerCatalogX = catalogX - CatalogInsetWhenStripProtrudes;
			Rect catalogRect = new Rect(catalogX, inRect.y, Mathf.Max(80f, catalogW), inRect.height);
			float cartX = catalogRect.xMax + DividerCatalogCartW;
			Rect cartRect = new Rect(cartX, inRect.y, cartW, inRect.height);

			DrawVerticalDivider(new Rect(dividerCatalogX, inRect.y, DividerNavW, inRect.height), ColonialOfficeUIUtility.SpecDivider, 0.2f);
			DrawVerticalDivider(new Rect(catalogRect.xMax, inRect.y, DividerCatalogCartW, inRect.height), ColonialOfficeUIUtility.SpecDivider, 0.35f);

			DrawCategoryNav(navRect);
			DrawSummary summary = new DrawSummary(this);
			DrawCatalog(catalogRect, summary);
			DrawCart(cartRect, summary);

			// 初次引导：批量操作提示（必须在 DrawCatalog 之后，确保在 scroll view 上层渲染）
			GameComponent_DMSNFColonialOfficeMateriel materielComp = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			if (_tipShouldShow && materielComp != null && !materielComp.HasSeenBulkStepTip)
			{
				if (ColonialOfficeTipCard.Draw(inRect, BulkStepTipKey, true,
					"DMSNF_ColonialOffice_Materiel_Tip_BulkStep_Title".Translate(),
					"DMSNF_ColonialOffice_Materiel_Tip_BulkStep_Body".Translate(),
					ColonialOfficeUIUtility.SpecWarmCopper))
				{
					_tipShouldShow = false;
					materielComp.MarkBulkStepTipSeen();
					ColonialOfficeTipCard.ClearState(BulkStepTipKey);
				}
			}
			else if (_tipShouldShow && materielComp != null && materielComp.HasSeenBulkStepTip)
			{
				_tipShouldShow = false;
			}
		}

		private void TryRestoreCancelledOrder()
		{
			GameComponent_DMSNFColonialOfficeMateriel comp = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			if (comp == null || !comp.TryTakePendingRestore(out List<MaterielPendingStack> cartSnapshot, out List<MaterielPendingStack> draftSnapshot))
			{
				return;
			}

			cartLines.Clear();
			for (int i = 0; i < draftQtyByItem.Length; i++)
			{
				draftQtyByItem[i] = 0;
			}

			for (int i = 0; i < draftSnapshot.Count; i++)
			{
				MaterielPendingStack st = draftSnapshot[i];
				if (st.CatalogIndex >= 0 && st.CatalogIndex < draftQtyByItem.Length && st.Count > 0)
				{
					draftQtyByItem[st.CatalogIndex] += st.Count;
				}
			}

			for (int i = 0; i < draftQtyByItem.Length; i++)
			{
				ClampDraftQtyToOfferCap(i);
			}

			for (int i = 0; i < cartSnapshot.Count; i++)
			{
				MaterielPendingStack st = cartSnapshot[i];
				if (st.CatalogIndex < 0 || st.CatalogIndex >= MaterielCatalog.OfferCount || st.Count <= 0)
				{
					continue;
				}

				cartLines.Add(new CartLine(st.CatalogIndex, st.Count));
			}

			InvalidateCatalogLayoutCache();
			cartAllowanceFingerprint = int.MinValue;
		}

		private static void DrawVerticalDivider(Rect r, Color rgb, float alpha)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			Color c = new Color(rgb.r, rgb.g, rgb.b, alpha);
			ColonialOfficeUIUtility.SetGuiColor(c);
			ColonialOfficeUIUtility.DrawBoxSolid(r, c);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
		}

		private static int PickDefaultCategoryIndex()
		{
			return MaterielCatalog.CatTechnicalDocuments;
		}

		private void EnsureDraftArrays()
		{
			int n = MaterielCatalog.OfferCount;
			if (draftQtyByItem != null && draftQtyByItem.Length == n)
			{
				return;
			}

			int[] next = new int[n];
			if (draftQtyByItem != null)
			{
				int copy = Mathf.Min(draftQtyByItem.Length, n);
				for (int i = 0; i < copy; i++)
				{
					next[i] = draftQtyByItem[i];
				}
			}

			draftQtyByItem = next;
			for (int i = 0; i < n; i++)
			{
				ClampDraftQtyToOfferCap(i);
			}
		}

		private static int CountItemsInCategory(int category)
		{
			int n = 0;
			for (int i = 0; i < MaterielCatalog.OfferCount; i++)
			{
				MaterielCatalog.Offer o = MaterielCatalog.GetOffer(i);
				if (o.CategoryIndex == category && MaterielCatalog.ResolveDef(i) != null)
				{
					n++;
				}
			}

			return n;
		}

		private void DrawCategoryNav(Rect navRect)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			int categoryCount = MaterielCatalog.CategoryCount;
			for (int c = 0; c < categoryCount; c++)
			{
				float y = navRect.y + c * (CategoryRowH + CategoryRowGap);
				Rect row = new Rect(navRect.x, y, navRect.width, CategoryRowH);
				bool sel = c == selectedCategoryIndex;
				bool hover = Mouse.IsOver(row);
				if (sel)
				{
					ColonialOfficeUIUtility.DrawBoxSolid(row, ColonialOfficeUIUtility.SpecPanelBg);
				}

				Color stripRgb = CategoryColor(c);
				float a = sel ? 1f : hover ? 0.8f : 0.45f;
				float sw = sel ? StripWSelected : StripWNormal;
				float stripY = row.y + (CategoryRowH - StripH) * 0.5f;
				Rect strip = new Rect(row.x, stripY, sw, StripH);
				Color fill = new Color(stripRgb.r, stripRgb.g, stripRgb.b, a);
				ColonialOfficeUIUtility.SetGuiColor(fill);
				ColonialOfficeUIUtility.DrawBoxSolid(strip, fill);
				ColonialOfficeUIUtility.SetGuiColor(Color.white);

				float lx = row.x + sw + CategoryLabelPadFromStrip;
				string catName = MaterielCatalog.GetCategoryLabelKey(c).Translate();
				string countWrapped = " (" + CountItemsInCategory(c) + ")";
				Color nameCol = sel ? ColonialOfficeUIUtility.SpecTextTitle : ColonialOfficeUIUtility.SpecTextMutedBlue;
				GameFont pf = Text.Font;
				Text.Anchor = TextAnchor.MiddleLeft;
				Text.Font = GameFont.Small;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(lx, row.y, row.width - lx - 4f, CategoryRowH), catName, nameCol, GameFont.Small, TextAnchor.MiddleLeft);
				Vector2 nameSz = Text.CalcSize(catName);
				Text.Font = GameFont.Tiny;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(lx + nameSz.x, row.y, row.width - lx - nameSz.x - 4f, CategoryRowH), countWrapped, ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Tiny, TextAnchor.MiddleLeft);
				Text.Font = pf;
				Text.Anchor = TextAnchor.UpperLeft;

				if (Widgets.ButtonInvisible(row, false))
				{
					selectedCategoryIndex = c;
				}
			}
		}

		private static Color CategoryColor(int category)
		{
			switch (category)
			{
				case MaterielCatalog.CatTechnicalDocuments:
					return ColonialOfficeUIUtility.SpecColdCyan;
				case MaterielCatalog.CatFoodAndDrug:
					return ColonialOfficeUIUtility.SpecAmber;
				case MaterielCatalog.CatRawMaterials:
					return ColonialOfficeUIUtility.SpecDivider;
				case MaterielCatalog.CatFabric:
					return ColonialOfficeUIUtility.SpecTextMutedBlue;
				case MaterielCatalog.CatManufacturingEngineering:
					return ColonialOfficeUIUtility.SpecWarmCopper;
				case MaterielCatalog.CatWeapons:
					return ColonialOfficeUIUtility.SpecDanger;
				case MaterielCatalog.CatAmmo:
					return ColonialOfficeUIUtility.SpecTextTitle;
				default:
					return ColonialOfficeUIUtility.SpecColdCyan;
			}
		}

		private void DrawCatalog(Rect catalogRect, DrawSummary summary)
		{
			GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp = QualComp();
			FillIndicesForCategorySorted(selectedCategoryIndex, qualComp, catalogIndicesScratch);
			if (catalogIndicesScratch.Count == 0)
			{
				DrawCatalogEmpty(catalogRect);
				return;
			}

			if (CategoryAllLocked(selectedCategoryIndex, qualComp))
			{
				Rect hint = new Rect(catalogRect.x, catalogRect.y, catalogRect.width, 22f);
				ColonialOfficeUIUtility.DrawColoredLabel(hint, "DMSNF_ColonialOffice_Materiel_Category_AllLockedHint".Translate(), ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.UpperLeft);
				catalogRect.y += 24f;
				catalogRect.height -= 24f;
			}

			float innerW = catalogRect.width - ScrollbarReserve;
			bool draftsClamped = false;
			for (int k = 0; k < catalogIndicesScratch.Count; k++)
			{
				draftsClamped |= ClampDraftQtyToOfferCap(catalogIndicesScratch[k], summary);
			}

			if (draftsClamped)
			{
				summary.Invalidate();
			}

			EnsureCatalogLayouts(innerW, qualComp, summary);
			float contentH = 0f;
			for (int k = 0; k < catalogLayoutsScratch.Count; k++)
			{
				contentH += catalogLayoutsScratch[k].RowHeight;
			}

			Widgets.BeginScrollView(catalogRect, ref catalogScroll, new Rect(0f, 0f, innerW, Mathf.Max(catalogRect.height, contentH)));
			float scrollTop = catalogScroll.y;
			float scrollBottom = scrollTop + catalogRect.height;
			float y = 0f;
			for (int k = 0; k < catalogIndicesScratch.Count; k++)
			{
				float rowH = catalogLayoutsScratch[k].RowHeight;
				float rowBottom = y + rowH;
				if (rowBottom >= scrollTop && y <= scrollBottom)
				{
					DrawCatalogRow(new Rect(0f, y, innerW, rowH), catalogIndicesScratch[k], catalogLayoutsScratch[k], summary);
				}

				y += rowH;
			}

			Widgets.EndScrollView();
		}

		private void EnsureCatalogLayouts(float innerW, GameComponent_DMSNFColonialOfficeCpcbQualifications qual, DrawSummary summary)
		{
			int fingerprint = ComputeCatalogLayoutFingerprint(innerW, qual, summary);
			if (fingerprint == catalogLayoutCacheFingerprint && catalogLayoutsScratch.Count == catalogIndicesScratch.Count)
			{
				return;
			}

			catalogLayoutsScratch.Clear();
			for (int k = 0; k < catalogIndicesScratch.Count; k++)
			{
				TryBuildCatalogRowLayout(innerW, catalogIndicesScratch[k], summary, out CatalogRowLayoutInfo layout);
				catalogLayoutsScratch.Add(layout);
			}

			catalogLayoutCacheFingerprint = fingerprint;
		}

		private int ComputeCatalogLayoutFingerprint(float innerW, GameComponent_DMSNFColonialOfficeCpcbQualifications qual, DrawSummary summary)
		{
			unchecked
			{
				int fp = selectedCategoryIndex;
				fp = fp * 31 + innerW.GetHashCode();
				fp = fp * 31 + (qual?.ObtainedMask ?? 0);

				GameComponent_DMSNFColonialOfficeMateriel comp = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
				fp = fp * 31 + Mathf.RoundToInt((comp?.QuotaBalance ?? 0f) * 100f);
				fp = fp * 31 + (comp?.NextRestockAbsTick ?? 0);
				fp = fp * 31 + Mathf.RoundToInt(summary.CartTotalQuota * 100f);
				fp = fp * 31 + Mathf.RoundToInt(summary.DraftTotalQuota * 100f);

				for (int k = 0; k < catalogIndicesScratch.Count; k++)
				{
					int itemIndex = catalogIndicesScratch[k];
					fp = fp * 31 + itemIndex;
					fp = fp * 31 + summary.GetCartQuantity(itemIndex);
					fp = fp * 31 + draftQtyByItem[itemIndex];
					fp = fp * 31 + GetPeriodAllowanceRemaining(itemIndex, comp!);
				}

				return fp;
			}
		}

		private void InvalidateCatalogLayoutCache()
		{
			catalogLayoutCacheFingerprint = int.MinValue;
		}

		private bool ClampDraftQtyToOfferCap(int itemIndex, DrawSummary? summary = null)
		{
			if (MaterielCatalog.ResolveDef(itemIndex) == null)
			{
				return false;
			}

			GameComponent_DMSNFColonialOfficeMateriel comp = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			int cartQuantity = summary != null ? summary.GetCartQuantity(itemIndex) : GetCartQuantity(itemIndex);
			int maxDraft = GetMaxDraftForItem(itemIndex, comp, cartQuantity);
			int previous = draftQtyByItem[itemIndex];
			draftQtyByItem[itemIndex] = Mathf.Min(previous, maxDraft);
			return draftQtyByItem[itemIndex] != previous;
		}

		private static int GetPeriodAllowanceRemaining(int itemIndex, GameComponent_DMSNFColonialOfficeMateriel comp)
		{
			return comp?.GetRemainingAllowance(itemIndex) ?? 0;
		}

		private int GetMaxDraftForItem(int itemIndex, GameComponent_DMSNFColonialOfficeMateriel comp, int cartQuantity)
		{
			int remaining = GetPeriodAllowanceRemaining(itemIndex, comp);
			return Mathf.Max(0, remaining - cartQuantity);
		}

		private static int GetMaxCartForItem(int itemIndex, GameComponent_DMSNFColonialOfficeMateriel comp, int draftQty)
		{
			int remaining = GetPeriodAllowanceRemaining(itemIndex, comp);
			return Mathf.Max(0, remaining - draftQty);
		}

		private static void GetCatalogRowGeometry(float innerW, out float pad, out float iconLeft, out float textLeft, out float nameBlockW, out float descBlockW, out float quotaColLeft, out float remW)
		{
			pad = CatalogPad;
			iconLeft = pad;
			textLeft = iconLeft + IconBox + 8f;
			const float quotaBundleReserve = 104f;
			float rightPackW = AddBtnW + 8f + (StepBtn * 2f + NumDraftMinW + 8f) + 8f + quotaBundleReserve + LockGlyphReserve;
			quotaColLeft = innerW - rightPackW;
			nameBlockW = Mathf.Max(80f, quotaColLeft - textLeft - 8f);
			const float descQuotaLaneReserve = 112f;
			descBlockW = Mathf.Min(nameBlockW - 10f, Mathf.Max(72f, quotaColLeft - textLeft - descQuotaLaneReserve));
			remW = Mathf.Max(72f, Mathf.Min(descBlockW + 8f, quotaColLeft - textLeft - 8f));
		}

		private bool TryBuildCatalogRowLayout(float innerW, int itemIndex, DrawSummary summary, out CatalogRowLayoutInfo layout)
		{
			layout = default;
			ThingDef thingDef = MaterielCatalog.ResolveDef(itemIndex);
			if (thingDef == null)
			{
				return false;
			}

			MaterielCatalog.Offer offer = MaterielCatalog.GetOffer(itemIndex);
			GetCatalogRowGeometry(innerW, out float pad, out float iconLeft, out float textLeft, out float nameBlockW, out float descBlockW, out float quotaColLeft, out float remW);

			string name = thingDef.LabelCap.Resolve();
			string spec = DescriptionCatalogPreview(thingDef);

			GameComponent_DMSNFColonialOfficeMateriel comp = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			float quotaBal = comp?.QuotaBalance ?? 0f;
			int cartQ = summary.GetCartQuantity(itemIndex);
			int maxDraft = GetMaxDraftForItem(itemIndex, comp!, cartQ);
			int dq = Mathf.Min(draftQtyByItem[itemIndex], maxDraft);

			float cartTotalQ = summary.CartTotalQuota;
			float draftTotalQ = summary.DraftTotalQuota;
			bool overCommitted = cartTotalQ + draftTotalQ > quotaBal;
			bool quotaShort = overCommitted && dq > 0;

			int periodCap = comp?.GetPeriodCap(itemIndex) ?? 0;
			int remainingAllow = Mathf.Max(0, GetPeriodAllowanceRemaining(itemIndex, comp!) - cartQ - dq);
			string lim = "DMSNF_ColonialOffice_Materiel_RemainingAllowance".Translate(remainingAllow, periodCap);

			GameFont pf = Text.Font;
			TextAnchor pa = Text.Anchor;
			bool ww = Text.WordWrap;
			Text.WordWrap = true;
			Text.Anchor = TextAnchor.UpperLeft;

			Text.Font = GameFont.Small;
			float labelH = Text.CalcHeight(name, nameBlockW);

			Text.Font = GameFont.Tiny;
			float descH = string.IsNullOrEmpty(spec) ? 0f : Text.CalcHeight(spec, descBlockW);
			float remH = Text.CalcHeight(lim, remW);

			float shortfallH = 0f;
			if (quotaShort)
			{
				string shortTxt = "DMSNF_ColonialOffice_Materiel_QuotaShortfall".Translate();
				shortfallH = Text.CalcHeight(shortTxt, 106f);
			}

			Text.WordWrap = ww;
			Text.Font = pf;
			Text.Anchor = pa;

			float leftStack = CatalogRowEdgePad + labelH + CatalogRowVGap;
			bool hasDesc = descH > 0.001f;
			if (hasDesc)
			{
				leftStack += descH + CatalogRowVGap;
			}

			leftStack += remH + CatalogRowEdgePad;

			float rightStack = CatalogRowEdgePad + 22f;
			if (shortfallH > 0.001f)
			{
				rightStack += 3f + shortfallH;
			}

			rightStack += CatalogRowEdgePad;

			float controlsBand = Mathf.Max(AddBtnH, StepBtn, IconBox) + CatalogRowEdgePad * 2f;
			float rowH = Mathf.Max(leftStack, rightStack, controlsBand, CatalogRowMinHeight);

			layout.RowHeight = rowH;
			layout.TextLeft = textLeft;
			layout.IconLeft = iconLeft;
			layout.Pad = pad;
			layout.NameBlockW = nameBlockW;
			layout.DescBlockW = descBlockW;
			layout.QuotaColLeft = quotaColLeft;
			layout.RemW = remW;
			layout.LabelHeight = labelH;
			layout.DescHeight = descH;
			layout.RemHeight = remH;
			layout.ShortfallHeight = shortfallH;
			layout.QuotaShort = quotaShort;
			layout.HasDesc = hasDesc;
			return true;
		}

		private void DrawCatalogRow(Rect row, int itemIndex, CatalogRowLayoutInfo L, DrawSummary summary)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			ThingDef thingDef = MaterielCatalog.ResolveDef(itemIndex);
			if (thingDef == null)
			{
				return;
			}

			MaterielCatalog.Offer offer = MaterielCatalog.GetOffer(itemIndex);
			GameComponent_DMSNFColonialOfficeCpcbQualifications qualCompRow = QualComp();
			bool locked = !offer.QualificationRequirement.IsMet(qualCompRow);
			float pad = L.Pad;
			float iconLeft = row.x + L.IconLeft;
			float textLeft = row.x + L.TextLeft;
			float nameBlockW = L.NameBlockW;
			float descBlockW = L.DescBlockW;
			float quotaColLeft = row.x + L.QuotaColLeft;
			float remW = L.RemW;

			Rect iconR = new Rect(iconLeft, row.y + (row.height - IconBox) * 0.5f, IconBox, IconBox);
			ThingDef? stuffIcon = thingDef.MadeFromStuff ? GenStuff.DefaultStuffFor(thingDef) : null;
			ColonialOfficeUIUtility.DrawDefIcon(iconR, thingDef, stuffIcon);

			string name = thingDef.LabelCap.Resolve();
			string spec = DescriptionCatalogPreview(thingDef);

			float yText = row.y + CatalogRowEdgePad;
			float linkTop = yText;
			Rect nameRect = new Rect(textLeft, yText, nameBlockW, L.LabelHeight);
			Rect linkHit = new Rect(iconR.x, linkTop, quotaColLeft - iconR.x - 6f, 0f);

			yText += L.LabelHeight + CatalogRowVGap;
			Rect descRect = Rect.zero;
			if (L.HasDesc)
			{
				descRect = new Rect(textLeft, yText, descBlockW, L.DescHeight);
				yText += L.DescHeight + CatalogRowVGap;
			}

			string lim = string.Empty;
			{
				int cartQ = summary.GetCartQuantity(itemIndex);
				GameComponent_DMSNFColonialOfficeMateriel materielRow = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
				int maxDraft = GetMaxDraftForItem(itemIndex, materielRow, cartQ);
				int dq = Mathf.Min(draftQtyByItem[itemIndex], maxDraft);
				if (dq != draftQtyByItem[itemIndex])
				{
					draftQtyByItem[itemIndex] = dq;
					summary.Invalidate();
				}

				int periodCap = materielRow?.GetPeriodCap(itemIndex) ?? 0;
				int remainingAllow = Mathf.Max(0, GetPeriodAllowanceRemaining(itemIndex, materielRow!) - cartQ - draftQtyByItem[itemIndex]);
				lim = "DMSNF_ColonialOffice_Materiel_RemainingAllowance".Translate(remainingAllow, periodCap);
			}

			Rect remRect = new Rect(textLeft, yText, remW, L.RemHeight);
			linkHit.height = remRect.yMax - linkTop;
			bool linkHover = Mouse.IsOver(linkHit);
			Color nameDrawCol = linkHover && !locked ? ColonialOfficeUIUtility.SpecWarmCopper : ColonialOfficeUIUtility.SpecTextTitle;
			if (locked)
			{
				nameDrawCol = Color.Lerp(nameDrawCol, ColonialOfficeUIUtility.SpecDisabledBg, 0.55f);
			}

			ColonialOfficeUIUtility.DrawColoredLabel(nameRect, name, nameDrawCol, GameFont.Small, TextAnchor.UpperLeft);
			if (L.HasDesc)
			{
				bool wrapPrev = Text.WordWrap;
				Text.WordWrap = true;
				Color descCol = locked
					? Color.Lerp(ColonialOfficeUIUtility.SpecTextMutedBlue, ColonialOfficeUIUtility.SpecDisabledBg, 0.5f)
					: ColonialOfficeUIUtility.SpecTextMutedBlue;
				ColonialOfficeUIUtility.DrawColoredLabel(descRect, spec, descCol, GameFont.Tiny, TextAnchor.UpperLeft);
				Text.WordWrap = wrapPrev;
			}

			Color remCol = locked
				? Color.Lerp(ColonialOfficeUIUtility.SpecDisabledBg, ColonialOfficeUIUtility.SpecPanelBg, 0.35f)
				: ColonialOfficeUIUtility.SpecDisabledBg;
			ColonialOfficeUIUtility.DrawColoredLabel(remRect, lim, remCol, GameFont.Tiny, TextAnchor.UpperLeft);

			if (Widgets.ButtonInvisible(linkHit, false))
			{
				Find.WindowStack.Add(new Dialog_InfoCard(thingDef));
			}

			GameComponent_DMSNFColonialOfficeMateriel comp = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			float quotaBal = comp?.QuotaBalance ?? 0f;

			int cartQ2 = summary.GetCartQuantity(itemIndex);
			int maxDraft2 = GetMaxDraftForItem(itemIndex, comp!, cartQ2);
			int dq2 = Mathf.Min(draftQtyByItem[itemIndex], maxDraft2);
			float cartTotalQ = summary.CartTotalQuota;
			float draftTotalQ = summary.DraftTotalQuota;
			bool overCommitted = cartTotalQ + draftTotalQ > quotaBal;
			bool quotaShort = overCommitted && dq2 > 0;
			Color quotaCol = quotaShort ? ColonialOfficeUIUtility.SpecDanger : ColonialOfficeUIUtility.SpecAmber;
			if (locked)
			{
				quotaCol = Color.Lerp(quotaCol, ColonialOfficeUIUtility.SpecDisabledBg, 0.55f);
			}
			string costNum = FormatQuotaAmount(offer.QuotaPerUnit);
			string suffix = "DMSNF_ColonialOffice_Materiel_QuotaPerPiece".Translate();
			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			Text.Anchor = TextAnchor.MiddleRight;
			float quotaBlockW = 100f;
			float qy = row.y + CatalogRowEdgePad;
			Rect quotaR = new Rect(quotaColLeft, qy, quotaBlockW, 20f);
			Vector2 sufSz = Text.CalcSize(suffix);
			Vector2 numSz = Text.CalcSize(costNum);
			float bundleW = numSz.x + 4f + sufSz.x;
			float bx = quotaR.xMax - bundleW;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(bx, quotaR.y, numSz.x + 2f, quotaR.height), costNum, quotaCol, GameFont.Tiny, TextAnchor.MiddleRight);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(bx + numSz.x + 4f, quotaR.y, sufSz.x + 2f, quotaR.height), suffix, ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Tiny, TextAnchor.MiddleLeft);
			if (quotaShort && L.ShortfallHeight > 0.001f)
			{
				string shortTxt = "DMSNF_ColonialOffice_Materiel_QuotaShortfall".Translate();
				bool wrapShort = Text.WordWrap;
				Text.WordWrap = true;
				float sfY = qy + 22f + 3f;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(quotaColLeft, sfY, quotaBlockW + 6f, L.ShortfallHeight), shortTxt, ColonialOfficeUIUtility.SpecDanger, GameFont.Tiny, TextAnchor.UpperRight);
				Text.WordWrap = wrapShort;
			}

			Text.Anchor = TextAnchor.UpperLeft;
			Text.Font = pf;

			float ctrlRight = row.xMax - pad;
			Rect addR = new Rect(ctrlRight - AddBtnW, row.y + (row.height - AddBtnH) * 0.5f, AddBtnW, AddBtnH);
			ctrlRight -= AddBtnW + 8f;
			Rect plusR = new Rect(ctrlRight - StepBtn, row.y + (row.height - StepBtn) * 0.5f, StepBtn, StepBtn);
			ctrlRight -= StepBtn + 4f;
			Rect numR = new Rect(ctrlRight - NumDraftMinW, row.y + (row.height - StepBtn) * 0.5f, NumDraftMinW, StepBtn);
			ctrlRight -= NumDraftMinW + 4f;
			Rect minusR = new Rect(ctrlRight - StepBtn, row.y + (row.height - StepBtn) * 0.5f, StepBtn, StepBtn);

			bool minusDraftEnabled = !locked && draftQtyByItem[itemIndex] > 0;
			if (ColonialOfficeUIUtility.DrawSmallStepButton(minusR, "-", minusDraftEnabled))
			{
				int step = MaterielStepDeltaFromModifiers(offer.CategoryIndex);
				draftQtyByItem[itemIndex] = Mathf.Max(0, draftQtyByItem[itemIndex] - step);
				summary.Invalidate();
			}

			Text.Anchor = TextAnchor.MiddleCenter;
			Text.Font = GameFont.Tiny;
			ColonialOfficeUIUtility.DrawColoredLabel(numR, draftQtyByItem[itemIndex].ToString(), ColonialOfficeUIUtility.SpecTextTitle, GameFont.Tiny, TextAnchor.MiddleCenter);
			Text.Anchor = TextAnchor.UpperLeft;
			Text.Font = pf;

			bool plusDraftEnabled = !locked && dq2 < maxDraft2 && cartTotalQ + draftTotalQ + offer.QuotaPerUnit <= quotaBal;
			if (ColonialOfficeUIUtility.DrawSmallStepButton(plusR, "+", plusDraftEnabled))
			{
				int step = MaterielStepDeltaFromModifiers(offer.CategoryIndex);
				int room = maxDraft2 - draftQtyByItem[itemIndex];
				int spareUnitSlots = offer.QuotaPerUnit > 0f ? Mathf.FloorToInt(Mathf.Max(0f, (quotaBal - cartTotalQ - draftTotalQ) / offer.QuotaPerUnit)) : int.MaxValue;
				int add = Mathf.Min(step, room, spareUnitSlots);
				draftQtyByItem[itemIndex] += add;
				summary.Invalidate();
			}

			bool canAdd = !locked && dq2 > 0 && cartTotalQ + draftTotalQ <= quotaBal;
			if (DrawMicroAddButton(addR, "DMSNF_ColonialOffice_Materiel_Btn_Add".Translate(), canAdd))
			{
				AddDraftToCart(itemIndex, dq2);
				draftQtyByItem[itemIndex] = 0;
				summary.Invalidate();
			}

			Color divC = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.15f);
			ColonialOfficeUIUtility.SetGuiColor(divC);
			float divX0 = iconLeft;
			float divX1 = quotaColLeft - 4f;
			if (divX1 > divX0)
			{
				Widgets.DrawLineHorizontal(divX0, row.yMax - 1f, divX1 - divX0);
			}

			ColonialOfficeUIUtility.SetGuiColor(Color.white);

			if (locked)
			{
				Color ov = ColonialOfficeUIUtility.SpecPanelBg;
				ColonialOfficeUIUtility.DrawBoxSolid(row, new Color(ov.r, ov.g, ov.b, 0.42f));
				string lockSym = ColonialOfficeUIUtility.SafeSymbol("\U0001F512", "[L]");
				Rect lockR = new Rect(quotaColLeft - LockGlyphReserve + 3f, row.y + (row.height - 18f) * 0.5f, 18f, 18f);
				ColonialOfficeUIUtility.DrawColoredLabel(lockR, lockSym, ColonialOfficeUIUtility.SpecWarmCopper, GameFont.Tiny, TextAnchor.MiddleCenter);
				if (Mouse.IsOver(lockR))
				{
					string tip = offer.QualificationRequirement.GetLockedTip(qualCompRow);
					if (!tip.NullOrEmpty())
					{
						TooltipHandler.TipRegion(lockR, tip);
					}
				}
			}
		}

		private void DrawCatalogEmpty(Rect catalogRect)
		{
			GameFont pf = Text.Font;
			Text.Anchor = TextAnchor.MiddleCenter;
			Text.Font = GameFont.Small;
			string t1 = "DMSNF_ColonialOffice_Materiel_Catalog_Empty".Translate();
			string t2 = "DMSNF_ColonialOffice_Materiel_Catalog_EmptyHint".Translate();
			float mid = catalogRect.height * 0.5f - Text.LineHeight;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(catalogRect.x, catalogRect.y + mid - 16f, catalogRect.width, Text.LineHeight + 4f), t1, ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Small, TextAnchor.MiddleCenter);
			Text.Font = GameFont.Tiny;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(catalogRect.x, catalogRect.y + mid + 12f, catalogRect.width, Text.LineHeight + 8f), t2, ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Tiny, TextAnchor.MiddleCenter);
			Text.Font = pf;
			Text.Anchor = TextAnchor.UpperLeft;
		}

		private static GameComponent_DMSNFColonialOfficeCpcbQualifications QualComp()
		{
			return GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGet();
		}

		private static void FillIndicesForCategorySorted(int category, GameComponent_DMSNFColonialOfficeCpcbQualifications qual, List<int> into)
		{
			into.Clear();
			for (int i = 0; i < MaterielCatalog.OfferCount; i++)
			{
				MaterielCatalog.Offer o = MaterielCatalog.GetOffer(i);
				if (o.CategoryIndex == category && MaterielCatalog.ResolveDef(i) != null)
				{
					into.Add(i);
				}
			}

			into.Sort((a, b) => CompareOfferCatalogOrder(a, b, qual));
		}

		private static int CompareOfferCatalogOrder(int a, int b, GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			bool ea = MaterielCatalog.GetOffer(a).QualificationRequirement.IsMet(qual);
			bool eb = MaterielCatalog.GetOffer(b).QualificationRequirement.IsMet(qual);
			if (ea != eb)
			{
				return ea ? -1 : 1;
			}

			return a.CompareTo(b);
		}

		private static bool CategoryAllLocked(int category, GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			bool any = false;
			for (int i = 0; i < MaterielCatalog.OfferCount; i++)
			{
				MaterielCatalog.Offer o = MaterielCatalog.GetOffer(i);
				if (o.CategoryIndex != category || MaterielCatalog.ResolveDef(i) == null)
				{
					continue;
				}

				any = true;
				if (o.QualificationRequirement.IsMet(qual))
				{
					return false;
				}
			}

			return any;
		}

		private static string DescriptionCatalogPreview(ThingDef def)
		{
			string d = def.description;
			if (d.NullOrEmpty())
			{
				return string.Empty;
			}

			int nl = d.IndexOf('\n');
			string para = nl >= 0 ? d.Substring(0, nl) : d;
			para = para.Trim();
			const int maxChars = 240;
			if (para.Length > maxChars)
			{
				para = para.Substring(0, maxChars - 1) + "…";
			}

			return para;
		}

		private static bool DrawMicroAddButton(Rect r, string label, bool enabled)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			Color bg = enabled ? ColonialOfficeUIUtility.SpecDivider : ColonialOfficeUIUtility.SpecDisabledBg;
			ColonialOfficeUIUtility.DrawBoxSolid(r, bg);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(r, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			Color txt = enabled ? ColonialOfficeUIUtility.SpecWarmWhite : ColonialOfficeUIUtility.SpecDisabledBg;
			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			Text.Anchor = TextAnchor.MiddleCenter;
			ColonialOfficeUIUtility.DrawColoredLabel(r, label, txt, GameFont.Tiny, TextAnchor.MiddleCenter);
			Text.Anchor = TextAnchor.UpperLeft;
			Text.Font = pf;
			return enabled && Widgets.ButtonInvisible(r, false);
		}

		private int GetCartQuantity(int itemIndex)
		{
			int sum = 0;
			for (int i = 0; i < cartLines.Count; i++)
			{
				if (cartLines[i].ItemIndex == itemIndex)
				{
					sum += cartLines[i].Quantity;
				}
			}

			return sum;
		}

		private void AddDraftToCart(int itemIndex, int qty)
		{
			if (qty <= 0)
			{
				return;
			}

			for (int i = 0; i < cartLines.Count; i++)
			{
				if (cartLines[i].ItemIndex == itemIndex)
				{
					CartLine prev = cartLines[i];
					cartLines[i] = new CartLine(prev.ItemIndex, prev.Quantity + qty);
					return;
				}
			}

			cartLines.Add(new CartLine(itemIndex, qty));
		}

		private float ComputeCartTotalQuota()
		{
			float total = 0f;
			for (int i = 0; i < cartLines.Count; i++)
			{
				CartLine line = cartLines[i];
				total += line.Quantity * MaterielCatalog.GetOffer(line.ItemIndex).QuotaPerUnit;
			}

			return total;
		}

		private void FillPendingStacksFromCart(List<MaterielPendingStack> stacks)
		{
			stacks.Clear();
			for (int i = 0; i < cartLines.Count; i++)
			{
				CartLine line = cartLines[i];
				ThingDef def = MaterielCatalog.ResolveDef(line.ItemIndex);
				if (def == null)
				{
					continue;
				}

				stacks.Add(new MaterielPendingStack(line.ItemIndex, def.defName, line.Quantity));
			}
		}

		private int ComputeCartAllowanceFingerprint(GameComponent_DMSNFColonialOfficeMateriel comp)
		{
			unchecked
			{
				int fp = cartLines.Count;
				for (int i = 0; i < cartLines.Count; i++)
				{
					CartLine line = cartLines[i];
					fp = fp * 31 + line.ItemIndex;
					fp = fp * 31 + line.Quantity;
					fp = fp * 31 + (comp?.GetRemainingAllowance(line.ItemIndex) ?? 0);
				}

				return fp;
			}
		}

		private bool CanFulfillCartAllowance(GameComponent_DMSNFColonialOfficeMateriel comp)
		{
			if (comp == null || cartLines.Count == 0)
			{
				return false;
			}

			int fp = ComputeCartAllowanceFingerprint(comp);
			if (fp == cartAllowanceFingerprint)
			{
				return cachedCartWithinAllowance;
			}

			FillPendingStacksFromCart(pendingStacksScratch);
			cachedCartWithinAllowance = comp.CanFulfillAllowance(pendingStacksScratch);
			cartAllowanceFingerprint = fp;
			return cachedCartWithinAllowance;
		}

		private float ComputeTotalDraftQuotaCost()
		{
			float sum = 0f;
			for (int i = 0; i < draftQtyByItem.Length; i++)
			{
				int q = draftQtyByItem[i];
				if (q > 0)
				{
					sum += q * MaterielCatalog.GetOffer(i).QuotaPerUnit;
				}
			}

			return sum;
		}

		/// <summary>
		/// 物资配给 ± 步长。默认 Shift=10 / Ctrl|Command=5 / 否则 1。
		/// 原材料、织物、CE 弹药栏：Shift=100 / Ctrl|Command=10；同时按下取较大档。
		/// </summary>
		private static int MaterielStepDeltaFromModifiers(int categoryIndex)
		{
			Event ev = Event.current;
			if (ev == null)
			{
				return 1;
			}

			bool bulk = MaterielCatalog.UsesBulkQuantityStep(categoryIndex);
			if (ev.shift)
			{
				return bulk ? 100 : 10;
			}

			if (ev.control || ev.command)
			{
				return bulk ? 10 : 5;
			}

			return 1;
		}

		/// <summary>配额金额显示格式：整数去尾零，小数保留最多 2 位（0.1 → "0.1"、1 → "1"、499.5 → "499.5"）。</summary>
		internal static string FormatQuotaAmount(float value)
		{
			return value.ToString("0.##");
		}

		private static void DrawQuotaBalanceLine(Rect head, float balance)
		{
			string lbl = "DMSNF_ColonialOffice_Materiel_Cart_QuotaLabel".Translate();
			string num = FormatQuotaAmount(balance);
			GameFont pf = Text.Font;
			Text.Anchor = TextAnchor.UpperLeft;
			Text.Font = GameFont.Tiny;
			Vector2 ls = Text.CalcSize(lbl);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(head.x, head.y + 24f, ls.x + 4f, 18f), lbl, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(head.x + ls.x + 2f, head.y + 24f, head.width - ls.x - 4f, 18f), num, ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.UpperLeft);
			Text.Font = pf;
			Text.Anchor = TextAnchor.UpperLeft;
		}

		private static void DrawRestockCountdownLine(Rect head, GameComponent_DMSNFColonialOfficeMateriel comp)
		{
			int ticks = comp?.GetRestockCountdownTicks() ?? 0;
			string countdown = ticks.ToStringTicksToPeriod();
			string line = "DMSNF_ColonialOffice_Materiel_NextRestock".Translate(countdown);
			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(head.x, head.y + 40f, head.width, 16f), line, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			Text.Font = pf;
		}

		private void DrawCart(Rect cartRect, DrawSummary summary)
		{
			GameComponent_DMSNFColonialOfficeMateriel comp = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			ColonialOfficeUIUtility.DrawBoxSolid(cartRect, new Color(1f, 1f, 1f, 0.02f));
			float quotaBal = comp?.QuotaBalance ?? 0f;

			Rect head = new Rect(cartRect.x, cartRect.y, cartRect.width, CartHeaderH);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(head.x, head.y + 4f, head.width, 20f), "DMSNF_ColonialOffice_Materiel_Cart_Title".Translate(), ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			DrawQuotaBalanceLine(head, quotaBal);
			DrawRestockCountdownLine(head, comp!);

			Rect foot = new Rect(cartRect.x, cartRect.yMax - CartFooterH, cartRect.width, CartFooterH);
			Rect mid = new Rect(cartRect.x, head.yMax, cartRect.width, Mathf.Max(40f, foot.y - head.yMax));

			DrawCartMiddle(mid, quotaBal, summary);

			float total = summary.CartTotalQuota;
			bool withinAllowance = CanFulfillCartAllowance(comp!);
			bool affordable = cartLines.Count > 0 && total <= quotaBal && withinAllowance;
			float remainingAfter = Mathf.Max(0f, quotaBal - total);

			DrawCartFooter(foot, total, remainingAfter, affordable);
		}

		private void DrawCartMiddle(Rect mid, float quotaBal, DrawSummary summary)
		{
			if (cartLines.Count == 0)
			{
				GameFont pf = Text.Font;
				Text.Anchor = TextAnchor.MiddleCenter;
				Text.Font = GameFont.Small;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(mid.x, mid.y + mid.height * 0.38f, mid.width, Text.LineHeight + 4f), "DMSNF_ColonialOffice_Materiel_Cart_Empty".Translate(), ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Small, TextAnchor.MiddleCenter);
				Text.Font = GameFont.Tiny;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(mid.x, mid.y + mid.height * 0.38f + 28f, mid.width, 40f), "DMSNF_ColonialOffice_Materiel_Cart_EmptyHint".Translate(), ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Tiny, TextAnchor.MiddleCenter);
				Text.Font = pf;
				Text.Anchor = TextAnchor.UpperLeft;
				return;
			}

			float stride = CartLineH + CartLineGap;
			float contentH = cartLines.Count * stride;
			Widgets.BeginScrollView(mid, ref cartScroll, new Rect(0f, 0f, mid.width - ScrollbarReserve, Mathf.Max(mid.height, contentH)));
			float scrollTop = cartScroll.y;
			float scrollBottom = scrollTop + mid.height;
			float y = 0f;
			for (int i = 0; i < cartLines.Count; i++)
			{
				if (y + CartLineH >= scrollTop && y <= scrollBottom)
				{
					DrawCartLine(new Rect(0f, y, mid.width - ScrollbarReserve, CartLineH), i, quotaBal, summary);
				}

				y += stride;
			}

			Widgets.EndScrollView();
		}

		private void DrawCartLine(Rect row, int cartIndex, float quotaBal, DrawSummary summary)
		{
			CartLine line = cartLines[cartIndex];
			ThingDef thingDef = MaterielCatalog.ResolveDef(line.ItemIndex);
			MaterielCatalog.Offer offer = MaterielCatalog.GetOffer(line.ItemIndex);
			string rawName = thingDef != null ? thingDef.LabelCap.Resolve() : ("#" + line.ItemIndex);
			float sub = line.Quantity * offer.QuotaPerUnit;

			const float rmBtnW = 26f;
			float ctrlPackW = rmBtnW + 6f + StepBtn + 4f + NumDraftMinW + 4f + StepBtn + 4f;
			float nameMaxW = Mathf.Max(40f, row.width - ctrlPackW - 6f);

			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			string name = TruncateWithEllipsis(rawName, nameMaxW);
			Rect nameR = new Rect(row.x + 2f, row.y + 2f, nameMaxW, 18f);
			bool hoverName = Mouse.IsOver(nameR);
			ColonialOfficeUIUtility.DrawColoredLabel(nameR, name, hoverName ? ColonialOfficeUIUtility.SpecWarmCopper : ColonialOfficeUIUtility.SpecTextTitle, GameFont.Tiny, TextAnchor.UpperLeft);
			if (thingDef != null && Widgets.ButtonInvisible(nameR, false))
			{
				Find.WindowStack.Add(new Dialog_InfoCard(thingDef));
			}

			string subTxt = "DMSNF_ColonialOffice_Materiel_Cart_LineSubtotal".Translate(FormatQuotaAmount(sub));
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(row.x + 2f, row.y + 20f, nameMaxW, 16f), subTxt, ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.UpperLeft);

			float ctrlRight = row.xMax - 2f;
			Rect rm = new Rect(ctrlRight - rmBtnW, row.y + (CartLineH - 22f) * 0.5f, rmBtnW, 22f);
			ctrlRight -= rmBtnW + 6f;
			Rect plusR = new Rect(ctrlRight - StepBtn, row.y + (CartLineH - StepBtn) * 0.5f, StepBtn, StepBtn);
			ctrlRight -= StepBtn + 4f;
			Rect numR = new Rect(ctrlRight - NumDraftMinW, row.y + (CartLineH - StepBtn) * 0.5f, NumDraftMinW, StepBtn);
			ctrlRight -= NumDraftMinW + 4f;
			Rect minusR = new Rect(ctrlRight - StepBtn, row.y + (CartLineH - StepBtn) * 0.5f, StepBtn, StepBtn);

			float cartTotal = summary.CartTotalQuota;
			GameComponent_DMSNFColonialOfficeMateriel materielCart = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			int maxCartForItem = GetMaxCartForItem(line.ItemIndex, materielCart, draftQtyByItem[line.ItemIndex]);
			bool cartPlusEnabled = line.Quantity < maxCartForItem && cartTotal + offer.QuotaPerUnit <= quotaBal;

			if (ColonialOfficeUIUtility.DrawSmallStepButton(minusR, "-", line.Quantity > 0))
			{
				AdjustCartLineQuantity(cartIndex, -MaterielStepDeltaFromModifiers(offer.CategoryIndex));
				summary.Invalidate();
			}

			Text.Anchor = TextAnchor.MiddleCenter;
			Text.Font = GameFont.Tiny;
			ColonialOfficeUIUtility.DrawColoredLabel(numR, line.Quantity.ToString(), ColonialOfficeUIUtility.SpecTextTitle, GameFont.Tiny, TextAnchor.MiddleCenter);
			Text.Anchor = TextAnchor.UpperLeft;
			Text.Font = pf;

			if (ColonialOfficeUIUtility.DrawSmallStepButton(plusR, "+", cartPlusEnabled))
			{
				AdjustCartLineQuantity(cartIndex, MaterielStepDeltaFromModifiers(offer.CategoryIndex));
				summary.Invalidate();
			}

			bool hoverRm = Mouse.IsOver(rm);
			Color rmCol = hoverRm ? ColonialOfficeUIUtility.SpecDanger : ColonialOfficeUIUtility.SpecWarmCopper;
			Text.Anchor = TextAnchor.MiddleCenter;
			Text.Font = GameFont.Tiny;
			ColonialOfficeUIUtility.DrawColoredLabel(rm, "[×]", rmCol, GameFont.Tiny, TextAnchor.MiddleCenter);
			Text.Anchor = TextAnchor.UpperLeft;
			Text.Font = pf;
			if (Widgets.ButtonInvisible(rm, false))
			{
				ReturnLineToDraft(cartIndex);
				summary.Invalidate();
			}
		}

		private void AdjustCartLineQuantity(int cartIndex, int delta)
		{
			if (cartIndex < 0 || cartIndex >= cartLines.Count || delta == 0)
			{
				return;
			}

			CartLine line = cartLines[cartIndex];
			MaterielCatalog.Offer offer = MaterielCatalog.GetOffer(line.ItemIndex);
			GameComponent_DMSNFColonialOfficeMateriel materielAdj = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			int maxCartForItem = GetMaxCartForItem(line.ItemIndex, materielAdj, draftQtyByItem[line.ItemIndex]);

			if (delta < 0)
			{
				int dec = -delta;
				int newQty = line.Quantity - dec;
				if (newQty <= 0)
				{
					cartLines.RemoveAt(cartIndex);
				}
				else
				{
					cartLines[cartIndex] = new CartLine(line.ItemIndex, newQty);
				}

				return;
			}

			float qb = GameComponent_DMSNFColonialOfficeMateriel.TryGet()?.QuotaBalance ?? 0f;
			float cartTotal = ComputeCartTotalQuota();
			float spareBudget = qb - cartTotal;
			float unit = offer.QuotaPerUnit;
			int maxByQuota = unit > 0f ? Mathf.Max(0, Mathf.FloorToInt(spareBudget / unit)) : int.MaxValue;
			int room = maxCartForItem - line.Quantity;
			int apply = Mathf.Min(delta, room, maxByQuota);
			if (apply <= 0)
			{
				return;
			}

			cartLines[cartIndex] = new CartLine(line.ItemIndex, line.Quantity + apply);
		}

		private void ReturnLineToDraft(int cartIndex)
		{
			CartLine line = cartLines[cartIndex];
			draftQtyByItem[line.ItemIndex] += line.Quantity;
			cartLines.RemoveAt(cartIndex);
		}

		private static string TruncateWithEllipsis(string s, float maxWidth)
		{
			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			if (Text.CalcSize(s).x <= maxWidth)
			{
				Text.Font = pf;
				return s;
			}

			const string ell = "…";
			for (int len = s.Length - 1; len >= 1; len--)
			{
				string t = s.Substring(0, len) + ell;
				if (Text.CalcSize(t).x <= maxWidth)
				{
					Text.Font = pf;
					return t;
				}
			}

			Text.Font = pf;
			return ell;
		}

		private void DrawCartFooter(Rect foot, float total, float remainingAfter, bool affordable)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			GameComponent_DMSNFColonialOfficeMateriel comp = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			float quotaBal = comp?.QuotaBalance ?? 0f;

			Color div = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.4f);
			ColonialOfficeUIUtility.SetGuiColor(div);
			Widgets.DrawLineHorizontal(foot.x, foot.y + 6f, foot.width);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);

			Color totalCol = total > quotaBal ? ColonialOfficeUIUtility.SpecDanger : ColonialOfficeUIUtility.SpecAmber;
			string totalLine = "DMSNF_ColonialOffice_Materiel_Cart_TotalLine".Translate(FormatQuotaAmount(total));
			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(foot.x + 8f, foot.y + 14f, foot.width - 16f, 22f), totalLine, totalCol, GameFont.Small, TextAnchor.UpperCenter);

			Color remCol = ColonialOfficeUIUtility.SpecTextMutedBlue;
			string remTxt = "DMSNF_ColonialOffice_Materiel_Cart_RemainingPreview".Translate(FormatQuotaAmount(remainingAfter));
			Text.Font = GameFont.Tiny;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(foot.x + 8f, foot.y + 38f, foot.width - 16f, 18f), remTxt, remCol, GameFont.Tiny, TextAnchor.UpperCenter);
			Text.Font = pf;

			float btnW = Mathf.Min(180f, foot.width - 16f);
			Rect btn = new Rect(foot.x + (foot.width - btnW) * 0.5f, foot.y + 62f, btnW, 38f);
			if (ColonialOfficeUIUtility.DrawActionButton(btn, "DMSNF_ColonialOffice_Materiel_Btn_Submit".Translate(), affordable))
			{
				OpenSubmitConfirm(total);
			}
		}

		private void OpenSubmitConfirm(float totalCost)
		{
			StringBuilder sb = new StringBuilder();
			for (int i = 0; i < cartLines.Count; i++)
			{
				CartLine line = cartLines[i];
				ThingDef td = MaterielCatalog.ResolveDef(line.ItemIndex);
				string nm = td != null ? td.LabelCap.Resolve() : MaterielCatalog.GetOffer(line.ItemIndex).ThingDefName;
				float sub = line.Quantity * MaterielCatalog.GetOffer(line.ItemIndex).QuotaPerUnit;
				sb.AppendLine("DMSNF_ColonialOffice_Materiel_Confirm_Line".Translate(nm, line.Quantity.ToString(), FormatQuotaAmount(sub)));
			}

			sb.AppendLine();
			sb.AppendLine("DMSNF_ColonialOffice_Materiel_Confirm_Total".Translate(FormatQuotaAmount(totalCost)));
			sb.AppendLine();
			sb.Append("DMSNF_ColonialOffice_Materiel_Confirm_Outro".Translate());
			string body = sb.ToString();
			Find.WindowStack.Add(new Dialog_MessageBox(
				body,
				"DMSNF_ColonialOffice_Materiel_ConfirmBtn_OK".Translate(),
				ExecuteSubmit,
				"DMSNF_ColonialOffice_Materiel_ConfirmBtn_Cancel".Translate(),
				null,
				"DMSNF_ColonialOffice_Materiel_Confirm_Title".Translate()));
		}

		private void ExecuteSubmit()
		{
			if (ColonialOfficeRelationUtility.IsServiceSuspended())
			{
				Messages.Message(ColonialOfficeRelationUtility.ServiceSuspendedReason(), MessageTypeDefOf.RejectInput, false);
				return;
			}

			Map map = officeHost?.PrimarySettlementMap ?? Find.CurrentMap;
			if (map == null || !Find.Maps.Contains(map))
			{
				Messages.Message("DMSNF_ColonialOffice_Materiel_Msg_NoMap".Translate(), MessageTypeDefOf.RejectInput, false);
				return;
			}

			GameComponent_DMSNFColonialOfficeMateriel comp = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			if (comp == null)
			{
				return;
			}

			float total = ComputeCartTotalQuota();
			FillPendingStacksFromCart(pendingStacksScratch);
			if (total > comp.QuotaBalance || cartLines.Count == 0 || !comp.CanFulfillAllowance(pendingStacksScratch))
			{
				return;
			}

			List<MaterielPendingStack> stacks = new List<MaterielPendingStack>(pendingStacksScratch);
			if (stacks.Count == 0)
			{
				return;
			}

			List<MaterielPendingStack> cartSnapshot = new List<MaterielPendingStack>(cartLines.Count);
			for (int i = 0; i < cartLines.Count; i++)
			{
				CartLine line = cartLines[i];
				cartSnapshot.Add(new MaterielPendingStack(line.ItemIndex, MaterielCatalog.GetOffer(line.ItemIndex).ThingDefName, line.Quantity));
			}

			List<MaterielPendingStack> draftSnapshot = new List<MaterielPendingStack>();
			for (int i = 0; i < draftQtyByItem.Length; i++)
			{
				if (draftQtyByItem[i] > 0)
				{
					draftSnapshot.Add(new MaterielPendingStack(i, MaterielCatalog.GetOffer(i).ThingDefName, draftQtyByItem[i]));
				}
			}

			if (!comp.BeginDropPlacement(stacks, cartSnapshot, draftSnapshot, total, map))
			{
				return;
			}

			cartLines.Clear();
			for (int i = 0; i < draftQtyByItem.Length; i++)
			{
				draftQtyByItem[i] = 0;
			}

			officeHost?.CloseForMapInteraction();
			if (Find.TickManager != null)
			{
				Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
			}
		}
	}
}
