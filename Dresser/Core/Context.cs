using System;
using System.Linq;
using System.Threading;

using AllaganLib.GameSheets.Model;

using Dalamud.Game.ClientState.Customize;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.Config;
using Dalamud.Interface.Windowing;

using Dresser.Interop.Addons;
using Dresser.Interop.Agents;

using Lumina.Excel.Sheets;

namespace Dresser.Core {
	internal class Context : IDisposable {

		public bool IsGlamingAtDresser = false;
		public bool IsCurrentGearWindowOpen = false;
		public bool IsBrowserWindowOpen = false;
		public bool IsDyePickerPopupOpen = false;
		public bool IsAnyPlateSelectionOpen => MiragePlateAgent.IsAnyPlateSelectionOpen();
		public ushort? SelectedPlate = null;

		public IPlayerCharacter? LocalPlayer => FetchOnThread(()=> PluginServices.Objects.LocalPlayer);
		public CharacterRace? LocalPlayerRace = null;
		public CharacterSex? LocalPlayerGender = null;
		public ClassJob? LocalPlayerClass = null;
		public short LocalPlayerLevel = 0;
		public GrandCompany? LocalPlayerGrandCompany = null;
		public ulong LocalPlayerCharacterId = 0;
		public nint? LocalPlayerAddress = null;
		public ushort? LocalPlayerIndex = 0;
		public ICustomizeData? LocalPlayerCustomizeData = null;

		private Timer Every5seconds;

		// Stuff executed every 5s
		public bool AllaganToolsState = false;
		public bool GlamourerState = false;
		public bool PenumbraState = false;
		public bool ChangePostureConfigState = false;
		public uint ChangePostureConfigTime = 0;
		public int PenumbraModCountInApplyCollection = 0;



		public Context() {
			Every5seconds = new Timer(ExecutedEvery5Seconds, null, 0, 5000); // set a 5 seconds interval
			//Refresh();
		}
		public void Dispose() {
			LocalPlayerRace = null;
			LocalPlayerGender = null;
			LocalPlayerClass = null;
			LocalPlayerLevel = 0;
			Every5seconds.Dispose();
			Every5seconds = null!;
		}

		public bool HasConfirmedApplyIntoDresser = false;
		public bool IsApplyingIntoDresser => PluginServices.ApplyGearChange.DifferencesToApply.Count > 0 && HasConfirmedApplyIntoDresser;

		private bool _lastState_IsGlamingAtDresser = false;
		public ushort? LastState_SelectedPlate = null;
		public delegate void OnChangeGlamingAtDresserDelegate(bool newIsGlamingAtDresser);
		public static event OnChangeGlamingAtDresserDelegate? OnChangeGlamingAtDresser;

		public IWindow? LastFocusedWindow = null;
		public void Refresh() {

			LocalPlayerIndex = PluginServices.Objects.LocalPlayer?.ObjectIndex ?? 0;
			LocalPlayerAddress = LocalPlayer?.Address;
			LocalPlayerCustomizeData = LocalPlayer?.CustomizeData;

			IsGlamingAtDresser = MiragePlateAgent.IsGlamingAtDresser();
			if (IsGlamingAtDresser != _lastState_IsGlamingAtDresser) OnChangeGlamingAtDresser?.Invoke(IsGlamingAtDresser);
			_lastState_IsGlamingAtDresser = IsGlamingAtDresser;

			if (IsGlamingAtDresser) {
				SelectedPlate = PluginServices.MiragePlateAgent.CurrentPlateIndex();
				if(SelectedPlate != null && SelectedPlate != LastState_SelectedPlate) {
					AddonListeners.TriggerPlateChanged(SelectedPlate, LastState_SelectedPlate);
				}
				LastState_SelectedPlate = SelectedPlate;
			} else {
				LastState_SelectedPlate = null;
				SelectedPlate = null;
			}

			try { IsCurrentGearWindowOpen = Plugin.GetInstance()?.IsDresserVisible() ?? false; } catch (Exception) { IsCurrentGearWindowOpen = false; }

			if (IsCurrentGearWindowOpen) {
				IsBrowserWindowOpen = Plugin.GetInstance()?.IsBrowserVisible() ?? false;
				var windowSystem = Plugin.GetInstance().WindowSystem;
				if (windowSystem.HasAnyFocus)
					LastFocusedWindow = windowSystem.Windows.FirstOrDefault(w => w.IsFocused);
			} else {
				LastFocusedWindow = null;
				IsBrowserWindowOpen = false;
			}


			var localPlayer = LocalPlayer;
			// LocalPlayer = PluginServices.Objects.LocalPlayer;
			if (localPlayer != null) {
				LocalPlayerCharacterId = PluginServices.PlayerState.ContentId;
				LocalPlayerRace = (CharacterRace)localPlayer.Customize[(int)CustomizeIndex.Race];
				LocalPlayerGender = (CharacterSex)localPlayer.Customize[(int)CustomizeIndex.Gender];
				LocalPlayerClass = localPlayer.ClassJob.Value;
				LocalPlayerLevel = localPlayer.Level;
				LocalPlayerGrandCompany = PluginServices.PlayerState.GrandCompany.ValueNullable;
			}

		}

		private void ExecutedEvery5Seconds(object? state) {
			if (!PluginServices.PlayerState.IsLoaded || !IsCurrentGearWindowOpen) return;
			AllaganToolsState = PluginServices.AllaganTools.IsInitialized();
			GlamourerState = PluginServices.Glamourer.IsInitialized();
			PenumbraState = PluginServices.Penumbra.GetEnabledState();
			PenumbraModCountInApplyCollection = PluginServices.Penumbra.CountModsDresserApplyCollection();


			PluginServices.Framework.RunOnFrameworkThread(() => {
				if (PluginServices.GameConfig.TryGet(UiConfigOption.IdleEmoteRandomType, out bool zzz)) {
					ChangePostureConfigState = zzz;
				}
				if (PluginServices.GameConfig.TryGet(UiConfigOption.IdleEmoteTime, out uint zzz1)) {
					ChangePostureConfigTime = zzz1;
				}
			});
		}
		public bool MustGlamourerApply() {
			return
				true
				//GlamourerState
				//&& !ConfigurationManager.Config.ForceStandaloneAppearanceApply
				;
		}
		private T? FetchOnThread<T>(Func<T> zzz) {
			T? variable = default;
			PluginServices.Framework.RunOnFrameworkThread(() => {
				variable = zzz.Invoke();
			});
			return variable;
		}
	}
}
