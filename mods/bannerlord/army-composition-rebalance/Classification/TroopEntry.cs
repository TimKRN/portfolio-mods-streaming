using TroopType = ArmyCompositionRebalance.Composition.TroopType;

namespace ArmyCompositionRebalance.Classification;

internal sealed class TroopEntry
{
    public TroopEntry(
        string stringId,
        string name,
        string cultureBucket,
        int tier,
        string defaultGroup,
        TroopType xmlAutoType)
    {
        StringId = stringId;
        Name = name;
        CultureBucket = cultureBucket;
        Tier = tier;
        DefaultGroup = defaultGroup;
        XmlAutoType = xmlAutoType;
    }

    public string StringId { get; }
    public string Name { get; }
    public string CultureBucket { get; }
    public int Tier { get; }
    public string DefaultGroup { get; }
    public TroopType XmlAutoType { get; }
}
