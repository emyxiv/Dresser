using System;
using System.Linq;

using Dalamud.Plugin.Services;

using Dresser.Extensions;
using Dresser.Logic;

using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Graphics.Render;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

using KamiToolKit.Nodes;
using KamiToolKit.Extensions;

using Lumina.Excel.Sheets;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;

namespace Dresser.Interop.Agents {
    public unsafe class InspectAgent : IDisposable {

        private readonly RenderTargetManager* _renderTargetManager;
        private readonly AgentInspect* _agentInspect;
        private readonly Character* _character;
        private readonly AgentInspect.InspectCharaView* _inspectCharaView;
        private readonly CharaView* _charaView;
        private readonly CharaViewModelData* _modelData;

        public bool IsAttachedAndVisible => _attachedNode != null && _attachedNode.IsVisible;
        private ImageNode? _attachedNode = null;
        private uint _counter;

        public InspectAgent() {
            var character = PluginServices.Context.LocalPlayer ?? throw new Exception("Failed to load Local player");
            this._character = (Character*)character.Address;

            this._renderTargetManager = RenderTargetManager.Instance();
            this._agentInspect = AgentInspect.Instance();
            this._inspectCharaView = &this._agentInspect->CharaView;
            this._charaView = &_inspectCharaView->CharaView;
            this._modelData = &_charaView->ModelData;


			PluginServices.Framework.Update += OnFrameworkUpdate;
		}

		public void Dispose() {
			PluginServices.Framework.Update -= OnFrameworkUpdate;
            _inspectCharaView->Release();
        }



        private void OnFrameworkUpdate(IFramework framework) {
            // do nothing if not displayed
            if(!IsAttachedAndVisible) return;

            // make it move on every tick frame
            _inspectCharaView->Update(this._counter, this._character);
            _inspectCharaView->Render(this._counter++);
        }

        public void AttachToUldPart(ImageNode attachedNode, ref AtkUldPart* part) {
            var inspectPartIndex = 1;
            part->LoadTexture(this._renderTargetManager->CharaViewTextures[inspectPartIndex]);
            this._renderTargetManager->CharaViewTextures[inspectPartIndex].Value->IncRef();

            // setup inspect viewport
            PluginServices.Framework.RunOnFrameworkThread(() => {
                _inspectCharaView->Initialize(&this._agentInspect->AgentInterface, 1, 0);
                _inspectCharaView->ModelData.CopyFromCharacter(_character);
            });

            // keep the attached node in memory for the is visible checks
            _attachedNode = attachedNode;

            // update appearance to current plate right away
            UpdateAppearance();
        }

        public void UpdateAppearance() {
            var plate = PluginServices.ApplyGearChange.GetCurrentPlate();
            if(plate == null) return;

            // remove all items to remove removed items (huh)
            _charaView->UnequipGear();


            // if different, set hat/visor/weapon
            if(ConfigurationManager.Config.CurrentGearDisplayHat != !_modelData->HeadgearHidden) {
                _modelData->HeadgearHidden = !ConfigurationManager.Config.CurrentGearDisplayHat;
            }
            if(ConfigurationManager.Config.CurrentGearDisplayVisor != _modelData->VisorClosed) {
                _modelData->VisorClosed = ConfigurationManager.Config.CurrentGearDisplayVisor;
            }
            if(ConfigurationManager.Config.CurrentGearDisplayWeapon != !_modelData->WeaponHidden) {
                _modelData->WeaponHidden = !ConfigurationManager.Config.CurrentGearDisplayHat;
            }

            foreach((var slot, var item) in plate.Value.Items) {
                if(item == null || item.ItemId == 0) continue;

                byte slotId = SlotToInspectAgent(slot);
                uint itemId = item?.Item.RowId ?? 0u;
                byte stain0Id = item?.Stain ?? 0;
                byte stain1Id = item?.Stain2 ?? 0;
                uint glamourItemId = 0u;
                bool applyCompanyCrest = false;

                _inspectCharaView->SetItemSlotData(slotId, itemId, stain0Id, stain1Id, glamourItemId, applyCompanyCrest);
            }

            PluginLog.Debug($"updating appearance => {this._counter}");
            _inspectCharaView->Update(this._counter, this._character);
        }
        private static byte SlotToInspectAgent(GlamourPlateSlot slot) {
            byte slotId = slot switch {
                GlamourPlateSlot.MainHand  => (byte)GlamourPlateSlot.MainHand, // wrong?
                GlamourPlateSlot.OffHand   => (byte)GlamourPlateSlot.OffHand, // wrong?
                GlamourPlateSlot.Head      => (byte)GlamourPlateSlot.Head,
                GlamourPlateSlot.Body      => (byte)GlamourPlateSlot.Body,
                GlamourPlateSlot.Hands     => (byte)GlamourPlateSlot.Hands,
                GlamourPlateSlot.Legs      => 6,
                GlamourPlateSlot.Feet      => 7,
                GlamourPlateSlot.Ears      => 8,
                GlamourPlateSlot.Neck      => 9,
                GlamourPlateSlot.Wrists    => 10,
                GlamourPlateSlot.RightRing => 11,
                GlamourPlateSlot.LeftRing  => 12,
                // bonus item (glasses) ?  => 13,
                _ => (byte)slot,
            };
            // var slotPen = slot.ToPenumbraEquipSlot();
            // PluginLog.Debug($"{slot}: {(byte)slot} => [{slotId}] => {(byte)slotPen} => {item?.Slot} => {slot.ToEquipSlotCategoryByte()}");
            return slotId;
        }

        public void SetCameraYawAndPitch(float deltaRotation, float deltaPitch) => _inspectCharaView->SetCameraYawAndPitch(deltaRotation, deltaPitch);
        public void SetCameraXAndY(float deltaX, float deltaY)                  => _inspectCharaView->SetCameraXAndY(deltaX, deltaY);
        public void SetCameraDistance(float deltaDistance)                      => _inspectCharaView->SetCameraDistance(deltaDistance);
        public void ToggleDrawWeapon(bool drawn)                                => _inspectCharaView->ToggleDrawWeapon(drawn);

        private void SetHair(byte hairId) {
            var charaView = &_inspectCharaView->CharaView;
            var modelData = &charaView->ModelData;
            var customizeData = &modelData->CustomizeData;
            customizeData->Hairstyle = hairId;
            // probably needs update counter here
        }
    }
}