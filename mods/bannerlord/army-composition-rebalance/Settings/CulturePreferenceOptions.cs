using ArmyCompositionRebalance.Composition;

namespace ArmyCompositionRebalance.Settings;

internal sealed class CulturePreferenceOptions
{
    public bool Enabled { get; set; } = true;
    public float Infantry { get; set; } = 10f;
    public float Skirmisher { get; set; } = 10f;
    public float ShockInfantry { get; set; } = 10f;
    public float Archer { get; set; } = 10f;
    public float Cavalry { get; set; } = 10f;
    public float SkirmisherCavalry { get; set; } = 10f;
    public float CavalryArcher { get; set; } = 10f;
    public float Unknown { get; set; } = 10f;

    public float GetWeight(TroopType type) => type switch
    {
        TroopType.Infantry => Infantry,
        TroopType.Skirmisher => Skirmisher,
        TroopType.ShockInfantry => ShockInfantry,
        TroopType.Archer => Archer,
        TroopType.Cavalry => Cavalry,
        TroopType.SkirmisherCavalry => SkirmisherCavalry,
        TroopType.CavalryArcher => CavalryArcher,
        _ => Unknown
    };

    public void SetWeight(TroopType type, float value)
    {
        switch (type)
        {
            case TroopType.Infantry: Infantry = value; break;
            case TroopType.Skirmisher: Skirmisher = value; break;
            case TroopType.ShockInfantry: ShockInfantry = value; break;
            case TroopType.Archer: Archer = value; break;
            case TroopType.Cavalry: Cavalry = value; break;
            case TroopType.SkirmisherCavalry: SkirmisherCavalry = value; break;
            case TroopType.CavalryArcher: CavalryArcher = value; break;
            default: Unknown = value; break;
        }
    }

    public CulturePreferenceOptions Clone()
        => new()
        {
            Enabled = Enabled,
            Infantry = Infantry,
            Skirmisher = Skirmisher,
            ShockInfantry = ShockInfantry,
            Archer = Archer,
            Cavalry = Cavalry,
            SkirmisherCavalry = SkirmisherCavalry,
            CavalryArcher = CavalryArcher,
            Unknown = Unknown
        };

    public void CopyFrom(CulturePreferenceOptions other)
    {
        Enabled = other.Enabled;
        Infantry = other.Infantry;
        Skirmisher = other.Skirmisher;
        ShockInfantry = other.ShockInfantry;
        Archer = other.Archer;
        Cavalry = other.Cavalry;
        SkirmisherCavalry = other.SkirmisherCavalry;
        CavalryArcher = other.CavalryArcher;
        Unknown = other.Unknown;
    }
}
