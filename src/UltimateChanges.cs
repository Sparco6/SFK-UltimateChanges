using System;
using System.IO;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using SuperFantasyKingdom;
using UnityEngine;


[BepInPlugin("local.sfk.ultimatechanges", "Ultimate Changes", "2.1.0")]
public partial class UltimateChanges : BaseUnityPlugin
{
    internal static UltimateChanges Self;
    Harmony harmony;
    UltimateChangesCanvas canvasDriver;
    int canvasFrame = -1;
    bool backedUp;

    string level = "32", stars = "1000", glory = "10000", crowns = "1000";
    string status = "Nacti kralovstvi. Insert otevre/zavre menu.";
    int kingdomAtRead = -999;

    const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    public void Awake()
    {
        Self = this; UCText.Czech = string.Equals(Config.Bind<string>("Interface","Language","en","en = English, cs = Czech. Restart after changing.").Value,"cs",System.StringComparison.OrdinalIgnoreCase);
        harmony = new Harmony("local.sfk.ultimatechanges");
        harmony.Patch(typeof(RaceDataManager).GetMethod("GetStars"), postfix: new HarmonyMethod(typeof(UltimateChanges), "MapStars"));
        harmony.Patch(typeof(ResourceManager).GetMethod("GetStars"), postfix: new HarmonyMethod(typeof(UltimateChanges), "MapStars"));
        harmony.Patch(AccessTools.Method(typeof(MainManager), "LoadingUnblock"), postfix: new HarmonyMethod(typeof(UltimateChanges), "GameTick"));
        SetupEditor();
        InstallCheats();
        GameObject host = new GameObject("Ultimate Changes Canvas Host");
        UnityEngine.Object.DontDestroyOnLoad(host);
        canvasDriver = host.AddComponent<UltimateChangesCanvas>();
        Canvas.willRenderCanvases += DriveCanvas;
        Logger.LogInfo("Ultimate Changes 2.1 ready. Insert opens live dashboard. F8 is not used.");
    }
    internal int Kingdom { get { return MainManager.Instance == null ? -999 : (int)MainManager.Instance.GetSelectedKingdom(); } }
    void DriveCanvas()
    {
        if (canvasFrame == Time.frameCount) return;
        canvasFrame = Time.frameCount;
        if (canvasDriver == null)
        {
            GameObject host = new GameObject("Ultimate Changes Canvas Host");
            UnityEngine.Object.DontDestroyOnLoad(host);
            canvasDriver = host.AddComponent<UltimateChangesCanvas>();
        }
        canvasDriver.Tick();
    }
    internal int OverrideStars
    {
        get { return Kingdom == -999 ? -1 : Config.Bind<int>("MapStars", "Kingdom" + Kingdom, -1, "-1 = natural progression; 0..1000000 = override for map unlocks").Value; }
        set { Config.Bind<int>("MapStars", "Kingdom" + Kingdom, -1).Value = value; Config.Save(); }
    }
    static void MapStars(ref int __result)
    {
        GameTick();
        if (Self != null && Self.OverrideStars >= 0) __result = Self.OverrideStars;
    }
    static void GameTick() { if (Self != null) Self.DriveCanvas(); }
    // Input and UI live on a separate persistent Canvas component.
    void OnDestroy()
    {
        Canvas.willRenderCanvases -= DriveCanvas;
        
        if (harmony != null) harmony.UnpatchSelf();
        if (Self == this) Self = null;
    }
    void ReadValues()
    {
        Run(delegate {
            RequireGame();
            kingdomAtRead = Kingdom;
            level = RaceDataManager.Instance.GetKingdomLevel().ToString();
            crowns = RaceDataManager.Instance.GetCrowns().ToString();
            glory = WorldManager.Instance.GetGlory().ToString();
            stars = ResourceManager.Instance.GetStars().ToString();
            status = "Hodnoty nacteny. Zmeny uloz pres herni menu.";
        });
    }
    void RequireGame()
    {
        if (MainManager.Instance == null || RaceDataManager.Instance == null || ResourceManager.Instance == null || WorldManager.Instance == null)
            throw new Exception("Nejdrive nacti rozehrane kralovstvi.");
    }
    void Backup()
    {
        RequireGame();
        if (kingdomAtRead != Kingdom) throw new Exception("Kralovstvi se zmenilo. Klikni Nacist hodnoty.");
        if (backedUp) return;
        string dest = Path.Combine(Paths.GameRootPath, "UltimateChanges-Backups", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(dest);
        foreach (string file in Directory.GetFiles(Application.persistentDataPath, "*.data")) File.Copy(file, Path.Combine(dest, Path.GetFileName(file)));
        backedUp = true;
        Logger.LogInfo("Save backup: " + dest);
    }
    static int Number(string s, int min, int max)
    {
        int n;
        if (!int.TryParse(s, out n) || n < min || n > max) throw new Exception("Zadej cele cislo " + min + UCText.Pick(" to "," az ") + max + ".");
        return n;
    }
    void Run(Action action)
    {
        try { action(); } catch (Exception ex) { status = "Chyba: " + ex.Message; Logger.LogWarning(ex); }
    }
    int MaxLevel()
    {
        int[] limits = (int[])typeof(Helper).GetField("m_ExperienceRequiredKingdom", Flags).GetValue(null);
        // The game's overflow branch returns level 10; never enter it.
        return limits.Length;
    }
}

internal static class UCText { internal static bool Czech; internal static string Pick(string en,string cs){return Czech?cs:en;} }

