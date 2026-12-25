using Dispatch;

using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Interfaces;
using Dresser.Interop.Agents;
using Dresser.Logic;
using Dresser.Models;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;


namespace Dresser.Core {
	public static class ConfigurationManager {
		public static Configuration Config {
			get;
			set;
		} = null!;

		public static bool IsLoaded = false;


		public static readonly Configuration Default = new();

		public static string ConfigurationFile {
			get {
				return PluginServices.PluginInterface.ConfigFile.ToString();
			}
		}
		public static void Load() {
			PluginLog.Verbose("Loading configuration");

			var loadConfigStopwatch = new Stopwatch();
			loadConfigStopwatch.Start();

			if (!File.Exists(ConfigurationFile)) {
				Config = new Configuration();
				Config.Load();
				return;
			}

			string jsonText = File.ReadAllText(ConfigurationFile);
			jsonText = jsonText.Replace("\"$type\":\"CriticalCommonLib.Models.InventoryItem, CriticalCommonLib\"", "\"$type\":\"Dresser.Models.InventoryItem, Dresser\"");
			jsonText = jsonText.Replace("\"$type\":\"Dresser.Structs.Dresser.InventoryItem, Dresser\"", "\"$type\":\"Dresser.Models.InventoryItem, Dresser\"");
			var inventoryToolsConfiguration = JsonConvert.DeserializeObject<Configuration>(jsonText, new JsonSerializerSettings() {
				//DefaultValueHandling = DefaultValueHandling,
				SerializationBinder = MinifyBinder,
				ContractResolver = MinifyResolver
			});
			if (inventoryToolsConfiguration == null) {
				Config = new Configuration();
				Config.Load();
				return;
			}


			loadConfigStopwatch.Stop();
			PluginLog.Verbose("Took " + loadConfigStopwatch.Elapsed.TotalSeconds + " to load inventories.");
			Config = inventoryToolsConfiguration;

			// Config migration
			Config.Migrate();

			Config.MarkReloaded();
			IsLoaded = true;
		}

		public static void Save() {
			var loadConfigStopwatch = new Stopwatch();
			loadConfigStopwatch.Start();

			PluginLog.Verbose("Saving dresser configuration");
			try {
				File.WriteAllText(ConfigurationFile, JsonConvert.SerializeObject(Config, Formatting.None, new JsonSerializerSettings() {
					TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
					TypeNameHandling = TypeNameHandling.Objects,
					ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
					DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate,
					SerializationBinder = MinifyBinder,
				    Error = (sender, args) => {
						PluginLog.Error($"Serialization error at path '{args.ErrorContext.Path}': {args.ErrorContext.Error}");
					},
					ContractResolver = MinifyResolver
				}));

				loadConfigStopwatch.Stop();
				PluginLog.Verbose("Took " + loadConfigStopwatch.Elapsed.TotalSeconds + " to save configuration.");
			} catch (Exception e) {
				PluginLog.Error(e, $"Failed to save dresser configuration due to {e.Message}");
			}
		}



		private static SerialQueue _saveQueue = new SerialQueue();

		public static void SaveAsync() {
			_saveQueue.DispatchAsync(Save);
		}

		public static void ClearQueue() {
			_saveQueue.Dispose();
			_saveQueue = null!;
		}
		public static MinifyResolver MinifyResolver => _minifyResolver ??= new();
		private static MinifyResolver? _minifyResolver;
		public static MinifyBinder MinifyBinder => _minifyBinder ??= new();
		private static MinifyBinder? _minifyBinder;
	}


	public class MinifyResolver : DefaultContractResolver {
		private readonly Dictionary<string, string> PropertyMappings;

		public MinifyResolver() {
			this.PropertyMappings = new(){
				// from critical impact
				{"Container", "con"},{"Slot", "sl"},{"ItemId", "iid"},{"Spiritbond", "sb"},{"Condition", "cnd"},{"Quantity", "qty"},{"Stain", "stn"},{"Stain2", "stn2"},{"Flags", "flgs"},{"Materia0", "mat0"},{"Materia1", "mat1"},{"Materia2", "mat2"},{"Materia3", "mat3"},{"Materia4", "mat4"},{"MateriaLevel0", "matl0"},{"MateriaLevel1", "matl1"},{"MateriaLevel2", "matl2"},{"MateriaLevel3", "matl3"},{"MateriaLevel4", "matl4"},{"SortedCategory", "soc"},{"SortedSlotIndex", "ssi"},{"SortedContainer", "sc"},{"RetainerId", "retid"},{"GlamourId", "glmid"},

				{"QuantityNeeded", "qtn"},
				{"GearSetNames", "gsn"},
				{"GearSets", "gs"},
				{"ModName", "mn"},
				{"ModModelPath", "mmp"},
				{"ModWebsite", "mw"},
				{"DebugName", "dbn"},
				{"ModDirectory", "md"},
				{"ModAuthor", "ma"},
				{"ModVersion", "mv"},
				{"ModIconPath", "mip"},

			};
		}

		//protected override string resolve
		protected override string ResolvePropertyName(string propertyName) {
			var resolved = PropertyMappings.TryGetValue(propertyName, out var resolvedName);
			return (resolved ? resolvedName : base.ResolvePropertyName(propertyName)) ?? propertyName;
		}
	}

