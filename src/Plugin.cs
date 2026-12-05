
using System;
using System.IO;
using System.Linq;
using System.Text;
using HarmonyLib;
using Lunaris;
using UnityEngine;

namespace ErenshorDataExporter
{
    internal static class PluginIdentity
    {
        public const string Guid = "com.github.Jhenox.erenshordataexporter";
        public const string Version = "0.4.0";
    }

    [LunarisPlugin(
        "Erenshor Data Exporter",
        PluginIdentity.Version,
        "Jhenox",
        "Exports Erenshor items, spells, skills, and ascensions to JSON")]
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
                    "Erenshor Data Exporter loaded. Version " +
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
                        Relic = item.Relic,
                         Classes = ExportHelpers.ClassNames(item.Classes),
                         Shield = item.Shield,
                         TeachSpellId = ExportHelpers.Id(item.TeachSpell),
                         ItemEffectOnClickId = ExportHelpers.Id(item.ItemEffectOnClick),
                         MustBeEquippedToClick = item.MustBeEquippedToClick,
                         WeaponProcOnHitId = ExportHelpers.Id(item.WeaponProcOnHit),
                         WeaponProcChance = item.WeaponProcChance,
                         ItemSkillUseId = ExportHelpers.Id(item.ItemSkillUse),
                         TeachSkillId = ExportHelpers.Id(item.TeachSkill),
                         SpellCastTime = item.SpellCastTime,
                         AuraId = ExportHelpers.Id(item.Aura),
                         WornEffectId = ExportHelpers.Id(item.WornEffect),
                         IsWand = item.IsWand,
                         WandEffectId = ExportHelpers.Id(item.WandEffect),
                         WandProcChance = item.WandProcChance,
                         IsBow = item.IsBow,
                         BowEffectId = ExportHelpers.Id(item.BowEffect),
                         BowProcChance = item.BowProcChance,
                         Disposable = item.Disposable,
                         SimPlayersCantGet = item.SimPlayersCantGet,
                         Instrument = item.Instrument,
                         HarmonyMod = item.HarmonyMod,
                         DissonanceMod = item.DissonanceMod,
                         WandRange = item.WandRange,
                         BowRange = item.BowRange,
                         StrScaling = item.StrScaling,
                         EndScaling = item.EndScaling,
                         DexScaling = item.DexScaling,
                         AgiScaling = item.AgiScaling,
                         IntScaling = item.IntScaling,
                         WisScaling = item.WisScaling,
                         ChaScaling = item.ChaScaling,
                         ResistScaling = item.ResistScaling,
                         MitigationScaling = item.MitigationScaling,
                         StatWeight = item.StatWeight.ToString()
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
                json.AppendLine("  \"ExporterVersion\": \"" + PluginIdentity.Version + "\",");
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
                    "[Erenshor Data Exporter] Exported " +
                    items.Length + " items to " + path);
            }
            catch (Exception ex)
            {
                Debug.LogError(
                    "[Erenshor Data Exporter] Export failed: " + ex);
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
        public string[] Classes;
        public bool Shield;
        public string TeachSpellId;
        public string ItemEffectOnClickId;
        public bool MustBeEquippedToClick;
        public string WeaponProcOnHitId;
        public float WeaponProcChance;
        public string ItemSkillUseId;
        public string TeachSkillId;
        public float SpellCastTime;
        public string AuraId;
        public string WornEffectId;
        public bool IsWand;
        public string WandEffectId;
        public float WandProcChance;
        public bool IsBow;
        public string BowEffectId;
        public float BowProcChance;
        public bool Disposable;
        public bool SimPlayersCantGet;
        public bool Instrument;
        public float HarmonyMod;
        public float DissonanceMod;
        public int WandRange;
        public int BowRange;
        public float StrScaling;
        public float EndScaling;
        public float DexScaling;
        public float AgiScaling;
        public float IntScaling;
        public float WisScaling;
        public float ChaScaling;
        public float ResistScaling;
        public float MitigationScaling;
        public string StatWeight;
    }

    internal static class ExportHelpers
    {
        public static string Id(BaseScriptableObject value) { return value == null ? null : value.Id; }
        public static string[] ClassNames(System.Collections.Generic.List<Class> classes)
        {
            return classes == null ? new string[0] : classes.Where(c => c != null)
                .Select(c => string.IsNullOrEmpty(c.DisplayName) ? c.ClassName : c.DisplayName).ToArray();
        }
        public static void WriteCatalog<T>(string filename, string propertyName, T[] records)
        {
            var json = new StringBuilder();
            json.AppendLine("{");
            json.AppendLine("  \"SchemaVersion\": 1,");
            json.AppendLine("  \"ExporterVersion\": \"" + PluginIdentity.Version + "\",");
            json.Append("  \"ExportedAtUtc\": ");
            json.Append(JsonUtility.ToJson(new TimestampValue { Value = DateTime.UtcNow.ToString("o") })
                .Replace("{\"Value\":", "").TrimEnd('}'));
            json.AppendLine(",");
            json.AppendLine("  \"Count\": " + records.Length + ",");
            json.AppendLine("  \"" + propertyName + "\": [");
            for (int i = 0; i < records.Length; i++)
            {
                string record = JsonUtility.ToJson(records[i]);
                if (string.IsNullOrEmpty(record) || !record.Contains("\"Id\""))
                    throw new InvalidOperationException("Failed serializing record " + i);
                json.Append("    ").Append(record);
                if (i < records.Length - 1) json.Append(',');
                json.AppendLine();
            }
            json.AppendLine("  ]");
            json.AppendLine("}");
            string path = Path.Combine(Application.persistentDataPath, filename);
            File.WriteAllText(path, json.ToString(), new UTF8Encoding(false));
            Debug.Log("[Erenshor Data Exporter] Exported " + records.Length + " records to " + path);
        }
    }
    [Serializable]
    public class ExportedSpell
    {
        public string Id;
        public string[] UsedBy;
        public string Type;
        public string Line;
        public int RequiredLevel;
        public string SpellName;
        public int SpellChargeFXIndex;
        public int SpellResolveFXIndex;
        public float SpellChargeTime;
        public int SpellDurationInTicks;
        public bool UnstableDuration;
        public string StatusEffectMessageOnPlayer;
        public string StatusEffectMessageOnNPC;
        public string SpellDesc;
        public bool InstantEffect;
        public int ManaCost;
        public int Aggro;
        public int TargetDamage;
        public int TargetHealing;
        public int CasterHealing;
        public float Cooldown;
        public int ShieldingAmt;
        public int HP;
        public int AC;
        public int Mana;
        public int PercentManaRestoration;
        public float LevelScaledManaRestoration;
        public float MovementSpeed;
        public int Str;
        public int Dex;
        public int End;
        public int Agi;
        public int Wis;
        public int Int;
        public int Cha;
        public int MR;
        public int ER;
        public int PR;
        public int VR;
        public int DamageShield;
        public float Haste;
        public float percentLifesteal;
        public int AtkRollModifier;
        public int BleedDamagePercent;
        public bool RootTarget;
        public bool StunTarget;
        public bool CharmTarget;
        public bool FearTarget;
        public bool Lifetap;
        public bool InflictOnSelf;
        public bool GroupEffect;
        public float ResistModifier;
        public float SpellRange;
        public bool SelfOnly;
        public int MaxLevelTarget;
        public string StatusEffectToApply;
        public bool ApplyToCaster;
        public bool NoResonate;
        public float ShakeDur;
        public float ShakeAmp;
        public bool SimUsable;
        public bool HardcodedUseCase;
        public bool CanHitPlayers;
        public bool BreakOnDamage;
        public bool CrowdControlSpell;
        public bool JoltSpell;
        public bool TauntSpell;
        public bool ReapAndRenew;
        public int ResonateChance;
        public float XPBonus;
        public bool AutomateAttack;
        public bool WornEffect;
        public bool BreakOnAnyAction;
        public string AddProc;
        public int AddProcChance;
        public string SpecialDescriptor;
        public bool ForHardEncounters;
        public bool GrantInvisibility;
        public bool CannotInterrupt;
        public bool SimsNeedHelpToLearn;
        public string ShapeshiftForm;
        public int ArmorPenPercent;
        public bool BardSong;
        public float HarmonicMult;
        public float DissonanceMult;
        public int PhysicalWeaponDmgMod;
        public int StaffDmgMod;
        public int BowDmgMod;
        public float CDR;
        public bool BardAura;
        public int BardAuraConversion;
        public int BardAuraMinimum;
        public int IncreaseHasteCap;
        public float ChannelingFocus;
        public float AmplifyDamage;
    }

    internal static class SpellExport
    {
        public static ExportedSpell Convert(Spell source)
        {
            return new ExportedSpell
            {
                Id = source.Id,
                UsedBy = ExportHelpers.ClassNames(source.UsedBy),
                Type = source.Type.ToString(),
                Line = source.Line.ToString(),
                RequiredLevel = source.RequiredLevel,
                SpellName = source.SpellName,
                SpellChargeFXIndex = source.SpellChargeFXIndex,
                SpellResolveFXIndex = source.SpellResolveFXIndex,
                SpellChargeTime = source.SpellChargeTime,
                SpellDurationInTicks = source.SpellDurationInTicks,
                UnstableDuration = source.UnstableDuration,
                StatusEffectMessageOnPlayer = source.StatusEffectMessageOnPlayer,
                StatusEffectMessageOnNPC = source.StatusEffectMessageOnNPC,
                SpellDesc = source.SpellDesc,
                InstantEffect = source.InstantEffect,
                ManaCost = source.ManaCost,
                Aggro = source.Aggro,
                TargetDamage = source.TargetDamage,
                TargetHealing = source.TargetHealing,
                CasterHealing = source.CasterHealing,
                Cooldown = source.Cooldown,
                ShieldingAmt = source.ShieldingAmt,
                HP = source.HP,
                AC = source.AC,
                Mana = source.Mana,
                PercentManaRestoration = source.PercentManaRestoration,
                LevelScaledManaRestoration = source.LevelScaledManaRestoration,
                MovementSpeed = source.MovementSpeed,
                Str = source.Str,
                Dex = source.Dex,
                End = source.End,
                Agi = source.Agi,
                Wis = source.Wis,
                Int = source.Int,
                Cha = source.Cha,
                MR = source.MR,
                ER = source.ER,
                PR = source.PR,
                VR = source.VR,
                DamageShield = source.DamageShield,
                Haste = source.Haste,
                percentLifesteal = source.percentLifesteal,
                AtkRollModifier = source.AtkRollModifier,
                BleedDamagePercent = source.BleedDamagePercent,
                RootTarget = source.RootTarget,
                StunTarget = source.StunTarget,
                CharmTarget = source.CharmTarget,
                FearTarget = source.FearTarget,
                Lifetap = source.Lifetap,
                InflictOnSelf = source.InflictOnSelf,
                GroupEffect = source.GroupEffect,
                ResistModifier = source.ResistModifier,
                SpellRange = source.SpellRange,
                SelfOnly = source.SelfOnly,
                MaxLevelTarget = source.MaxLevelTarget,
                StatusEffectToApply = ExportHelpers.Id(source.StatusEffectToApply),
                ApplyToCaster = source.ApplyToCaster,
                NoResonate = source.NoResonate,
                ShakeDur = source.ShakeDur,
                ShakeAmp = source.ShakeAmp,
                SimUsable = source.SimUsable,
                HardcodedUseCase = source.HardcodedUseCase,
                CanHitPlayers = source.CanHitPlayers,
                BreakOnDamage = source.BreakOnDamage,
                CrowdControlSpell = source.CrowdControlSpell,
                JoltSpell = source.JoltSpell,
                TauntSpell = source.TauntSpell,
                ReapAndRenew = source.ReapAndRenew,
                ResonateChance = source.ResonateChance,
                XPBonus = source.XPBonus,
                AutomateAttack = source.AutomateAttack,
                WornEffect = source.WornEffect,
                BreakOnAnyAction = source.BreakOnAnyAction,
                AddProc = ExportHelpers.Id(source.AddProc),
                AddProcChance = source.AddProcChance,
                SpecialDescriptor = source.SpecialDescriptor,
                ForHardEncounters = source.ForHardEncounters,
                GrantInvisibility = source.GrantInvisibility,
                CannotInterrupt = source.CannotInterrupt,
                SimsNeedHelpToLearn = source.SimsNeedHelpToLearn,
                ShapeshiftForm = source.ShapeshiftForm,
                ArmorPenPercent = source.ArmorPenPercent,
                BardSong = source.BardSong,
                HarmonicMult = source.HarmonicMult,
                DissonanceMult = source.DissonanceMult,
                PhysicalWeaponDmgMod = source.PhysicalWeaponDmgMod,
                StaffDmgMod = source.StaffDmgMod,
                BowDmgMod = source.BowDmgMod,
                CDR = source.CDR,
                BardAura = source.BardAura,
                BardAuraConversion = source.BardAuraConversion,
                BardAuraMinimum = source.BardAuraMinimum,
                IncreaseHasteCap = source.IncreaseHasteCap,
                ChannelingFocus = source.ChannelingFocus,
                AmplifyDamage = source.AmplifyDamage
            };
        }
    }

    [HarmonyPatch(typeof(SpellDB), "Start")]
    internal static class SpellDatabaseStartPatch
    {
        private static bool exported;
        [HarmonyPostfix]
        private static void Postfix(SpellDB __instance)
        {
            if (exported || __instance == null || __instance.SpellDatabase == null) return;
            try
            {
                var records = __instance.SpellDatabase.Where(x => x != null && !string.IsNullOrEmpty(x.Id))
                    .OrderBy(x => x.Id).Select(x => SpellExport.Convert(x)).ToArray();
                if (records.Length == 0) throw new InvalidOperationException("No Spell definitions found");
                ExportHelpers.WriteCatalog("ErenshorSpellCatalog.json", "Spells", records);
                exported = true;
            }
            catch (Exception ex) { Debug.LogError("[Erenshor Data Exporter] Spell export failed: " + ex); }
        }
    }

    [Serializable]
    public class ExportedSkill
    {
        public string Id;
        public string SkillName;
        public string SkillAnimName;
        public float Cooldown;
        public string SkillDesc;
        public int DuelistRequiredLevel;
        public int PaladinRequiredLevel;
        public int ArcanistRequiredLevel;
        public int DruidRequiredLevel;
        public int StormcallerRequiredLevel;
        public int ReaverRequiredLevel;
        public int BardRequiredLevel;
        public bool Interrupt;
        public string TypeOfSkill;
        public string StanceToUse;
        public string EffectToApply;
        public bool AffectPlayer;
        public bool AffectTarget;
        public string PlayerUses;
        public string NPCUses;
        public float SkillRange;
        public int SkillPower;
        public float PercentDmg;
        public bool RequireBehind;
        public bool Require2H;
        public bool RequireDW;
        public bool RequireBow;
        public bool RequireShield;
        public bool ScaleOffWeapon;
        public bool ProcShield;
        public bool GuaranteeProc;
        public bool SimPlayersAutolearn;
        public bool AutomateAttack;
        public bool AESkill;
        public bool ProcWeap;
        public string CastOnTarget;
        public bool SkillCanCrit;
        public bool BardSong;
        public bool Hum;
        public string DmgType;
    }

    internal static class SkillExport
    {
        public static ExportedSkill Convert(Skill source)
        {
            return new ExportedSkill
            {
                Id = source.Id,
                SkillName = source.SkillName,
                SkillAnimName = source.SkillAnimName,
                Cooldown = source.Cooldown,
                SkillDesc = source.SkillDesc,
                DuelistRequiredLevel = source.DuelistRequiredLevel,
                PaladinRequiredLevel = source.PaladinRequiredLevel,
                ArcanistRequiredLevel = source.ArcanistRequiredLevel,
                DruidRequiredLevel = source.DruidRequiredLevel,
                StormcallerRequiredLevel = source.StormcallerRequiredLevel,
                ReaverRequiredLevel = source.ReaverRequiredLevel,
                BardRequiredLevel = source.BardRequiredLevel,
                Interrupt = source.Interrupt,
                TypeOfSkill = source.TypeOfSkill.ToString(),
                StanceToUse = source.StanceToUse == null ? null : source.StanceToUse.name,
                EffectToApply = ExportHelpers.Id(source.EffectToApply),
                AffectPlayer = source.AffectPlayer,
                AffectTarget = source.AffectTarget,
                PlayerUses = source.PlayerUses,
                NPCUses = source.NPCUses,
                SkillRange = source.SkillRange,
                SkillPower = source.SkillPower,
                PercentDmg = source.PercentDmg,
                RequireBehind = source.RequireBehind,
                Require2H = source.Require2H,
                RequireDW = source.RequireDW,
                RequireBow = source.RequireBow,
                RequireShield = source.RequireShield,
                ScaleOffWeapon = source.ScaleOffWeapon,
                ProcShield = source.ProcShield,
                GuaranteeProc = source.GuaranteeProc,
                SimPlayersAutolearn = source.SimPlayersAutolearn,
                AutomateAttack = source.AutomateAttack,
                AESkill = source.AESkill,
                ProcWeap = source.ProcWeap,
                CastOnTarget = ExportHelpers.Id(source.CastOnTarget),
                SkillCanCrit = source.SkillCanCrit,
                BardSong = source.BardSong,
                Hum = source.Hum,
                DmgType = source.DmgType.ToString()
            };
        }
    }

    [Serializable]
    public class ExportedAscension
    {
        public string Id;
        public string SkillName;
        public string SkillDesc;
        public int MaxRank;
        public int SimPlayerWeight;
        public int PaladinOverride;
        public string UsedBy;
        public float IncreaseHP;
        public float IncreaseDEF;
        public float IncreaseMana;
        public float MR;
        public float PR;
        public float ER;
        public float VR;
        public float IncreaseDodge;
        public float IncreaseCombatRoll;
        public float DecreaseAggroGen;
        public float ChanceForExtraAttack;
        public float ChanceForDoubleBackstab;
        public float ChanceToCritBackstab;
        public float ResistModIncrease;
        public float DecreaseSpellAggroGen;
        public float TripleResonateChance;
        public float CooldownReduction;
        public float IntelligenceScaling;
        public float TripleAttackChance;
        public float AggroGenIncrease;
        public float MitigationIncrease;
        public float AdvancedIncreaseHP;
        public float AdvancedResists;
        public float HealingIncrease;
        public float CriticalDotChance;
        public float CriticalHealingChance;
        public float VengefulHealingPercentage;
        public float SummonedBeastEnhancement;
        public float ReloadHaste;
        public float LightningProcChance;
        public float NoCDPenaltyChance;
        public float KillshotChance;
        public float TripleAttackChanceReav;
        public float HumSongIncrease;
        public float OffensiveVolume;
        public float HarmonicVolume;
        public float Shredding;
        public float PowerfulResonance;
    }

    internal static class AscensionExport
    {
        public static ExportedAscension Convert(Ascension source)
        {
            return new ExportedAscension
            {
                Id = source.Id,
                SkillName = source.SkillName,
                SkillDesc = source.SkillDesc,
                MaxRank = source.MaxRank,
                SimPlayerWeight = source.SimPlayerWeight,
                PaladinOverride = source.PaladinOverride,
                UsedBy = source.UsedBy.ToString(),
                IncreaseHP = source.IncreaseHP,
                IncreaseDEF = source.IncreaseDEF,
                IncreaseMana = source.IncreaseMana,
                MR = source.MR,
                PR = source.PR,
                ER = source.ER,
                VR = source.VR,
                IncreaseDodge = source.IncreaseDodge,
                IncreaseCombatRoll = source.IncreaseCombatRoll,
                DecreaseAggroGen = source.DecreaseAggroGen,
                ChanceForExtraAttack = source.ChanceForExtraAttack,
                ChanceForDoubleBackstab = source.ChanceForDoubleBackstab,
                ChanceToCritBackstab = source.ChanceToCritBackstab,
                ResistModIncrease = source.ResistModIncrease,
                DecreaseSpellAggroGen = source.DecreaseSpellAggroGen,
                TripleResonateChance = source.TripleResonateChance,
                CooldownReduction = source.CooldownReduction,
                IntelligenceScaling = source.IntelligenceScaling,
                TripleAttackChance = source.TripleAttackChance,
                AggroGenIncrease = source.AggroGenIncrease,
                MitigationIncrease = source.MitigationIncrease,
                AdvancedIncreaseHP = source.AdvancedIncreaseHP,
                AdvancedResists = source.AdvancedResists,
                HealingIncrease = source.HealingIncrease,
                CriticalDotChance = source.CriticalDotChance,
                CriticalHealingChance = source.CriticalHealingChance,
                VengefulHealingPercentage = source.VengefulHealingPercentage,
                SummonedBeastEnhancement = source.SummonedBeastEnhancement,
                ReloadHaste = source.ReloadHaste,
                LightningProcChance = source.LightningProcChance,
                NoCDPenaltyChance = source.NoCDPenaltyChance,
                KillshotChance = source.KillshotChance,
                TripleAttackChanceReav = source.TripleAttackChanceReav,
                HumSongIncrease = source.HumSongIncrease,
                OffensiveVolume = source.OffensiveVolume,
                HarmonicVolume = source.HarmonicVolume,
                Shredding = source.Shredding,
                PowerfulResonance = source.PowerfulResonance
            };
        }
    }

    [HarmonyPatch(typeof(SkillDB), "Start")]
    internal static class SkillAndAscensionDatabaseStartPatch
    {
        private static bool exported;
        [HarmonyPostfix]
        private static void Postfix(SkillDB __instance)
        {
            if (exported || __instance == null || __instance.SkillDatabase == null || __instance.AscensionDatabase == null) return;
            try
            {
                var skills = __instance.SkillDatabase.Where(x => x != null && !string.IsNullOrEmpty(x.Id))
                    .OrderBy(x => x.Id).Select(x => SkillExport.Convert(x)).ToArray();
                var ascensions = __instance.AscensionDatabase.Where(x => x != null && !string.IsNullOrEmpty(x.Id))
                    .OrderBy(x => x.Id).Select(x => AscensionExport.Convert(x)).ToArray();
                if (skills.Length == 0 || ascensions.Length == 0) throw new InvalidOperationException("Empty skill or ascension database");
                ExportHelpers.WriteCatalog("ErenshorSkillCatalog.json", "Skills", skills);
                ExportHelpers.WriteCatalog("ErenshorAscensionCatalog.json", "Ascensions", ascensions);
                exported = true;
            }
            catch (Exception ex) { Debug.LogError("[Erenshor Data Exporter] Skill/ascension export failed: " + ex); }
        }
    }

}
