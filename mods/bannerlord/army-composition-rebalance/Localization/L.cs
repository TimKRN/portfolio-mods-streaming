using TaleWorlds.Localization;

namespace ArmyCompositionRebalance.Localization;

internal static class L
{
    /// <summary>Unresolved Bannerlord loc id for MCM (resolved at display time).</summary>
    public static string Id(string id, string english)
        => $"{{={id}}}{english}";

    /// <summary>Resolved string for in-game UI / messages.</summary>
    public static string T(string id, string english)
        => new TextObject(Id(id, english)).ToString();
}
