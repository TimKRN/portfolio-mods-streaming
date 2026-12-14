using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace EnnemyTroopsRecogniser.Combat
{
	internal enum PlayerWeaponKind
	{
		MeleeOrOther,
		BowOrCrossbow,
		Thrown
	}

	internal enum PlayerCombatState
	{
		Melee,
		RangedHeld,
		Aiming
	}

	internal static class PlayerCombatUtil
	{
		internal static PlayerCombatState GetCombatState(Agent main)
		{
			PlayerWeaponKind kind = GetWieldedKind(main);
			if (kind == PlayerWeaponKind.MeleeOrOther)
			{
				return PlayerCombatState.Melee;
			}

			return IsRangedAiming(main) ? PlayerCombatState.Aiming : PlayerCombatState.RangedHeld;
		}

		internal static PlayerWeaponKind GetWieldedKind(Agent main)
		{
			if (main == null || !main.IsActive())
			{
				return PlayerWeaponKind.MeleeOrOther;
			}

			try
			{
				MissionWeapon weapon = main.WieldedWeapon;
				if (weapon.IsEmpty)
				{
					return PlayerWeaponKind.MeleeOrOther;
				}

				bool hasMelee;
				bool hasShield;
				bool hasPolearm;
				bool hasNonConsumableRanged;
				bool hasThrown;
				WeaponClass ammoClass;
				weapon.GatherInformationFromWeapon(
					out hasMelee,
					out hasShield,
					out hasPolearm,
					out hasNonConsumableRanged,
					out hasThrown,
					out ammoClass);

				WeaponComponentData usage = weapon.CurrentUsageItem;
				if (usage != null)
				{
					WeaponClass wc = usage.WeaponClass;
					if (IsThrownClass(wc) || (usage.IsRangedWeapon && usage.IsConsumable))
					{
						return PlayerWeaponKind.Thrown;
					}

					if (IsBowClass(wc) || (usage.IsRangedWeapon && !usage.IsConsumable))
					{
						return PlayerWeaponKind.BowOrCrossbow;
					}
				}

				if (hasThrown)
				{
					return PlayerWeaponKind.Thrown;
				}

				if (hasNonConsumableRanged)
				{
					return PlayerWeaponKind.BowOrCrossbow;
				}
			}
			catch { }

			return PlayerWeaponKind.MeleeOrOther;
		}

		/// <summary>
		/// True while actively drawing / holding / releasing a ranged shot.
		/// Holding a bow without pressing attack is NOT aiming (crosshair alone does not count).
		/// </summary>
		internal static bool IsRangedAiming(Agent main)
		{
			if (main == null || !main.IsActive())
			{
				return false;
			}

			PlayerWeaponKind kind = GetWieldedKind(main);
			if (kind == PlayerWeaponKind.MeleeOrOther)
			{
				return false;
			}

			try
			{
				MissionWeapon weapon = main.WieldedWeapon;
				if (!weapon.IsEmpty && weapon.IsReloading)
				{
					return true;
				}
			}
			catch { }

			// Channel 1 = combat/attack; channel 0 checked as fallback.
			for (int channel = 1; channel >= 0; channel--)
			{
				try
				{
					Agent.ActionCodeType actionType = main.GetCurrentActionType(channel);
					if (actionType == Agent.ActionCodeType.ReadyRanged
						|| actionType == Agent.ActionCodeType.ReleaseRanged
						|| actionType == Agent.ActionCodeType.ReleaseThrowing
						|| actionType == Agent.ActionCodeType.Reload)
					{
						return true;
					}
				}
				catch { }

				try
				{
					Agent.ActionStage stage = main.GetCurrentActionStage(channel);
					if (stage == Agent.ActionStage.AttackReady
						|| stage == Agent.ActionStage.AttackQuickReady
						|| stage == Agent.ActionStage.ReloadMidPhase
						|| stage == Agent.ActionStage.ReloadLastPhase)
					{
						// Only treat attack-ready as aim when a ranged weapon is wielded
						// (already gated by kind above).
						return true;
					}
				}
				catch { }
			}

			// Last resort: attack key held while a ranged weapon is out.
			try
			{
				if ((main.MovementFlags & Agent.MovementControlFlag.AttackMask) != 0)
				{
					return true;
				}
			}
			catch { }

			return false;
		}

		private static bool IsBowClass(WeaponClass wc)
		{
			return wc == WeaponClass.Bow
				|| wc == WeaponClass.Crossbow
				|| wc == WeaponClass.Sling
				|| wc == WeaponClass.Pistol
				|| wc == WeaponClass.Musket;
		}

		private static bool IsThrownClass(WeaponClass wc)
		{
			return wc == WeaponClass.ThrowingAxe
				|| wc == WeaponClass.ThrowingKnife
				|| wc == WeaponClass.Javelin
				|| wc == WeaponClass.Stone
				|| wc == WeaponClass.Boulder;
		}
	}
}
