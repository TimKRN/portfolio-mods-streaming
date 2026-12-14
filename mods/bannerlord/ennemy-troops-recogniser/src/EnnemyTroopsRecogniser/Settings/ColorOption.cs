using TaleWorlds.Localization;

namespace EnnemyTroopsRecogniser.Settings
{
	internal sealed class ColorOption
	{
		internal string Id { get; }

		private readonly string _textId;
		private readonly string _english;

		internal ColorOption(string id, string textId, string english)
		{
			Id = id;
			_textId = textId;
			_english = english;
		}

		public override string ToString()
		{
			return new TextObject("{=" + _textId + "}" + _english).ToString();
		}
	}
}
