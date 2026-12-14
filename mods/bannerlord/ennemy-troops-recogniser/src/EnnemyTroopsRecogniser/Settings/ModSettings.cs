using System;
using EnnemyTroopsRecogniser.Combat;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using TaleWorlds.InputSystem;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace EnnemyTroopsRecogniser.Settings
{
	internal sealed class ModSettings : AttributeGlobalSettings<ModSettings>
	{
		private static readonly string[] ToggleKeyIds =
		{
			"None",
			"Numpad0", "Numpad1", "Numpad2", "Numpad3", "Numpad4",
			"Numpad5", "Numpad6", "Numpad7", "Numpad8", "Numpad9",
			"NumpadMultiply", "NumpadPeriod",
			"Insert", "Home", "End", "PageUp", "PageDown",
			"F6", "F7", "F8", "F9", "F10",
			"X", "C", "V", "B", "N", "M"
		};

		public override string Id => "EnnemyTroopsRecogniser_v1";

		public override string DisplayName =>
			new TextObject("{=etr_mod_name}Ennemy Troops Recogniser").ToString();

		public override string FolderName => "EnnemyTroopsRecogniser";

		public override string FormatType => "json";

		[SettingPropertyBool("{=etr_enable}Enable mod", Order = 0, RequireRestart = false,
			HintText = "{=etr_enable_hint}Master switch. When off, no enemy outlines are drawn.")]
		[SettingPropertyGroup("{=etr_group_general}General", GroupOrder = 0)]
		public bool Enabled { get; set; } = true;

		[SettingPropertyDropdown("{=etr_hotkey}Toggle hotkey", Order = 1, RequireRestart = false,
			HintText = "{=etr_hotkey_hint}Press this key in battle to turn outlines on/off for the current mission.")]
		[SettingPropertyGroup("{=etr_group_general}General")]
		public Dropdown<HotkeyOption> ToggleHotkey { get; set; } =
			new Dropdown<HotkeyOption>(CreateHotkeys(), selectedIndex: 6);

		[SettingPropertyBool("{=etr_toggle_msg}Show toggle message", Order = 2, RequireRestart = false,
			HintText = "{=etr_toggle_msg_hint}Display a short on-screen message when the hotkey toggles outlines.")]
		[SettingPropertyGroup("{=etr_group_general}General")]
		public bool ShowToggleMessage { get; set; } = true;

		[SettingPropertyDropdown("{=etr_mode_melee}Visual mode — melee", Order = 0, RequireRestart = false,
			HintText = "{=etr_mode_melee_hint}Visual used while holding a melee weapon (or no ranged weapon).")]
		[SettingPropertyGroup("{=etr_group_outline}Outline", GroupOrder = 1)]
		public Dropdown<VisualModeOption> VisualModeMelee { get; set; } =
			new Dropdown<VisualModeOption>(CreateVisualModes(), selectedIndex: 0);

		[SettingPropertyDropdown("{=etr_mode_ranged}Visual mode — ranged held", Order = 1, RequireRestart = false,
			HintText = "{=etr_mode_ranged_hint}Visual used while holding a bow/crossbow/thrown weapon without drawing.")]
		[SettingPropertyGroup("{=etr_group_outline}Outline")]
		public Dropdown<VisualModeOption> VisualModeRanged { get; set; } =
			new Dropdown<VisualModeOption>(CreateVisualModes(), selectedIndex: 0);

		[SettingPropertyDropdown("{=etr_mode_aiming}Visual mode — aiming", Order = 2, RequireRestart = false,
			HintText = "{=etr_mode_aiming_hint}Visual used while drawing / holding aim with a ranged weapon.")]
		[SettingPropertyGroup("{=etr_group_outline}Outline")]
		public Dropdown<VisualModeOption> VisualModeAiming { get; set; } =
			new Dropdown<VisualModeOption>(CreateVisualModes(), selectedIndex: 2); // Head ring

		[SettingPropertyFloatingInteger("{=etr_distance}Melee distance (m)", 1f, 200f, "0.0 m", Order = 3, RequireRestart = false,
			HintText = "{=etr_distance_hint}Distance used with melee / no ranged weapon (or when adaptive ranged distances are off).")]
		[SettingPropertyGroup("{=etr_group_outline}Outline")]
		public float OutlineDistance { get; set; } = 3f;

		[SettingPropertyBool("{=etr_xray}X-ray through blockers", Order = 4, RequireRestart = false,
			HintText = "{=etr_xray_hint}OFF (recommended): outline/ring only if the camera sees the enemy. ON: ignore occlusion.")]
		[SettingPropertyGroup("{=etr_group_outline}Outline")]
		public bool ShowThroughGeometry { get; set; } = false;

		[SettingPropertyDropdown("{=etr_colour}Outline colour", Order = 5, RequireRestart = false,
			HintText = "{=etr_colour_hint}Colour used for fighting enemies.")]
		[SettingPropertyGroup("{=etr_group_outline}Outline")]
		public Dropdown<ColorOption> OutlineColour { get; set; } =
			new Dropdown<ColorOption>(CreateColors(), selectedIndex: 0);

		[SettingPropertyBool("{=etr_flee}Outline fleeing enemies", Order = 6, RequireRestart = false,
			HintText = "{=etr_flee_hint}Keep outlining enemies that are running away.")]
		[SettingPropertyGroup("{=etr_group_outline}Outline")]
		public bool OutlineFleeing { get; set; } = true;

		[SettingPropertyDropdown("{=etr_flee_colour}Fleeing outline colour", Order = 7, RequireRestart = false,
			HintText = "{=etr_flee_colour_hint}Colour used for enemies that are running away.")]
		[SettingPropertyGroup("{=etr_group_outline}Outline")]
		public Dropdown<ColorOption> FleeingOutlineColour { get; set; } =
			new Dropdown<ColorOption>(CreateColors(), selectedIndex: 1);

		[SettingPropertyBool("{=etr_horses}Outline enemy horses", Order = 8, RequireRestart = false,
			HintText = "{=etr_horses_hint}Also outline mounts of enemy riders (body-contour modes only).")]
		[SettingPropertyGroup("{=etr_group_outline}Outline")]
		public bool OutlineHorses { get; set; } = false;

		[SettingPropertyInteger("{=etr_max}Max outlined enemies", 0, 500, "0", Order = 9, RequireRestart = false,
			HintText = "{=etr_max_hint}Performance cap (nearest first). 0 = no limit.")]
		[SettingPropertyGroup("{=etr_group_outline}Outline")]
		public int MaxOutlined { get; set; } = 250;

		[SettingPropertyBool("{=etr_dist_adaptive}Adaptive ranged distances", Order = 0, RequireRestart = false,
			HintText = "{=etr_dist_adaptive_hint}ON: use the bow/throw distances below when a ranged weapon is wielded. OFF: always use melee distance.")]
		[SettingPropertyGroup("{=etr_group_distance}Distances", GroupOrder = 2)]
		public bool AdaptiveRangedDistances { get; set; } = true;

		[SettingPropertyBool("{=etr_dist_split_thrown}Separate thrown weapons", Order = 1, RequireRestart = false,
			HintText = "{=etr_dist_split_thrown_hint}ON: javelins / throwing axes / knives use their own distances. OFF: all ranged weapons use bow/crossbow distances.")]
		[SettingPropertyGroup("{=etr_group_distance}Distances")]
		public bool SeparateThrownDistances { get; set; } = true;

		[SettingPropertyFloatingInteger("{=etr_dist_bow}Bow / crossbow (m)", 1f, 200f, "0.0 m", Order = 2, RequireRestart = false,
			HintText = "{=etr_dist_bow_hint}Distance while wielding a bow, crossbow or sling, not aiming.")]
		[SettingPropertyGroup("{=etr_group_distance}Distances")]
		public float DistanceBow { get; set; } = 25f;

		[SettingPropertyFloatingInteger("{=etr_dist_bow_aim}Bow / crossbow aiming (m)", 1f, 200f, "0.0 m", Order = 3, RequireRestart = false,
			HintText = "{=etr_dist_bow_aim_hint}Distance while drawing / holding aim with a bow, crossbow or sling.")]
		[SettingPropertyGroup("{=etr_group_distance}Distances")]
		public float DistanceBowAiming { get; set; } = 45f;

		[SettingPropertyFloatingInteger("{=etr_dist_thrown}Thrown weapons (m)", 1f, 200f, "0.0 m", Order = 4, RequireRestart = false,
			HintText = "{=etr_dist_thrown_hint}Distance while wielding a throwing weapon, not aiming (needs Separate thrown weapons).")]
		[SettingPropertyGroup("{=etr_group_distance}Distances")]
		public float DistanceThrown { get; set; } = 12f;

		[SettingPropertyFloatingInteger("{=etr_dist_thrown_aim}Thrown aiming (m)", 1f, 200f, "0.0 m", Order = 5, RequireRestart = false,
			HintText = "{=etr_dist_thrown_aim_hint}Distance while aiming a throwing weapon (needs Separate thrown weapons).")]
		[SettingPropertyGroup("{=etr_group_distance}Distances")]
		public float DistanceThrownAiming { get; set; } = 20f;

		[SettingPropertyBool("{=etr_field}Field battles", Order = 0, RequireRestart = false,
			HintText = "{=etr_field_hint}Enable outlines in open-field battles.")]
		[SettingPropertyGroup("{=etr_group_scenes}Scenes", GroupOrder = 3)]
		public bool InFieldBattles { get; set; } = true;

		[SettingPropertyBool("{=etr_siege}Sieges", Order = 1, RequireRestart = false,
			HintText = "{=etr_siege_hint}Enable outlines in siege battles.")]
		[SettingPropertyGroup("{=etr_group_scenes}Scenes")]
		public bool InSieges { get; set; } = true;

		[SettingPropertyBool("{=etr_naval}Naval battles", Order = 2, RequireRestart = false,
			HintText = "{=etr_naval_hint}Enable outlines in naval battles / naval raids (War Sails).")]
		[SettingPropertyGroup("{=etr_group_scenes}Scenes")]
		public bool InNavalBattles { get; set; } = true;

		[SettingPropertyBool("{=etr_hideout}Hideouts", Order = 3, RequireRestart = false,
			HintText = "{=etr_hideout_hint}Enable outlines in hideout assaults.")]
		[SettingPropertyGroup("{=etr_group_scenes}Scenes")]
		public bool InHideouts { get; set; } = true;

		[SettingPropertyBool("{=etr_arena}Tournaments & arenas", Order = 4, RequireRestart = false,
			HintText = "{=etr_arena_hint}Enable outlines in tournaments, arena practice and arena duels.")]
		[SettingPropertyGroup("{=etr_group_scenes}Scenes")]
		public bool InTournamentsAndArenas { get; set; } = false;

		[SettingPropertyBool("{=etr_stealth}Stealth & indoor missions", Order = 5, RequireRestart = false,
			HintText = "{=etr_stealth_hint}Enable outlines in stealth, prison break, disguise and indoor missions.")]
		[SettingPropertyGroup("{=etr_group_scenes}Scenes")]
		public bool InStealthAndIndoor { get; set; } = false;

		[SettingPropertyBool("{=etr_custom}Custom Battle", Order = 6, RequireRestart = false,
			HintText = "{=etr_custom_hint}Enable outlines in the Custom Battle menu fights.")]
		[SettingPropertyGroup("{=etr_group_scenes}Scenes")]
		public bool InCustomBattle { get; set; } = true;

		[SettingPropertyBool("{=etr_other}Other combat missions", Order = 7, RequireRestart = false,
			HintText = "{=etr_other_hint}Enable outlines in other combat scenes that do not match the categories above.")]
		[SettingPropertyGroup("{=etr_group_scenes}Scenes")]
		public bool InOtherCombat { get; set; } = true;

		private static VisualModeOption[] CreateVisualModes()
		{
			return new[]
			{
				new VisualModeOption("BodyContour", "etr_mode_body", "Body contour"),
				new VisualModeOption("TorsoRing", "etr_mode_torso", "Torso ring"),
				new VisualModeOption("HeadRing", "etr_mode_head", "Head ring"),
				new VisualModeOption("Both", "etr_mode_both", "Body + torso ring"),
				new VisualModeOption("BodyAndHead", "etr_mode_body_head", "Body + head ring")
			};
		}

		private static ColorOption[] CreateColors()
		{
			return new[]
			{
				new ColorOption("Red", "etr_color_red", "Red"),
				new ColorOption("Orange", "etr_color_orange", "Orange"),
				new ColorOption("Yellow", "etr_color_yellow", "Yellow"),
				new ColorOption("Magenta", "etr_color_magenta", "Magenta"),
				new ColorOption("Cyan", "etr_color_cyan", "Cyan"),
				new ColorOption("White", "etr_color_white", "White")
			};
		}

		private static HotkeyOption[] CreateHotkeys()
		{
			HotkeyOption[] keys = new HotkeyOption[ToggleKeyIds.Length];
			for (int i = 0; i < ToggleKeyIds.Length; i++)
			{
				keys[i] = new HotkeyOption(ToggleKeyIds[i]);
			}

			return keys;
		}

		internal string GetEffectiveVisualModeId(Agent main)
		{
			PlayerCombatState state = PlayerCombatUtil.GetCombatState(main);
			Dropdown<VisualModeOption> dropdown;
			switch (state)
			{
				case PlayerCombatState.Aiming:
					dropdown = VisualModeAiming;
					break;
				case PlayerCombatState.RangedHeld:
					dropdown = VisualModeRanged;
					break;
				default:
					dropdown = VisualModeMelee;
					break;
			}

			return dropdown?.SelectedValue?.Id ?? "BodyContour";
		}

		internal float GetEffectiveOutlineDistance(Agent main)
		{
			if (!AdaptiveRangedDistances || main == null || !main.IsActive())
			{
				return OutlineDistance;
			}

			PlayerCombatState state = PlayerCombatUtil.GetCombatState(main);
			if (state == PlayerCombatState.Melee)
			{
				return OutlineDistance;
			}

			PlayerWeaponKind kind = PlayerCombatUtil.GetWieldedKind(main);
			bool aiming = state == PlayerCombatState.Aiming;
			bool useThrown = SeparateThrownDistances && kind == PlayerWeaponKind.Thrown;

			if (useThrown)
			{
				return aiming ? DistanceThrownAiming : DistanceThrown;
			}

			return aiming ? DistanceBowAiming : DistanceBow;
		}

		internal InputKey? GetToggleKey()
		{
			string name = ToggleHotkey?.SelectedValue?.Id;
			if (string.IsNullOrEmpty(name) || string.Equals(name, "None", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}

			return Enum.TryParse(name, true, out InputKey key) ? key : (InputKey?)null;
		}

		internal uint GetOutlineColourValue()
		{
			return ColourOf(OutlineColour?.SelectedValue?.Id, "Red");
		}

		internal uint GetFleeingOutlineColourValue()
		{
			return ColourOf(FleeingOutlineColour?.SelectedValue?.Id, "Orange");
		}

		internal int GetOutlineCap()
		{
			return MaxOutlined > 0 ? MaxOutlined : int.MaxValue;
		}

		private static uint ColourOf(string name, string fallback)
		{
			switch (name ?? fallback)
			{
				case "Orange": return 0xFFFF6A00u;
				case "Yellow": return 0xFFFFFF00u;
				case "Magenta": return 0xFFFF00FFu;
				case "Cyan": return 0xFF00FFFFu;
				case "White": return 0xFFFFFFFFu;
				case "Red": return 0xFFFF1A1Au;
				default:
					return fallback == "Orange" ? 0xFFFF6A00u : 0xFFFF1A1Au;
			}
		}
	}
}
