
using System;
using System.IO;
using System.Linq;
using System.Text;
using HarmonyLib;
using Lunaris;
using UnityEngine;

namespace ErenshorItemExporter
{
    internal static class PluginIdentity
    {
        public const string Guid = "com.github.Jhenox.erenshoritemexporter";
        public const string Version = "0.1.0";
    }

    [LunarisPlugin(
        "Erenshor Item Exporter",
        PluginIdentity.Version,
        "Jhenox",
        "Exports Erenshor item definitions to JSON")]
    [LunarisPermission(LunarisPermission.Harmony)]
    public class Plugin : LunarisPlugin
    {
        private static bool Initialized;
        private static Plugin ActiveInstance;
        private Harmony harmony;

        private void Awake()
        {
            if (Initialized)
            {
                Logging.LogWarning(
                    "Duplicate Item Exporter initialization detected.");
                enabled = false;
                return;
            }

            Initialized = true;
            ActiveInstance = this;

            try
            {
                Logging.LogInfo(
                    "Erenshor Item Exporter loaded. Version " +
                    PluginIdentity.Version + ".");

                harmony = new Harmony(PluginIdentity.Guid);
                harmony.PatchAll(typeof(Plugin).Assembly);

                Logging.LogInfo(
                    "Item database export patch installed.");
            }
            catch (Exception ex)
            {
                Logging.LogError(
                    "Item Exporter initialization failed: " + ex);

                Cleanup();
                enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (ActiveInstance == this)
                Cleanup();
        }

        private void Cleanup()
        {
            if (harmony != null)
            {
                harmony.UnpatchAll(PluginIdentity.Guid);
                harmony = null;
            }

            ActiveInstance = null;
            Initialized = false;
        }
    }

    [HarmonyPatch(typeof(ItemDatabase), "Start")]
    internal static class ItemDatabaseStartPatch
    {
        private static bool Exported;

        [HarmonyPostfix]
        private static void Postfix(ItemDatabase __instance)
        {
            if (Exported ||
                __instance == null ||
                __instance.ItemDB == null)
            {
                return;
            }

            try
            {
                var items = __instance.ItemDB
                    .Where(item =>
                        item != null &&
                        !string.IsNullOrEmpty(item.Id))
                    .Select(item => new ExportedItem
                    {
                        Id = item.Id,
                        ItemName = item.ItemName,
                        RequiredSlot = item.RequiredSlot.ToString(),
                        WeaponType = item.ThisWeaponType.ToString(),
                        ItemLevel = item.ItemLevel,
                        ItemValue = item.ItemValue,
                        Stackable = item.Stackable,
                        Unique = item.Unique,
                        RareItem = item.RareItem,
                        Lore = item.Lore,
                        HP = item.HP,
                        AC = item.AC,
                        Mana = item.Mana,
                        WeaponDmg = item.WeaponDmg,
                        WeaponDly = item.WeaponDly,
                        Str = item.Str,
                        End = item.End,
                        Dex = item.Dex,
                        Agi = item.Agi,
                        Int = item.Int,
                        Wis = item.Wis,
                        Cha = item.Cha,
                        Res = item.Res,
                        MR = item.MR,
                        ER = item.ER,
                        PR = item.PR,
                        VR = item.VR,
                        NoTradeNoDestroy = item.NoTradeNoDestroy,
                        PlayerCannotSell = item.PlayerCannotSell,
                        Relic = item.Relic
                    })
                    .OrderBy(item => item.ItemName)
                    .ToArray();

                if (items.Length == 0)
                    throw new InvalidOperationException(
                        "The item database contained no exportable items.");

                // Verify Unity can serialize an individual item.
                string firstItemJson = JsonUtility.ToJson(items[0]);

                if (string.IsNullOrEmpty(firstItemJson) ||
                    !firstItemJson.Contains("\"Id\"") ||
                    !firstItemJson.Contains("\"ItemName\""))
                {
                    throw new InvalidOperationException(
                        "Unity failed to serialize item fields.");
                }

                // Serialize items individually to avoid JsonUtility
                // omitting the nested Items array.
                StringBuilder json = new StringBuilder();

                json.AppendLine("{");
                json.AppendLine("  \"SchemaVersion\": 1,");
                json.Append("  \"ExportedAtUtc\": ");
                json.Append(JsonUtility.ToJson(
                    new TimestampValue
                    {
                        Value = DateTime.UtcNow.ToString("o")
                    }).Replace("{\"Value\":", "").TrimEnd('}'));
                json.AppendLine(",");
                json.AppendLine("  \"ItemCount\": " + items.Length + ",");
                json.AppendLine("  \"Items\": [");

                for (int i = 0; i < items.Length; i++)
                {
                    string itemJson = JsonUtility.ToJson(items[i]);

                    if (string.IsNullOrEmpty(itemJson) ||
                        !itemJson.Contains("\"Id\"") ||
                        !itemJson.Contains("\"ItemName\""))
                    {
                        throw new InvalidOperationException(
                            "Serialization failed for item index " + i);
                    }

                    json.Append("    ");
                    json.Append(itemJson);

                    if (i < items.Length - 1)
                        json.Append(",");

                    json.AppendLine();
                }

                json.AppendLine("  ]");
                json.AppendLine("}");

                string path = Path.Combine(
                    Application.persistentDataPath,
                    "ErenshorItemCatalog.json");

                File.WriteAllText(
                    path,
                    json.ToString(),
                    new UTF8Encoding(false));

                Exported = true;

                Debug.Log(
                    "[Erenshor Item Exporter] Exported " +
                    items.Length + " items to " + path);
            }
            catch (Exception ex)
            {
                Debug.LogError(
                    "[Erenshor Item Exporter] Export failed: " + ex);
            }
        }
    }

    [Serializable]
    public class TimestampValue
    {
        public string Value;
    }

    [Serializable]
    public class ExportedItem
    {
        public string Id;
        public string ItemName;
        public string RequiredSlot;
        public string WeaponType;
        public int ItemLevel;
        public int ItemValue;
        public bool Stackable;
        public bool Unique;
        public bool RareItem;
        public string Lore;
        public int HP;
        public int AC;
        public int Mana;
        public int WeaponDmg;
        public float WeaponDly;
        public int Str;
        public int End;
        public int Dex;
        public int Agi;
        public int Int;
        public int Wis;
        public int Cha;
        public int Res;
        public int MR;
        public int ER;
        public int PR;
        public int VR;
        public bool NoTradeNoDestroy;
        public bool PlayerCannotSell;
        public bool Relic;
    }
}
