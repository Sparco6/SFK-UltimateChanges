using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;
using SuperFantasyKingdom.TitleScreen;
using SuperFantasyKingdom.UI;
using UnityEngine;

public partial class UltimateChanges
{
    internal ConfigEntry<bool>[] options;
    internal string[] OptionLabels {get{return new string[] { UCText.Pick("Ignore road Glory requirements","Cesty bez pozadavku na Glory"), UCText.Pick("Worker speed x3","Rychli delnici x3"), UCText.Pick("Resource production x10","Produkce surovin x10"), UCText.Pick("Skip intro at launch","Skip intro pri spusteni"), UCText.Pick("Evening work","Pracovat i za soumraku") };}}
    void InstallCheats()
    {
        options = new ConfigEntry<bool>[] {
            Config.Bind<bool>("Cheats", "RoadsWithoutGlory", false, "Ignore Glory threshold for roads; other requirements remain."),
            Config.Bind<bool>("Cheats", "FastWorkers", false, "Multiply worker movement speed by 3. Disable to restore normal speed."),
            Config.Bind<bool>("Cheats", "FastProduction", false, "Divide resource-building production duration by 10. Normal inputs and workers remain required."),
            Config.Bind<bool>("Interface", "SkipIntro", true, "Skip title logo waiting; retain game asset/profile initialization and welcome dialogs."),
            Config.Bind<bool>("Cheats", "EveningWork", false, "Work through sunset/mоonrise; stop at night. On boss days stop at evening. Inspired by ButternCream No Breaks (MIT).")
        };
        harmony.Patch(AccessTools.Method(typeof(Worker), "GetMoveSpeed"), postfix: new HarmonyMethod(typeof(UltimateChanges), "WorkerSpeed"));
        harmony.Patch(AccessTools.Method(typeof(BuildingResource), "GetTimer"), postfix: new HarmonyMethod(typeof(UltimateChanges), "ProductionTime"));
        foreach (string method in new string[] { "CheckIfPossible", "MaybeActive", "AfterDialogue", "OnMouseEnterArrow" })
            harmony.Patch(AccessTools.Method(typeof(UIArrowRoad), method), transpiler: new HarmonyMethod(typeof(UltimateChanges), "RoadRequirements"));
        harmony.Patch(AccessTools.Method(typeof(TitleScreenManager), "Update"), prefix: new HarmonyMethod(typeof(UltimateChanges), "SkipTitleIntro"));
        harmony.Patch(AccessTools.Method(typeof(DaytimeManager), "IsWorkTime"), postfix: new HarmonyMethod(typeof(UltimateChanges), "EveningWork"));
        Report("Installed CT-inspired toggles: road Glory, worker movement, resource production, skip intro.");
    }
    internal string OptionText(int index) { return (options[index].Value ? UCText.Pick("[ON] ","[ZAP] ") : UCText.Pick("[OFF] ","[VYP] ")) + OptionLabels[index]; }
    internal void ToggleOption(int index)
    {
        options[index].Value = !options[index].Value; Config.Save();
        status = OptionText(index) + UCText.Pick(". Settings saved.",". Nastaveni ulozeno.");
        Report(status);
    }
    static bool Option(int index) { return Self != null && Self.options != null && Self.options[index].Value; }
    static void WorkerSpeed(ref float __result) { if (Option(1) && __result > 0) __result *= 3f; }
    static void ProductionTime(ref float __result) { if (Option(2) && __result > 0) __result = Mathf.Max(.01f, __result / 10f); }
    // Adapted behavior from ButternCream/SFK-Mods, No Breaks/Patches/Patch_Work.cs.
    // Copyright (c) 2025 Scott, MIT. See ThirdParty/SFK-Mods-LICENSE.txt.
    static void EveningWork(DaytimeManager __instance,ref bool __result)
    {
        if(!Option(4)||__instance.IsLoading())return;
        DaytimeManager.DaytimePhase phase=__instance.GetDaytimePhase();
        __result=phase!=DaytimeManager.DaytimePhase.Night&&(!__instance.IsBossDay()||phase!=DaytimeManager.DaytimePhase.Evening);
    }
    static int RequiredGlory(Road road) { return Option(0) ? 0 : road.requiredGlory; }
    static IEnumerable<CodeInstruction> RoadRequirements(IEnumerable<CodeInstruction> instructions)
    {
        FieldInfo field = AccessTools.Field(typeof(Road), "requiredGlory");
        MethodInfo replacement = AccessTools.Method(typeof(UltimateChanges), "RequiredGlory");
        int replacements = 0;
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Ldfld && object.Equals(instruction.operand, field))
            { instruction.opcode = OpCodes.Call; instruction.operand = replacement; replacements++; }
            yield return instruction;
        }
        if (replacements < 1) throw new Exception("No road Glory checks found; game version may be incompatible.");
    }
    static void SkipTitleIntro(TitleScreenManager __instance)
    {
        if (!Option(3) || PlayerPrefs.GetInt("WelcomeMessage", 0) == 0) return;
        FieldInfo pressed = AccessTools.Field(typeof(TitleScreenManager), "m_ButtonPressed");
        if ((bool)pressed.GetValue(__instance)) return;
        // Same completion routine the game's title animation invokes. It waits for
        // Addressables and localization itself, and never starts a run automatically.
        pressed.SetValue(__instance, true);
        AccessTools.Field(typeof(TitleScreenManager), "m_WaitTimer").SetValue(__instance, 0f);
        AccessTools.Method(typeof(TitleScreenManager), "OnTitleFade").Invoke(__instance, null);
        if (Self != null) Self.Report("Skip intro: used native title completion; profile/asset loading retained.");
    }
}

