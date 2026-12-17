using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 通用初次引导提示卡片：从右侧滑入的叠加式提示，暖铜左竖条，匹配 CRT/复古未来终端风格。
	/// 用法：页面在 Draw 中判断 seen 标志，调用 Draw() 并根据返回值标记已看过。
	/// </summary>
	internal static class ColonialOfficeTipCard
	{
		private const float CardMaxWidth = 320f;
		private const float CardMinHeight = 52f;
		private const float StripWidth = 4f;
		private const float CloseBtnSize = 18f;
		private const float HorizontalPad = 12f;
		private const float ContentLeft = StripWidth + HorizontalPad;
		private const float TopPad = 10f;
		private const float TitleToBodyGap = 6f;
		private const float BottomPad = 10f;
		private const float CloseBtnPad = 8f;
		private const float CardTopMargin = 12f;

		private const float SlideInDuration = 0.25f;
		private const float SlideOutDuration = 0.18f;

		private static readonly Dictionary<string, float> TipAnimStates = new Dictionary<string, float>();

		/// <summary>
		/// 在 containerRect 内绘制提示卡片（锚定右上角，从右侧滑入）。
		/// 调用方应在窗口 PreOpen/PostClose 时调用 ClearState 清除残留。
		/// </summary>
		/// <param name="containerRect">容器区域（如目录区 catalogRect）</param>
		/// <param name="tipKey">唯一标识，用于内部动画状态追踪</param>
		/// <param name="visible">当前是否应该可见（由调用方根据 seen 标志决定）</param>
		/// <param name="title">标题（Small 字体）</param>
		/// <param name="body">正文（Tiny 字体，最多 2 行）</param>
		/// <param name="accentColor">左竖条颜色，默认 SpecWarmCopper</param>
		/// <returns>用户点击关闭按钮时为 true，调用方应标记已看过并设 visible=false</returns>
		internal static bool Draw(Rect containerRect, string tipKey, bool visible,
			string title, string body, Color? accentColor = null)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			string slideKey = "slide_" + tipKey;
			bool isHiding = TipAnimStates.TryGetValue("hiding_" + tipKey, out float hiding) && hiding > 0.5f;

			if (!visible && !isHiding)
			{
				// 未激活且不在退出动画中：若之前有残留动画值且已归零，清理返回
				if (TipAnimStates.TryGetValue(slideKey, out float st) && st < 0.001f)
				{
					CleanupState(tipKey);
					return false;
				}

				// 第一次变为不可见，开始退出动画
				TipAnimStates["hiding_" + tipKey] = 1f;
				TipAnimStates["startTime_" + tipKey] = Time.realtimeSinceStartup;
				isHiding = true;
			}

			if (visible && isHiding)
			{
				// 重新变为可见，取消退出
				TipAnimStates["hiding_" + tipKey] = 0f;
				TipAnimStates["startTime_" + tipKey] = Time.realtimeSinceStartup;
				isHiding = false;
			}

			if (visible && !isHiding && !TipAnimStates.ContainsKey("startTime_" + tipKey))
			{
				TipAnimStates["startTime_" + tipKey] = Time.realtimeSinceStartup;
			}

			float startTime = TipAnimStates.TryGetValue("startTime_" + tipKey, out float stVal)
				? stVal : Time.realtimeSinceStartup;
			float duration = isHiding ? SlideOutDuration : SlideInDuration;
			float elapsed = Time.realtimeSinceStartup - startTime;
			float t = Mathf.Clamp01(elapsed / duration);
			float eased = t * (2f - t); // ease-out
			float slideProgress = isHiding ? (1f - eased) : eased;

			TipAnimStates[slideKey] = slideProgress;

			// 仅在退出动画完成时清理并停止绘制；入场动画第一帧允许 slideProgress 接近 0
			if (isHiding && slideProgress < 0.001f)
			{
				CleanupState(tipKey);
				return false;
			}

			Color accent = accentColor ?? ColonialOfficeUIUtility.SpecWarmCopper;

			float cardW = Mathf.Min(CardMaxWidth, containerRect.width * 0.55f);
			float innerW = cardW - ContentLeft - HorizontalPad;

			// 测量标题
			GameFont prevFont = Text.Font;
			Text.Font = GameFont.Small;
			float titleH = Text.CalcSize(title).y;
			Text.Font = prevFont;

			float bodyH = MeasureBodyHeight(innerW, body);
			float cardH = TopPad + titleH + TitleToBodyGap + bodyH + BottomPad;
			cardH = Mathf.Max(cardH, CardMinHeight);

			float cardX = containerRect.xMax - cardW * slideProgress;
			float cardY = containerRect.y + CardTopMargin;

			Rect cardRect = new Rect(cardX, cardY, cardW, cardH);

			// 背景
			ColonialOfficeUIUtility.DrawBoxSolid(cardRect, ColonialOfficeUIUtility.SpecPanelBg);

			// 边框
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(cardRect, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);

			// 左竖条
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(cardRect.x, cardRect.y, StripWidth, cardRect.height), accent);

			// 标题
			Rect titleR = new Rect(cardRect.x + ContentLeft, cardRect.y + TopPad,
				innerW - CloseBtnSize - CloseBtnPad, titleH);
			ColonialOfficeUIUtility.DrawColoredLabel(titleR, title,
				ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);

			// 正文
			Rect bodyR = new Rect(cardRect.x + ContentLeft,
				titleR.yMax + TitleToBodyGap,
				innerW - CloseBtnSize - CloseBtnPad,
				bodyH);
			DrawTipBody(bodyR, body);

			// 关闭按钮
			Rect closeR = new Rect(cardRect.xMax - CloseBtnSize - CloseBtnPad,
				cardRect.y + CloseBtnPad,
				CloseBtnSize, CloseBtnSize);
			bool hoverClose = Mouse.IsOver(closeR);
			Color closeCol = hoverClose
				? ColonialOfficeUIUtility.SpecDanger
				: ColonialOfficeUIUtility.SpecTextMutedBlue;
			ColonialOfficeUIUtility.DrawColoredLabel(closeR, "[×]", closeCol,
				GameFont.Tiny, TextAnchor.MiddleCenter);

			if (Widgets.ButtonInvisible(closeR, false))
			{
				return true;
			}

			return false;
		}

		/// <summary>窗口关闭时清理动画状态，避免残留。</summary>
		internal static void ClearState(string tipKey)
		{
			CleanupState(tipKey);
		}

		private static void CleanupState(string tipKey)
		{
			TipAnimStates.Remove("slide_" + tipKey);
			TipAnimStates.Remove("startTime_" + tipKey);
			TipAnimStates.Remove("hiding_" + tipKey);
		}

		private static float MeasureBodyHeight(float width, string body)
		{
			if (body.NullOrEmpty())
			{
				return 0f;
			}

			GameFont prev = Text.Font;
			bool prevWw = Text.WordWrap;
			Text.Font = GameFont.Tiny;
			Text.WordWrap = true;
			float h = Text.CalcHeight(body, width);
			Text.WordWrap = prevWw;
			Text.Font = prev;
			return h;
		}

		private static void DrawTipBody(Rect rect, string body)
		{
			if (body.NullOrEmpty())
			{
				return;
			}

			bool prevWw = Text.WordWrap;
			Text.WordWrap = true;
			ColonialOfficeUIUtility.DrawColoredLabel(rect, body,
				ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			Text.WordWrap = prevWw;
		}
	}
}
