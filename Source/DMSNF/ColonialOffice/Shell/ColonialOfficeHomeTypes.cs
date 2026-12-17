namespace DMSNF.ColonialOffice
{
	internal enum ColonialOfficeHomeSubView
	{
		Landing,
		DutyOfficer
	}

	internal enum DutyChatSpeaker
	{
		Staff,
		Player
	}

	internal readonly struct DutyChatLine
	{
		internal readonly DutyChatSpeaker Speaker;
		internal readonly string MsgKey;

		internal DutyChatLine(DutyChatSpeaker speaker, string msgKey)
		{
			Speaker = speaker;
			MsgKey = msgKey;
		}
	}
}
