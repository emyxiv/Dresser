using System;
using System.Linq;
using System.Numerics;

using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;

using Dresser.Extensions;
using Dresser.Logic;

using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Graphics.Render;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;

using KamiToolKit.Nodes;
using KamiToolKit.Extensions;


namespace Dresser.Interop.Agents {
    public unsafe class PreviewAgent : IDisposable {

        private RenderTargetManager* _renderTargetManager;

        private static RaptureGearsetModule* RaptureGearsetInstance()
            => RaptureGearsetModule.Instance();
        private static AgentBannerEditor* AgentInstance()
            => AgentBannerEditor.Instance();

        private AgentBannerEditor* _agent;
        private CharaViewPortrait* _charaViewPortrait;
        private Character* _character;
        private CharaView* _charaView;
        private CharaViewModelData* _modelData;
        private AgentBannerEditorState* _editorState;

        /// <summary>
        /// configured chara view index
        /// usually used:
        ///  (character) status = 0
        ///  inspect / (retainer)status, glamour dresser, adventure plate = 1
        ///  preview = 2
        ///  potrait = 4
        /// </summary>
        private readonly int _clientObjectIndex = 5;

        // variable for internal functionning
        private ImageNode? _attachedNode = null;
        private uint _counter;
        private bool _preventingWindow = false;
        private static bool _cancelledAddon = false;
        internal bool _isHalfStarted = false;

        public bool Initialized { get; private set; } = false;

        // ── Constructor & Dispose ────────────────────────────────────────
        public PreviewAgent() {
            PluginServices.Framework.Update += OnFrameworkUpdate;
        }

		public void Dispose() {
            PluginServices.Framework.Update -= OnFrameworkUpdate;
            DeInitialize();
        }

		// ── Start/stop Agent ─────────────────────────────────────────────
		// These methods are used switch to proper conditions
        // to render the preview
        // They are mostly used by the constructor and dispose

        private void PostConstruct() {

        }

        public void Initialize()
            => InitializeAndDo();
        public void InitializeAndDo(System.Action? doAfterInitialize = null) {

            // if the instance is already started, we can just use it
            ReCheckInitialized();
            if (Initialized) {
                PluginLog.Debug($"instance already started, no need to run it again");
                doAfterInitialize?.Invoke();
                return;
            }

            // exit if we can't do that trick
            if (IsUnsafeToOpenBannerEditor())
                return;


            PreventWindowOpening();

            var character = PluginServices.Context.LocalPlayer ?? throw new Exception("Failed to load Local player, unable to start preview");
            this._character = (Character*)character.Address;

            _renderTargetManager = RenderTargetManager.Instance();

            // load the agent
            _agent = AgentInstance();
            if(_agent == null) throw new Exception("AgentBannerEditor is not present, unable to start preview");


            // Send a signal to open the AddonBannerEditor window
            // It takes time so we need to wait before proceeding
            var numGearset = RaptureGearsetInstance()->CurrentGearsetIndex;
            _agent->OpenForGearset(numGearset);


            // we wait for the agent/addon to finish "half starting"
            this.WaitForHalfStartedState(() => {
                PluginLog.Debug("Agent/Addon should be started now");

                // now we do it async in InitializeAndDo() and PostConstruct(), as sync is not an option (we need to wait for the agents/addons to start)
                // load various instances
                _editorState = _agent->EditorState;
                if(_editorState == null) throw new Exception("AgentBannerEditorState is not present, unable to start preview");

                _charaViewPortrait = _editorState->CharaView;
                if(_charaViewPortrait == null) throw new Exception("CharaViewPortrait is not present, unable to start preview");

                this._charaView = &_charaViewPortrait->CharaView;
                if(_charaView == null) throw new Exception("CharaView is not present, unable to start preview");

                this._modelData = &_charaView->ModelData;
                if(_modelData == null) throw new Exception("CharaViewModelData is not present, unable to start preview");

                ReleaseWindowOpening();
                PopulateData();

                Initialized = true;
                PluginLog.Debug($"finished initializing: IsAgentInHalfStartedState:{IsAgentInHalfStartedState()}");

                // after initialized, we do what the callback requested
                // on framework thread, as it's probably something ktk based
                PluginServices.Framework.RunOnFrameworkThread(() => {
                    doAfterInitialize?.Invoke();
                });
            });
        }
        public void PreventWindowOpening() {
            PluginServices.AddonLifecycle.RegisterListener(AddonEvent.PreOpen, "BannerEditor", BannerEditorPreventOpen);
            _preventingWindow = true;
        }
        public void ReleaseWindowOpening() {
            PluginServices.AddonLifecycle.UnregisterListener(BannerEditorPreventOpen);
            _preventingWindow = false;
        }

