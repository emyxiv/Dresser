using System.Linq;
using System.Numerics;

using Dalamud.Bindings.ImGui;

using Dresser.Interfaces;

using Glamourer.GameData;

using Newtonsoft.Json;


namespace Dresser.Models.Colors {
    public class HairColor(byte value, bool isHighlight) : IColor {

        public byte Value = value;
        public bool IsHighlight = isHighlight;
		[JsonIgnore]
        public HairColorData Base => GetDataByValue(Value);

        public Vector4? ColorVector4()
            => Base.ToVector4();



        private static HairColorData GetDataByValue(byte value) {
            if(PluginServices.Context.LocalPlayer == null) {
                throw new System.Exception("unable to find player");
            }
            var tribe = PluginServices.Context.LocalPlayer.CustomizeData.Tribe;
            var gender = PluginServices.Context.LocalPlayer.CustomizeData.Sex;
            var data = GetDataColor0(tribe, gender);

            return data.First(c=>c.Value == value);
        }
		[JsonIgnore]
        private static ColorParameters ColorParameters {
            get {
                field ??= new ColorParameters(PluginServices.DataManager, PluginServices.PluginLog);
                return field;
            }
        } = null;

        /// <summary> Obtain available hair colors for the given clan and gender. </summary>
        public static HairColorData[] GetDataColor0(byte tribe, byte gender) {
            // return existing cache if same as request
            if(    PluginServices.Storage.HairColorList != null
                && PluginServices.Storage.HairColorListTribe == tribe
                && PluginServices.Storage.HairColorListGender == gender
                ) return PluginServices.Storage.HairColorList;


            // if (race is > SubRace.Veena or SubRace.Unknown)
            //     throw new ArgumentOutOfRangeException(nameof(race), race, null);

            var gv  = gender;
            var idx = (((int)tribe) * 2 + gv) * 5 + 3;

            var colors = CreateColors(ColorParameters, 0x1200 + ((idx + 1) << 8), 192);

            // store in cache
            PluginServices.Storage.HairColorList = colors;
            PluginServices.Storage.HairColorListTribe = tribe;
            PluginServices.Storage.HairColorListGender = gender;
            return colors;
        }
        public static HairColorData[] GetDataColor1() {
            // return existing cache if same as request
            if(PluginServices.Storage.HairHighlightsList != null) return PluginServices.Storage.HairHighlightsList;

            var colors = CreateColors(ColorParameters, 256,  192);

            // store in cache
            PluginServices.Storage.HairHighlightsList = colors;
            return colors;
        }


        /// <summary> Create generic color sets from the parameters. </summary>
        private static HairColorData[] CreateColors(ColorParameters colorParameters, int offset, int num, bool light = false) {
            var ret = new HairColorData[num];
            var idx = 0;
            foreach (var value in colorParameters.GetSlice(offset, num))
            {
                ret[idx] = new HairColorData((byte)(light ? 128 + idx : idx), value, (ushort)(offset + idx));
                ++idx;
            }

            return ret;
        }
    }
    public class HairColorData(byte value, uint color, ushort id) {
        public byte Value = value;
        public uint Color = color;
        public ushort Id = id;

        public Vector4 ToVector4() => ImGui.ColorConvertU32ToFloat4(Color);
    }
}