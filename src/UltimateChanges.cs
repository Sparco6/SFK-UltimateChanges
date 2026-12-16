using System;
using System.IO;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using SuperFantasyKingdom;
using UnityEngine;


[BepInPlugin("local.sfk.ultimatechanges", "Ultimate Changes", "4.0.0")]
public partial class UltimateChanges : BaseUnityPlugin
{
    internal static UltimateChanges Self;
    Harmony harmony;
    internal UltimateChangesCanvas canvasDriver;
    int canvasFrame = -1;
    bool backedUp;

    string level = "32", stars = "1000", glory = "10000", crowns = "1000";
    string status = "Nacti kralovstvi. Insert otevre/zavre menu.";
    int kingdomAtRead = -999;

    const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    BepInEx.Configuration.ConfigEntry<string> language;
    internal bool AutomaticLanguage{get{return language.Value=="auto";}}
    internal void FollowGame(){language.Value="auto";SyncLanguage();}
    internal void SyncLanguage(){
        if(!AutomaticLanguage)return;
        var locale=UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale;
        UCText.Czech=locale!=null&&locale.Identifier.Code.StartsWith("cs",System.StringComparison.OrdinalIgnoreCase);
    }
    internal void SetLanguage(bool czech){
        language.Value=czech?"cs":"en";
        UCText.Czech=czech;
    }
    public void Awake()
    {
        Self = this; language=Config.Bind<string>("Interface","Language","auto","auto = game language with English fallback, en = English, cs = Czech.");
        UCText.Czech=string.Equals(language.Value,"cs",System.StringComparison.OrdinalIgnoreCase);
        harmony = new Harmony("local.sfk.ultimatechanges");
        harmony.Patch(typeof(RaceDataManager).GetMethod("GetStars"), postfix: new HarmonyMethod(typeof(UltimateChanges), "MapStars"));
        harmony.Patch(typeof(ResourceManager).GetMethod("GetStars"), postfix: new HarmonyMethod(typeof(UltimateChanges), "MapStars"));
        harmony.Patch(AccessTools.Method(typeof(MainManager), "LoadingUnblock"), postfix: new HarmonyMethod(typeof(UltimateChanges), "GameTick"));
        CampaignRules.Initialize(this);
        SetupEditor();
        InstallCheats();
        CampaignRules.Install(harmony);
        GameObject host = new GameObject("Ultimate Changes Canvas Host");
        UnityEngine.Object.DontDestroyOnLoad(host);
        canvasDriver = host.AddComponent<UltimateChangesCanvas>();
        Canvas.willRenderCanvases += DriveCanvas;
        Logger.LogInfo("Ultimate Changes 4.0 ready. Insert opens live dashboard. F8 is not used.");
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
        get {
            if(Kingdom==-999||SettingsManager.Instance==null)return -1;
            return Config.Bind<int>("MapStars",CampaignRules.StarKey(SettingsManager.Instance.GetProfile(),Kingdom),-1,"-1 = natural progression; 0..1000000 = override for this profile and kingdom").Value;
        }
        set {
            if(Kingdom==-999||SettingsManager.Instance==null)throw new InvalidOperationException(UCText.Pick("No active profile.","Chybí aktivní profil."));
            Config.Bind<int>("MapStars",CampaignRules.StarKey(SettingsManager.Instance.GetProfile(),Kingdom),-1).Value=value;Config.Save();
        }
    }
    static void MapStars(ref int __result)
    {
        GameTick();
        int stars=Self==null?-1:Self.OverrideStars;
        if(stars>=0)__result=stars;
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
        if (!int.TryParse(s, out n) || n < min || n > max) throw new Exception("Zadej cele cislo " + min + UCText.Pick(" to "," až ") + max + ".");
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