        public void DeInitialize() {
            if (Initialized) {
                if(_charaViewPortrait != null)
                    _charaViewPortrait->Release();
            }

            Initialized = false;
            _configured = false;

            ReleaseWindowOpening();
            CloseHalfStartedAgent();

        }

        public void ReCheckInitialized() {
            if(Initialized && !IsAgentInHalfStartedState()) {
                DeInitialize();
            }
        }

        public void CloseHalfStartedAgent() {
            // only close it if in the "half started" state, as if the user opened the portraits manually, it's either closed or fully opened
            if (IsAgentInHalfStartedState()) {
                // opening for a gearset will actually close it as if the user closed the addon window
                _agent->OpenForGearset(0);
            }

            // unregister the hack to open agent/adon in "half started" state, just in case it persisted
            ReleaseWindowOpening();
        }

        /// <summary>
        /// Tells if the agent/addon is "half started"
        /// </summary>
        public bool IsAgentInHalfStartedState() {
            // the "half started" state is:
            return _agent != null && _agent->IsAgentActive()          // agent is active
                && _agent->EditorState != null                        // BannerEditorState is present
                && _agent->GetAddonStatus() == AddonStatus.NotLoaded; // addon is not loaded
        }

        /// <summary>
        /// Tells if the agent/addon is "half started", but static
        /// </summary>
        public bool IsReady() {
            return
                Initialized
                && PluginServices.Context.LocalPlayer != null
                && IsAgentInHalfStartedState();
        }

        public static void BannerEditorPreventOpen(AddonEvent type, AddonArgs args) {
            args.PreventOriginal();
            _cancelledAddon = true;
        }
        public bool HasOpenBeenCancelled()
            => _cancelledAddon;

        /// <summary>
        /// Tells if it is unsafe to "half start" the agent/addon
        /// Warning: it always unsafe when already "half started", as EditingPortrait condition is enabled while in "half started" state
        /// </summary>
        public static bool IsUnsafeToOpenBannerEditor() {

            if (!PluginServices.ClientState.IsLoggedIn)
                return true;

            if(RaptureGearsetInstance()->NumGearsets == 0)
                return true;

            return PluginServices.Condition.Any(ConditionFlag.BetweenAreas, ConditionFlag.BetweenAreas51, ConditionFlag.EditingPortrait);
        }

        /// <summary>
        /// Used by the Node that will render
        /// </summary>
        public void AttachToUldPart(ImageNode attachedNode, ref AtkUldPart* part) {
            part->LoadTexture(this._renderTargetManager->CharaViewTextures[(int)_clientObjectIndex]);
            this._renderTargetManager->CharaViewTextures[(int)_clientObjectIndex].Value->IncRef();
            this._charaViewPortrait->ClientObjectIndex = (uint)_clientObjectIndex;
            this._charaViewPortrait->ClientObjectId = 0x82;

            // setup inspect viewport
            PluginServices.Framework.RunOnFrameworkThread(() => {
                _charaViewPortrait->Initialize(&this._agent->AgentInterface, (uint)_clientObjectIndex, 0);
                _charaViewPortrait->ModelData.CopyFromCharacter(_character);
            });

            // keep the attached node in memory for the is visible checks
            _attachedNode = attachedNode;

            // update appearance to current plate right away
            UpdateAppearance();
        }
        public bool IsNodeAttachedAndVisible()
            => _attachedNode != null && _attachedNode.IsVisible;


        public uint MaxBackgrounds {get; private set;} = 0;
        public uint MaxPoses {get; private set;} = 0;
        public uint MaxExpressions {get; private set;} = 0;
        private void PopulateData() {
            MaxBackgrounds = _editorState->Backgrounds.MaxUnlockedEntriesCount;
            MaxPoses       = _editorState->Poses.MaxUnlockedEntriesCount;
            MaxExpressions = _editorState->Expressions.MaxUnlockedEntriesCount;
        }

