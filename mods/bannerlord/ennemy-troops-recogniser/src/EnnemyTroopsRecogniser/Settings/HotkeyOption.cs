using TaleWorlds.Localization;

namespace EnnemyTroopsRecogniser.Settings
{
	internal sealed class HotkeyOption
	{
		internal string Id { get; }

		internal HotkeyOption(string id)
		{
			Id = id;
		}

		public override string ToString()
		{
			if (string.Equals(Id, "None", System.StringComparison.OrdinalIgnoreCase))
			{
				return new TextObject("{=etr_key_none}None").ToString();
			}

			return Id;
		}
	}
}
