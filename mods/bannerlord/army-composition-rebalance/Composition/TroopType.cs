namespace ArmyCompositionRebalance.Composition;

public enum TroopType
{
    Infantry,
    Skirmisher,
    ShockInfantry,
    Archer,
    /// <summary>All non-skirmisher, non-horse-archer mounted melee (incl. former shock cavalry).</summary>
    Cavalry,
    SkirmisherCavalry,
    CavalryArcher,
    Unknown
}
