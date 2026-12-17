using UnityEngine;

namespace DMSNF.ColonialOffice
{
	internal interface IColonialOfficePage
	{
		string Title { get; }

		void Draw(Rect inRect, Dialog_DMSColonialOffice host);
	}
}
