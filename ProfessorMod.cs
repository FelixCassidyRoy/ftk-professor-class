// Professor Class mod for For The King (2018).
// Turns on the cut "Professor" class, gives it a description, gives it the
// Scholar's model for the Male and Fish skins, and gives it two skills:
//   - Discipline (already in the game)
//   - Advise (new): an ally's perfect, damaging attack has a chance to become a critical hit.
//
// Build: see build.ps1 (C# 5, targets the game's .NET 3.5 Mono runtime).

using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using GridEditor;
using HarmonyLib;

namespace ProfessorMod
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public class ProfessorPlugin : BaseUnityPlugin
    {
        public const string GUID = "ftkmods.professor";
        public const string NAME = "Professor Class";
        public const string VERSION = "1.0.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<float> AdviseChance;
        internal static ConfigEntry<bool> AdviseOnOwnAttacks;
        internal static ConfigEntry<string> AdviseAnimationFrom;

        public const string Description =
            "A staple of every town in Fahrul, the Professor is the one folk turn to when a lantern won't light, " +
            "a wound won't close or a field won't grow. Years in the lecture hall spent studying the arts of basic " +
            "and useful magic, and teaching them to anyone willing to learn, have made the Professor both " +
            "intelligent AND talented: a mind for theory and a hand for practice.";

        // Name in skill lists (matches the game's "Passive Skill: Discipline" style).
        public const string AdviseName = "Passive Skill: Advise";
        // Short text that pops up over the Professor in combat.
        public const string AdvisePopup = "Advise!";
        public const string AdviseTooltip =
            "Adds a chance to change party members' perfect attacks into critical attacks";

        void Awake()
        {
            Log = Logger;
            AdviseChance = Config.Bind("Advise", "Chance", 0.08f,
                "Chance (0 to 1) that Advise turns an ally's perfect, damaging attack into a critical hit.");
            AdviseOnOwnAttacks = Config.Bind("Advise", "TriggerOnOwnAttacks", false,
                "If true, Advise can also trigger on the Professor's own perfect attacks.");
            AdviseAnimationFrom = Config.Bind("Advise", "AnimationFrom", "Discipline",
                "Which existing skill's animation, effect and sound the Professor plays when Advise triggers. " +
                "Examples: Discipline, CalledShot, Justice, Inspire, Encourage.");

            new Harmony(GUID).PatchAll(typeof(ProfessorPlugin).Assembly);
            Log.LogInfo(NAME + " " + VERSION + " loaded.");
        }
    }

    internal static class ProfessorData
    {
        private static bool s_Applied;

        public static FTK_playerGameStart Entry
        {
            get
            {
                FTK_playerGameStartDB db = FTK_playerGameStartDB.GetDB();
                return db == null ? null : db.GetEntry(FTK_playerGameStart.ID.professor);
            }
        }

        public static bool IsProfessorSkills(CharacterSkills skills)
        {
            FTK_playerGameStart e = Entry;
            return e != null && ReferenceEquals(e.m_CharacterSkills, skills);
        }

        // Changes the class table at runtime. Safe to call more than once.
        public static void Apply()
        {
            if (s_Applied) return;
            FTK_playerGameStart e;
            try { e = Entry; }
            catch (Exception) { return; } // tables not ready yet
            if (e == null) return;

            // Turn the class on for every build type.
            e.m_Release = true;
            e.m_PublicTest = true;
            e.m_Development = true;

            // Skills: Discipline is a built-in flag. Advise is handled by the patches below.
            if (e.m_CharacterSkills == null) e.m_CharacterSkills = new CharacterSkills();
            e.m_CharacterSkills.m_Discipline = true;

            // Skins: the Professor has no Male or Fish model, so use the Scholar's.
            FTK_skinset.ID[] skins = e.m_Skinsets;
            int maleIdx = (int)FTK_playerGameStart.SkinType.Male;
            int fishIdx = (int)FTK_playerGameStart.SkinType.Fish;
            int needed = Math.Max(maleIdx, fishIdx) + 1;
            if (skins == null || skins.Length < needed)
            {
                FTK_skinset.ID[] grown = new FTK_skinset.ID[Math.Max(needed, (int)FTK_playerGameStart.SkinType.Goblin + 1)];
                for (int i = 0; i < grown.Length; i++) grown[i] = FTK_skinset.ID.None;
                if (skins != null) Array.Copy(skins, grown, skins.Length);
                skins = grown;
            }
            if (skins[maleIdx] == FTK_skinset.ID.None) skins[maleIdx] = FTK_skinset.ID.scholar_Male;
            if (skins[fishIdx] == FTK_skinset.ID.None) skins[fishIdx] = FTK_skinset.ID.scholar_Fish;
            e.m_Skinsets = skins;

            s_Applied = true;
            ProfessorPlugin.Log.LogInfo("Professor class enabled. Skinsets: " + string.Join(", ",
                Array.ConvertAll(skins, delegate(FTK_skinset.ID s) { return s.ToString(); })));
        }

        public static ModDisplayName MakeAdviseDisplay()
        {
            // "####" makes the constructor skip localization; set the fields ourselves.
            ModDisplayName d = new ModDisplayName("####", ModType.SkillOrImmunity, false);
            d.m_DisplayName = ProfessorPlugin.AdviseName;
            d.m_ToolTip = ProfessorPlugin.AdviseTooltip;
            d.m_ModType = ModType.SkillOrImmunity;
            return d;
        }
    }

    // ---------- Turn the class on once the tables are loaded ----------

    [HarmonyPatch(typeof(TableManager), "Initialize")]
    internal static class Patch_TableManager_Initialize
    {
        static void Postfix() { ProfessorData.Apply(); }
    }

    // Backup: also apply before the class menu builds its list.
    [HarmonyPatch(typeof(uiQuickPlayerCreate), "Awake")]
    internal static class Patch_uiQuickPlayerCreate_Awake
    {
        static void Prefix() { ProfessorData.Apply(); }
    }

    // ---------- Text in the class menu ----------

    [HarmonyPatch(typeof(uiSelectCharacterInfo), "ShowCharacterInfo")]
    internal static class Patch_uiSelectCharacterInfo_ShowCharacterInfo
    {
        static void Prefix() { ProfessorData.Apply(); }

        static void Postfix(uiSelectCharacterInfo __instance, FTK_playerGameStart.ID _characterType)
        {
            if (_characterType != FTK_playerGameStart.ID.professor) return;
            if (__instance.m_ClassFlavor != null) __instance.m_ClassFlavor.text = ProfessorPlugin.Description;
            if (!s_Logged)
            {
                s_Logged = true;
                FTK_characterSkill look = AdviseLook.Get();
                if (look != null)
                    ProfessorPlugin.Log.LogInfo("Advise will borrow " + look.m_ID + ": anim " + look.m_ProcAnim +
                        ", fx " + look.m_ProcFX + ", sound " + look.m_ProcSoundID);
                ProfessorPlugin.Log.LogInfo("Class menu shows Professor. Skills: " +
                    (__instance.m_ClassAbility != null ? __instance.m_ClassAbility.text.Replace("\n", " | ") : "?"));
            }
        }

        static bool s_Logged;
    }

    // ---------- Show Advise in skill lists ----------

    // Class menu: the skill list as one string, one skill per line.
    [HarmonyPatch(typeof(CharacterSkills), "GetSkillDisplay")]
    internal static class Patch_CharacterSkills_GetSkillDisplay
    {
        static void Postfix(CharacterSkills __instance, bool _format, ref string __result)
        {
            if (!ProfessorData.IsProfessorSkills(__instance)) return;
            string line = ProfessorPlugin.AdviseName;
            if (_format)
            {
                try
                {
                    UnityEngine.Color c = VisualParams.Instance.m_ColorTints.m_CharacterModTypeColor[ModType.SkillOrImmunity];
                    line = FTKUI.GetKeyInfoRichText(c, false, line);
                }
                catch (Exception) { }
            }
            __result = string.IsNullOrEmpty(__result) ? line : __result + "\n" + line;
        }
    }

    // In-game character panel: each skill as its own entry, with a tooltip.
    [HarmonyPatch(typeof(CharacterSkills), "GetEachSkillDisplay")]
    internal static class Patch_CharacterSkills_GetEachSkillDisplay
    {
        static void Postfix(CharacterSkills __instance, List<ModDisplayName> __result)
        {
            if (__result == null || !ProfessorData.IsProfessorSkills(__instance)) return;
            __result.Add(ProfessorData.MakeAdviseDisplay());
        }
    }

    // ---------- Advise animation ----------

    internal static class AdviseLook
    {
        // The existing skill whose proc animation, effect and sound Advise borrows.
        public static FTK_characterSkill Get()
        {
            FTK_characterSkill.ID id = FTK_characterSkill.ID.Discipline;
            try { id = (FTK_characterSkill.ID)Enum.Parse(typeof(FTK_characterSkill.ID), ProfessorPlugin.AdviseAnimationFrom.Value, true); }
            catch (Exception) { }
            try { return FTK_characterSkillDB.Get(id); }
            catch (Exception) { return null; }
        }
    }

    // Runs on every player's machine when the Advise text arrives over the network:
    // play the borrowed skill's animation and effect on the Professor.
    [HarmonyPatch(typeof(CharacterDummy), "SpawnHudTextRPC")]
    internal static class Patch_CharacterDummy_SpawnHudTextRPC
    {
        static void Postfix(CharacterDummy __instance, string _txt)
        {
            if (_txt != ProfessorPlugin.AdvisePopup) return;
            try
            {
                FTK_characterSkill look = AdviseLook.Get();
                if (look == null) return;
                // Empty HUD text and sound: SpawnHudText already showed the text and played the sound.
                __instance.PlayCharacterAbilityPreAttack(look.m_ProcAnim, look.m_ProcFX, null, null);
                ProfessorPlugin.Log.LogInfo("Advise animation played on " + __instance.GameLogID +
                    " (anim " + look.m_ProcAnim + ", fx " + look.m_ProcFX + ", sound " + look.m_ProcSoundID + ")");
            }
            catch (Exception ex)
            {
                ProfessorPlugin.Log.LogError("Advise animation failed: " + ex);
            }
        }
    }

    // ---------- Advise: perfect damaging attack can become a critical hit ----------

    // CalculateAttack runs only on the attacker's own machine, after the dice are
    // known and before damage is worked out. That makes it the place to roll Advise.
    [HarmonyPatch(typeof(SlotControl), "CalculateAttack")]
    internal static class Patch_SlotControl_CalculateAttack
    {
        static void Prefix(CharacterOverworld _cow, bool _player, int _slotSuccess, int _slotAmount, FTK_proficiencyTable.ID _prof)
        {
            try
            {
                if (!_player || _cow == null) return;
                if (_slotAmount <= 0 || _slotSuccess < _slotAmount) return; // not a perfect attack

                CharacterDummy attacker = _cow.m_CurrentDummy;
                if (attacker == null || attacker.m_CriticalStrike) return; // already a critical
                if (!CanDealDamage(_prof)) return;

                CharacterDummy professor = FindAdvisingProfessor(attacker);
                if (professor == null) return;

                float roll = UnityEngine.Random.value;
                bool hit = roll < ProfessorPlugin.AdviseChance.Value;
                ProfessorPlugin.Log.LogInfo("Advise check: perfect damaging attack by " + attacker.GameLogID +
                    ", roll " + roll.ToString("0.000") + " vs " + ProfessorPlugin.AdviseChance.Value + " -> " + (hit ? "CRITICAL" : "no"));
                if (!hit) return;

                attacker.m_CriticalStrike = true;
                // Goes to every player. The patch on SpawnHudTextRPC below sees the
                // Advise text and plays the borrowed animation and effect on each machine.
                FTK_characterSkill look = AdviseLook.Get();
                professor.SpawnHudText(ProfessorPlugin.AdvisePopup, look != null ? (look.m_ProcSoundID ?? string.Empty) : string.Empty,
                    HudTextManager.HudTextID.CombatCommentary, FTK_proficiencyTable.ID.None);
                try
                {
                    EncounterSession.Instance.AddCombatEventToActiveLogEntry(
                        professor.GameLogID + " advises " + attacker.GameLogID + ": critical strike", true);
                }
                catch (Exception) { }
            }
            catch (Exception ex)
            {
                ProfessorPlugin.Log.LogError("Advise failed: " + ex);
            }
        }

        // Basic weapon attacks always deal damage. Special attacks must target an enemy
        // and not be harmless or have a zero damage multiplier.
        static bool CanDealDamage(FTK_proficiencyTable.ID prof)
        {
            if (prof == FTK_proficiencyTable.ID.None) return true;
            FTK_proficiencyTable p = FTK_proficiencyTableDB.GetDB().GetEntry(prof);
            if (p == null) return true;
            return !p.m_TargetFriendly && !p.m_Harmless && p.m_DmgMultiplier > 0f;
        }

        static CharacterDummy FindAdvisingProfessor(CharacterDummy attacker)
        {
            if (ProfessorPlugin.AdviseOnOwnAttacks.Value && IsProfessor(attacker)) return attacker;
            List<CharacterDummy> allies = EncounterSession.Instance.GetOtherCombatPlayerMembers(attacker);
            foreach (CharacterDummy d in allies)
            {
                if (IsProfessor(d)) return d;
            }
            return null;
        }

        static bool IsProfessor(CharacterDummy d)
        {
            return d != null && d.m_CharacterOverworld != null
                && d.m_CharacterOverworld.m_CharacterStats != null
                && d.m_CharacterOverworld.m_CharacterStats.m_CharacterClass == FTK_playerGameStart.ID.professor;
        }
    }
}