	public class MinifyBinder : DefaultSerializationBinder {
		private readonly Dictionary<string, string> TypeToCode;
    	private readonly Dictionary<string, Type> CodeToType;

		public MinifyBinder() {
			TypeToCode = new() {
				{typeof(Vector4).FullName!, "t-v4"},
				{typeof(InventoryItem).FullName!, "t-ii"},
				{typeof(InventoryItemSet).FullName!, "t-iis"},
				{typeof(GlamourPlateSlot).FullName!, "t-gps"},
				{typeof(SlotEx).FullName!, "t-sl"},
				{typeof(Dictionary<GlamourPlateSlot, InventoryItem?>).FullName!, "t-d-gps-iin"},
				{typeof(Dictionary<SlotEx, ISlotable?>).FullName!, "t-d-sl-isl"},
				{typeof((InventoryItemOrder.OrderMethod, InventoryItemOrder.OrderDirection)).FullName!, "t-t-ordm-ordd"},
			};
			CodeToType = TypeToCode.ToDictionary(kv => kv.Value, kv => Type.GetType(kv.Key)!);
		}

		public override void BindToName(Type serializedType, out string? assemblyName, out string? typeName) {
			if (TypeToCode.TryGetValue(serializedType.FullName!, out var code)) {
				typeName = code;
				assemblyName = null;
				return;
			}
			base.BindToName(serializedType, out assemblyName, out typeName);
		}


		public override Type BindToType(string? assemblyName, string typeName) {
			return CodeToType.TryGetValue(typeName, out var t) ? t : base.BindToType(assemblyName, typeName);
		}
	}
	public class SlotableDictionaryConverter : JsonConverter<Dictionary<SlotEx, ISlotable?>> {

		public override Dictionary<SlotEx, ISlotable?> ReadJson(JsonReader reader, Type objectType,
				Dictionary<SlotEx, ISlotable?>? existingValue, bool hasExistingValue, JsonSerializer serializer) {
			var jObject = JObject.Load(reader);

			// The dictionary's own discriminator, e.g. "t-d-gps-iin" (legacy) or "t-d-sl-isl" (current)
			var dictTypeAlias = jObject["$type"]?.Value<string>();
			bool isLegacy = dictTypeAlias == "t-d-gps-iin";

			var result = new Dictionary<SlotEx, ISlotable?>();

			foreach (var prop in jObject.Properties()) {
				if (prop.Name == "$type")
					continue; // dictionary-level discriminator, not a slot entry

				if (prop.Value.Type == JTokenType.Null) {
					result[isLegacy ? MigrateSlot(prop.Name) : ParseSlotEx(prop.Name)] = null;
					continue;
				}

				if (isLegacy) {
					var legacyItem = prop.Value.ToObject<InventoryItem>(serializer);
					result[MigrateSlot(prop.Name)] = legacyItem;
				} else {
					// current format: each value may itself carry $type if it's polymorphic
					result[ParseSlotEx(prop.Name)] = ReadSlotable(prop.Value, serializer);
				}
			}
			return result;
		}

		private static SlotEx MigrateOrParseSlot(string name) {
			// try new-format parse first, fall back to legacy mapping
			if (Enum.TryParse<SlotEx>(name, ignoreCase: true, out var result))
				return result;
			return MigrateSlot(name);
		}
		private static SlotEx ParseSlotEx(string name) {
			// Try parsing the name
			if (Enum.TryParse<SlotEx>(name, ignoreCase: true, out var result))
				return result;

			// and the uint as a fallback
			if (uint.TryParse(name, out var numeric) && Enum.IsDefined(typeof(SlotEx), numeric))
				return (SlotEx)numeric;

			throw new JsonSerializationException($"Unable to parse '{name}' as {nameof(SlotEx)}.");
		}
		private static SlotEx MigrateSlot(string name) {
			// Try parsing the name
			if (Enum.TryParse<GlamourPlateSlot>(name, ignoreCase: true, out var result))
				return result.ToSlotEx();

			// and the uint as a fallback
			if (uint.TryParse(name, out var numeric) && Enum.IsDefined(typeof(GlamourPlateSlot), numeric))
				return ((GlamourPlateSlot)numeric).ToSlotEx();

			throw new JsonSerializationException($"Unable to parse '{name}' as {nameof(SlotEx)}.");
		}
		private static ISlotable? ReadSlotable(JToken token, JsonSerializer serializer) {
			if (token.Type == JTokenType.Null)
				return null;

			var typeAlias = token["$type"]?.Value<string>();
			if (typeAlias == null)
				throw new JsonSerializationException($"Missing $type for polymorphic ISlotable value: {token}");

			// Reuse the same binder the serializer is configured with
			var binder = serializer.SerializationBinder ?? new DefaultSerializationBinder();
			var concreteType = binder.BindToType(null, typeAlias) ?? Type.GetType(typeAlias);

			if (concreteType == null || !typeof(ISlotable).IsAssignableFrom(concreteType))
				throw new JsonSerializationException($"Unresolvable or invalid ISlotable type alias '{typeAlias}'.");

			return (ISlotable?)token.ToObject(concreteType, serializer);
		}
		public override void WriteJson(JsonWriter writer, Dictionary<SlotEx, ISlotable?>? value, JsonSerializer serializer) {
			serializer.Serialize(writer, value, typeof(Dictionary<SlotEx, ISlotable?>)); // let default logic + binder handle it
		}
	}
}

