using ArmyCompositionRebalance.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace ArmyCompositionRebalance.Models;

internal sealed class BlockBanditRecruitmentModel : PrisonerRecruitmentCalculationModel
{
    private readonly PrisonerRecruitmentCalculationModel _previous;

    public BlockBanditRecruitmentModel(PrisonerRecruitmentCalculationModel? previous)
    {
        _previous = previous ?? new DefaultPrisonerRecruitmentCalculationModel();
    }

    public override int CalculateRecruitableNumber(PartyBase party, CharacterObject character)
        => _previous.CalculateRecruitableNumber(party, character);

    public override ExplainedNumber GetConformityChangePerHour(PartyBase party, CharacterObject character)
        => _previous.GetConformityChangePerHour(party, character);

    public override int GetConformityNeededToRecruitPrisoner(CharacterObject character)
        => _previous.GetConformityNeededToRecruitPrisoner(character);

    public override float GetPrisonerRecruitmentMoraleEffect(PartyBase party, CharacterObject character, int num)
        => _previous.GetPrisonerRecruitmentMoraleEffect(party, character, num);

    public override bool ShouldPartyRecruitPrisoners(PartyBase party)
        => _previous.ShouldPartyRecruitPrisoners(party);

    public override bool IsPrisonerRecruitable(PartyBase party, CharacterObject character, out int conformityNeeded)
    {
        if (SettingsData.BlockBanditPrisonerRecruitment && character.Occupation == Occupation.Bandit)
        {
            conformityNeeded = 0;
            return false;
        }

        return _previous.IsPrisonerRecruitable(party, character, out conformityNeeded);
    }
}
