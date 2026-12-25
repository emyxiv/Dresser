using Dresser.Enums;
using Dresser.Services.Ipc;
using Dresser.Models;

using SubKindsPlayerCharacter = Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter;

namespace Dresser.Extensions {
	public static class PlayerCharacterExtention {


		// apply appearance of single item
		public static void SetWeaponVisibility(this SubKindsPlayerCharacter playerCharacter) {
			PluginServices.Glamourer.SetMetaData(GlamourerService.MetaData.Weapon, ConfigurationManager.Config.CurrentGearDisplayWeapon);
		}
		public static void SetHatVisibility(this SubKindsPlayerCharacter playerCharacter) {
			PluginServices.Glamourer.SetMetaData(GlamourerService.MetaData.Hat, ConfigurationManager.Config.CurrentGearDisplayHat);
		}
		public static void SetVisorVisibility(this SubKindsPlayerCharacter playerCharacter) {
			PluginServices.Glamourer.SetMetaData(GlamourerService.MetaData.Visor, ConfigurationManager.Config.CurrentGearDisplayVisor);
		}
		public static void SetMetaVisibility(this SubKindsPlayerCharacter playerCharacter) {
			PluginServices.Glamourer.SetMetaData(new() {
				{ GlamourerService.MetaData.Weapon, ConfigurationManager.Config.CurrentGearDisplayWeapon},
				{ GlamourerService.MetaData.Hat, ConfigurationManager.Config.CurrentGearDisplayHat},
				{ GlamourerService.MetaData.Visor, ConfigurationManager.Config.CurrentGearDisplayVisor},
			});
		}


	}
}
