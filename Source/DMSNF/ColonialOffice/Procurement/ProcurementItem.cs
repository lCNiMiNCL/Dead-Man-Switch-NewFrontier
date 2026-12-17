using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	public class ProcurementItem : IExposable
	{
		public string thingDefName = null!;
		public int required;
		public int delivered;

		public ProcurementItem()
		{
		}

		public ProcurementItem(string defName, int req, int del = 0)
		{
			thingDefName = defName;
			required = req;
			delivered = del;
		}

		public int Remaining => Mathf.Max(0, required - delivered);

		public void ExposeData()
		{
			Scribe_Values.Look(ref thingDefName!, "def");
			Scribe_Values.Look(ref required, "req", 0);
			Scribe_Values.Look(ref delivered, "del", 0);
		}
	}
}