		// ── Appearance updates ───────────────────────────────────────────

        private void ConfigurePreview() {
            _charaViewPortrait->BannerBg = (short)ConfigurationManager.Config.PreviewAgentBackground;
            SetBackground(ConfigurationManager.Config.PreviewAgentBackground);
            SetAmbientLightingColor(ConfigurationManager.Config.PreviewAgentAmbientLightingColor);
            SetDirectionalLightingColor(ConfigurationManager.Config.PreviewAgentDirectionalLightingColor);
            SetDirectionalLightingAngle(ConfigurationManager.Config.PreviewAgentDirectionalLightingAngle);
            ResetCamera();
            _configured = true;
        }
        private void OnFrameworkUpdate(IFramework framework) {
            if(!Initialized)
                return;

            // do nothing if not node is not visible on screen
            if(!IsNodeAttachedAndVisible())
                return;

            // make it move on every tick frame
            _charaViewPortrait->Update(this._counter, this._character);
            _charaViewPortrait->Render(this._counter++);

            if(!_configured)
                ConfigurePreview();
        }

        private bool _configured = false;
        public void UpdateAppearance() {
            if(!Initialized)
                return;
            var plate = PluginServices.ApplyGearChange.GetCurrentPlate();
            if(plate == null) return;

            // remove all items to remove removed items (huh)
            _charaView->UnequipGear();

            var gearData = &_editorState->GearData;

            // if different, set hat/visor/weapon
            if(ConfigurationManager.Config.CurrentGearDisplayHat != !_modelData->HeadgearHidden) {
                _modelData->HeadgearHidden = !ConfigurationManager.Config.CurrentGearDisplayHat;
                // _charaViewPortrait->PortraitCharacterData.HeadgearHidden = !ConfigurationManager.Config.CurrentGearDisplayHat;
            }
            if(ConfigurationManager.Config.CurrentGearDisplayVisor != _modelData->VisorClosed) {
                _modelData->VisorClosed = ConfigurationManager.Config.CurrentGearDisplayVisor;
                // _charaViewPortrait->PortraitCharacterData.VisorClosed = ConfigurationManager.Config.CurrentGearDisplayVisor;
            }
            if(ConfigurationManager.Config.CurrentGearDisplayWeapon != !_modelData->WeaponHidden) {
                _modelData->WeaponHidden = !ConfigurationManager.Config.CurrentGearDisplayHat;
            }


            foreach((var slot, var item) in plate.Value.Items) {
                if(item == null || item.ItemId == 0) continue;

                byte slotId = SlotToInspectAgent(slot);
                uint itemId = item.Item.RowId;
                byte stain0Id = item.Stain;
                byte stain1Id = item.Stain2;
                uint glamourItemId = 0u;
                bool applyCompanyCrest = false;
                if(slot == GlamourPlateSlot.MainHand) {
                    var zz = _modelData->WeaponModelIds;
                    var aeza = zz[0];
                    var modelMain = item.Item.ModelMainItemModel();

                    aeza.Id = modelMain.Id;
                    aeza.Variant = modelMain.Variant;
                    aeza.Type = modelMain.Base;
                    aeza.Stain0 = item.Stain;
                    aeza.Stain1 = item.Stain2;
                    aeza.Value = item.Item.Base.ModelMain;

                    var tryonItems = _charaViewPortrait->Items;

                    var index = 0;
                    int? firstInterestSlot = null;
                    int? secondInterestSlot = null;
                    foreach(var tryonItem in tryonItems) {
                        if(tryonItem.EquipSlotCategory == 0)
                            firstInterestSlot = index;
                        if(tryonItem.EquipSlotCategory == 0xE)
                            secondInterestSlot = index;
                        index++;
                    }
                    var indexForItem = firstInterestSlot ?? secondInterestSlot;
                    if(indexForItem == null)
                        continue;

                    var jobId = item.Item.ClassJobCategory?.RowId ?? 0u;
                    gearData->ClassJobId = (byte)jobId;
                    _charaViewPortrait->PoseClassJob = (short)jobId;
                    _charaViewPortrait->PortraitCharacterData.ClassJobId = (byte)jobId;
                    // _charaViewPortrait->Items[indexForItem.Value].ClassJobId = (byte)jobId;
                    // gearData->ite


                    _charaViewPortrait->Items[indexForItem.Value].SlotId = slotId;
                    _charaViewPortrait->Items[indexForItem.Value].ItemId = item.ItemId;
                    _charaViewPortrait->Items[indexForItem.Value].Stain0Id = item.Stain;
                    _charaViewPortrait->Items[indexForItem.Value].Stain1Id = item.Stain2;
                    // _charaViewPortrait->Items[indexForItem.Value].HasStain0 = item.Stain > 0;
                    // _charaViewPortrait->Items[indexForItem.Value].HasStain1 = item.Stain2 > 0;
                    _charaViewPortrait->Items[indexForItem.Value].EquipSlotCategory = slotId;
                    // _charaViewPortrait->Items[indexForItem.Value].GlamourId = 0u;
                    _charaViewPortrait->Items[indexForItem.Value].ModelMain = item.Item.Base.ModelMain;
                    _charaViewPortrait->Items[indexForItem.Value].ModelSub = item.Item.Base.ModelSub;
                    _charaViewPortrait->Items[indexForItem.Value].GlamourItemId = 0u;
                    _charaViewPortrait->Items[indexForItem.Value].GlamourStain0Id = 0;
                    _charaViewPortrait->Items[indexForItem.Value].GlamourStain1Id = 0;

                    _charaViewPortrait->PortraitCharacterData.ItemIds[slotId] = item.ItemId;

                    // _charaViewPortrait->
                    // todo: test with load character data






                } else {
                    // equip
                    _charaViewPortrait->SetItemSlotData(slotId, itemId, stain0Id, stain1Id, glamourItemId, applyCompanyCrest);
                }
            }

            _editorState->HasDataChanged = true;
            // _charaViewPortrait->SetModelData(_modelData);
            // _charaViewPortrait->SetModelData(exported);
            // _charaViewPortrait->ImportPortraitData(exported);


            // _agent->EditorState->GearData.GearVisibilityFlag = true;
            PluginLog.Debug($"updating appearance => {this._counter}");
            _charaViewPortrait->Update(this._counter, this._character);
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

        public short GetRotation() => _charaViewPortrait->ImageRotation;
        public void SetRotation(short rotation) {
            var clampedRota = Math.Clamp(rotation,(short)-90, (short)90);
            _charaViewPortrait->ImageRotation = clampedRota;
        }
        public void SetDirectionalLightingAngle(Vector2 angles) {
            var h = (short)Math.Clamp(Math.Round(angles.X),-180, 180);
            var v = (short)Math.Clamp(Math.Round(angles.Y),-180, 180);
            _charaViewPortrait->SetDirectionalLightingAngle(v, h);
        }
        public void SetDirectionalLightingColor(Vector4 color) {
            var byteColor = color.ToByteColor();
            _charaViewPortrait->SetDirectionalLightingColor(byteColor.R, byteColor.G, byteColor.B);
            _charaViewPortrait->SetDirectionalLightingBrightness(byteColor.A);
        }
        public void SetAmbientLightingColor(Vector4 color) {
            var byteColor = color.ToByteColor();
            _charaViewPortrait->SetAmbientLightingColor(byteColor.R, byteColor.G, byteColor.B);
            _charaViewPortrait->SetAmbientLightingBrightness(byteColor.A);
        }
        public void SetBackground(ushort id) {
            var max = _editorState->Backgrounds.MaxUnlockedEntriesCount;
            var clampedId = (ushort)Math.Clamp(id, 1u, max);
            _charaViewPortrait->SetBackground(clampedId);
        }
        public void SetPose(ushort id){
            var max = _editorState->Poses.MaxUnlockedEntriesCount;
            var clampedId = (byte)Math.Clamp(id, 1u, max);
            _charaViewPortrait->SetPose(clampedId);
        }
        public void SetPoseTimed(ushort id, float time) {
            var max = _editorState->Poses.MaxUnlockedEntriesCount;
            var clampedId = (byte)Math.Clamp(id, 1u, max);
            _charaViewPortrait->SetPoseTimed(clampedId, time);
        }
        public void SetExpression(byte id) {
            var max = _editorState->Expressions.MaxUnlockedEntriesCount;
            var clampedId = (byte)Math.Clamp(id, 1u, max);
            var zzae = &_editorState->BannerEntry;
            zzae->Expression = clampedId;
            _charaViewPortrait->SetExpression(clampedId);
        }
        public void SetCameraPosition(Vector4 cam, Vector4 target) {
            var halfCam = cam.ToHalfVector4();
            var halfCamPtr = &halfCam;
            var halfTarget = target.ToHalfVector4();
            var halfTargetPtr = &halfTarget;
            _charaViewPortrait->SetCameraPosition(halfTargetPtr, halfTargetPtr);
        }
        public void SetCameraZoom(byte zoom)
            => _charaViewPortrait->SetCameraZoom(zoom);
        public byte GetCameraZoom()
            => _charaViewPortrait->CameraZoom;
        public void SetEyeDirection(Vector2 a)
            => _charaViewPortrait->SetEyeDirection(a.X,a.Y);
        public void SetHeadDirection(Vector2 a)
            => _charaViewPortrait->SetHeadDirection(a.X,a.Y);
        public void ApplyCameraPositions()
            => _charaViewPortrait->ApplyCameraPositions();
        public float GetAnimationTime()
            => _charaViewPortrait->GetAnimationTime();
        public void ResetCamera()
            => _charaViewPortrait->ResetCamera();
        public void ResetEyeDirection()
            => _charaViewPortrait->ResetEyeDirection();
        public void ResetPositions()
            => _charaViewPortrait->ResetPositions();
        public bool IsAnimationPaused()
            => _charaViewPortrait->IsAnimationPaused();
        public void ToggleAnimationPlayback(bool paused)
            => _charaViewPortrait->ToggleAnimationPlayback(paused);
        public void ToggleCharacterVisibility(bool visible)
            => _charaViewPortrait->ToggleCharacterVisibility(visible);
        public void ToggleDrawWeapon(bool drawn)
            => _charaViewPortrait->ToggleDrawWeapon(drawn);
        public void ToggleGearVisibility(bool hideVisor, bool hideWeapon, bool closeVisor, bool hideVieraEars)
            => _charaViewPortrait->ToggleGearVisibility(hideVisor, hideWeapon, closeVisor, hideVieraEars);

        public void SetCameraYawAndPitch(float deltaRotation, float deltaPitch) => _charaViewPortrait->SetCameraYawAndPitch(deltaRotation, deltaPitch);
        public void SetCameraXAndY(float deltaX, float deltaY)                  => _charaViewPortrait->SetCameraXAndY(deltaX, deltaY);
        public float GetCameraDistance()                      => _charaViewPortrait->CameraDistance;
        public void SetCameraDistance(float deltaDistance)                      => _charaViewPortrait->SetCameraDistance(deltaDistance);
        public void SetCameraDistanceAndZoom(float deltaDistance) {
            // disambiguation:
            //    rl zoom = ffixv "distance"
            //    rl fov  = ffixv "zoom"
            // the comments below use rl terms

            // basically, it uses zoom (distance) when closer, and use fov (zoom) when further

            // todo: make multiplier configurable
            var multiplier = 3f;
            deltaDistance *= multiplier;

            var isZoomIn = deltaDistance < 0;
            var currentDistance = GetCameraDistance();
            var currentZoom = GetCameraZoom();

            var deltaZoom = deltaDistance * 1f;
            var newZoom = (float)currentZoom - deltaZoom;
            var byteZoom = (byte)Math.Clamp(newZoom, 0f, 255f);

            if(isZoomIn) {
                // if zoom in
                if(currentZoom < 200) {
                    // if zoom in and we are not at min fov, only reduce fov
                    SetCameraZoom(byteZoom);
                } else {
                    // if fov is min, only increase zoom
                    SetCameraDistance(deltaDistance);
                }

            } else {
                // zoom out
                if(currentDistance < 2f) {
                    // if zoom out and zoom is not minimal, only reduce zoom
                    SetCameraDistance(deltaDistance);
                } else {
                    // if zoom is minimal, only increase fov
                    SetCameraZoom(byteZoom);
                }

            }
        }

        public void ToggleDisplayGear(bool display) {
            // this._inspectCharaView->HideOtherEquipment = !display;
        }

        private void SetHair(byte hairId) {
            var charaView = &_charaViewPortrait->CharaView;
            var modelData = &charaView->ModelData;
            var customizeData = &modelData->CustomizeData;
            customizeData->Hairstyle = hairId;
            // probably needs update counter here
        }
    }
}