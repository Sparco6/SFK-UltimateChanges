using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;

public sealed class LiveEntry
{
    public string Key, Label, Section, Detail, ExperienceLock;
    public Type Type;
    public Func<object> Read;
    public Action<object> Write;
    public Func<bool> Alive;
    public Func<Action> CaptureUndo;
    public Func<bool> OverrideActive;
    public Action ClearOverride;
    public double Min = 0, Max = 1000000;
    public bool CanHold = true;
    public int Scope;
    public bool ReadOnly { get { return Write == null; } }
    public object Parse(string text)
    {
        if (Type == typeof(bool)) return text == "1" || text.Equals("true", StringComparison.OrdinalIgnoreCase);
        if (Type.IsEnum) { object v=Enum.Parse(Type,text,true); if(!Enum.IsDefined(Type,v))throw new Exception(UCText.Pick("Choose a value from the list.","Vyber hodnotu ze seznamu."));return v; }
        double n;
        if(!double.TryParse(text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out n) || double.IsNaN(n) || double.IsInfinity(n) || n<Min || n>Max)
            throw new Exception(UCText.Pick("Allowed range: ","Povoleno ") + Min + UCText.Pick(" to "," až ") + Max + ".");
        if(Type==typeof(int)) { if(n!=Math.Truncate(n))throw new Exception(UCText.Pick("Enter a whole number.","Zadej celé číslo."));return checked((int)n); }
        if(Type==typeof(float))return (float)n;
        return n;
    }
    public static string Text(object value)
    {
        if(value==null)return "—";
        if(value is bool)return (bool)value?UCText.Pick("ON","ZAP"):UCText.Pick("OFF","VYP");
        if(value is float)return ((float)value).ToString("0.###",CultureInfo.InvariantCulture);
        return Convert.ToString(value,CultureInfo.InvariantCulture);
    }
}

public sealed class EditorSession
{
    readonly UltimateChanges mod;
    sealed class UndoItem {public string Key;public Action Restore;}
    readonly Stack<UndoItem> undo=new Stack<UndoItem>();
    readonly Dictionary<string,Action> holds=new Dictionary<string,Action>();
    readonly Dictionary<string,string> holdNames=new Dictionary<string,string>();
    readonly Dictionary<Stat,float> statOverrides=new Dictionary<Stat,float>();
    string scene="";
    object profileData;
    int lastKingdom=-999;
    public int Generation {get;private set;}
    float lastHold;
    bool backedUp;
    public bool FreezeClock;
    public string Status=UCText.Pick("Ready. Choose a category on the left.","Připraveno. Výběr kategorii vlevo.");
    public UnitBase SelectedUnit;
    public BuildingCity SelectedBuilding;
    public readonly List<UnitBase> Units=new List<UnitBase>();
    public readonly List<BuildingCity> Buildings=new List<BuildingCity>();
    public int UndoCount { get{return undo.Count;} }
    public int HoldCount { get{return holds.Count+statOverrides.Count;} }
    public bool TryStatValue(Stat stat,out float value){return statOverrides.TryGetValue(stat,out value);}
    public static string[] Categories {get{return new string[] {UCText.Pick("Overview","Přehled"),UCText.Pick("Resources","Zdroje"),UCText.Pick("Time & day","Čas a den"),UCText.Pick("Units","Jednotky"),UCText.Pick("Buildings & storage","Budovy a sklady"),UCText.Pick("Combat","Boj"),UCText.Pick("Faith & happiness","Víra a nálada"),UCText.Pick("Kingdom","Království"),UCText.Pick("Profile","Trvalý postup"),UCText.Pick("City","Město"),UCText.Pick("Quests","Úkoly")};}}
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    public EditorSession(UltimateChanges owner){mod=owner;}
    public bool InGame {get{return DaytimeManager.Instance!=null && DaytimeManager.Instance.gameObject.activeInHierarchy;}}
    public string Context
    {
        get {try {return (MainManager.Instance==null?UCText.Pick("MAIN MENU","HLAVNÍ MENU"):MainManager.Instance.GetSelectedKingdom().ToString().ToUpperInvariant())+(InGame?UCText.Pick("  /  DAY ","  /  DEN ")+DaytimeManager.Instance.CurrentDay():UCText.Pick("  /  PROFILE","  /  PROFIL"));}catch{return UCText.Pick("LOADING","NAČÍTÁNÍ");}}
    }
    int editorSlot=-1;
    public void Tick()
    {
        string now=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        object currentProfile=Get(PermanentDataManager.Instance,"m_PermanentData");
        int kingdom=MainManager.Instance==null?-999:(int)MainManager.Instance.GetSelectedKingdom();
        if(editorSlot!=CampaignRules.SlotNumber||now!=scene||!object.ReferenceEquals(profileData,currentProfile)||kingdom!=lastKingdom)
        {editorSlot=CampaignRules.SlotNumber;scene=now;profileData=currentProfile;lastKingdom=kingdom;Generation++;backedUp=false;holds.Clear();holdNames.Clear();statOverrides.Clear();undo.Clear();FreezeClock=false;Units.Clear();Buildings.Clear();SelectedUnit=null;SelectedBuilding=null;}
        if(Time.unscaledTime-lastHold<.2f)return;
        lastHold=Time.unscaledTime;
        var keys=new List<string>(holds.Keys);
        foreach(string key in keys)try{holds[key]();}catch{holds.Remove(key);holdNames.Remove(key);Status=UCText.Pick("Lock released. Target unavailable.","Zamčení zrušeno: cíl už není dostupný.");}
    }
    public void Backup()
    {
        if(backedUp)return;
        string dir=Path.Combine(BepInEx.Paths.GameRootPath,"UltimateChanges-Backups");
        if(!Directory.Exists(dir))dir=BepInEx.Paths.ConfigPath;
        string archive=Path.Combine(dir,"UC4-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,6)+".zip");
        using(var file=new FileStream(archive+".tmp",FileMode.CreateNew,FileAccess.Write,FileShare.None))
        using(var zip=new System.IO.Compression.ZipArchive(file,System.IO.Compression.ZipArchiveMode.Create)){
            foreach(string path in Directory.GetFiles(Application.persistentDataPath,"*.data*"))ArchiveEntry(zip,path);
            foreach(string mask in new[]{"UC4-run-*.json","UC4-run-*.json.bak","UltimateChanges4.*.json","UltimateChanges4.*.json.bak","local.sfk.ultimatechanges.cfg"})
                foreach(string path in Directory.GetFiles(BepInEx.Paths.ConfigPath,mask))ArchiveEntry(zip,path);
        }
        File.Move(archive+".tmp",archive);
        backedUp=true;mod.Report("Editor backup: "+archive);
    }
    static void ArchiveEntry(System.IO.Compression.ZipArchive zip,string path)
    {
        using(var input=File.OpenRead(path))
        using(var output=zip.CreateEntry(Path.GetFileName(path)).Open())input.CopyTo(output);
    }
    public void Apply(LiveEntry e,object value)
    {
        if(e.ReadOnly)throw new Exception(UCText.Pick("This value is calculated automatically.","Tato hodnota se vypočítává automaticky."));
        if(e.Scope!=Generation)throw new Exception(UCText.Pick("Profile or scene changed. Refresh the list.","Profil nebo scéna se změnily. Obnov seznam."));
        if(e.Alive!=null&&!e.Alive())throw new Exception(UCText.Pick("Target unavailable. Refresh the list.","Cíl není dostupný. Obnov seznam."));
        RequireUnlockedXP(e);
        Backup();
        CommitEdit(e,value);
        mod.Report("Live edit: "+e.Key+" = "+LiveEntry.Text(value));
    }
    void RequireUnlockedXP(LiveEntry e){
        if(e.ExperienceLock!=null&&holds.ContainsKey(e.ExperienceLock))throw new Exception(UCText.Pick("Unlock experience before changing level.","Před změnou úrovně odemkni zkušenosti."));
    }
    void CommitEdit(LiveEntry e,object value){
        object before=e.Read();Action restore=e.CaptureUndo==null?(Action)delegate{e.Write(before);}:e.CaptureUndo();
        try{e.Write(value);}catch{try{restore();}catch{}throw;}
        undo.Push(new UndoItem{Key=e.Key,Restore=delegate{if(e.Alive!=null&&!e.Alive())throw new Exception(UCText.Pick("Original target unavailable.","Původní cíl už není dostupný."));restore();}});
        if(holds.ContainsKey(e.Key))SetHold(e,value);
        Status=e.Label+" → "+LiveEntry.Text(e.Read());
    }
    public void Undo()
    {
        if(undo.Count==0){Status=UCText.Pick("Nothing to undo.","Zatím není co vrátit.");return;}
        UndoItem item=undo.Pop();holds.Remove(item.Key);holdNames.Remove(item.Key);item.Restore();Status=UCText.Pick("Last change undone.","Poslední změna vrácena.");
    }
    public bool IsHeld(LiveEntry e){return e.OverrideActive!=null?e.OverrideActive():holds.ContainsKey(e.Key);}
    public void Hold(LiveEntry e,object value)
    {
        if(e.ClearOverride!=null){if(e.OverrideActive()){e.ClearOverride();Status=UCText.Pick("Default calculation restored: ","Přirozený výpočet obnoven: ")+e.Label;}else Apply(e,value);return;}
        if(holds.Remove(e.Key)){holdNames.Remove(e.Key);Status=UCText.Pick("Unlocked: ","Zamčení vypnuto: ")+e.Label;return;}
        Apply(e,value);
        SetHold(e,value);
    }
    void SetHold(LiveEntry e,object value){
        holds[e.Key]=delegate {if(e.Alive!=null&&!e.Alive())throw new Exception();e.Write(value);};holdNames[e.Key]=e.Label;
        Status=UCText.Pick("Locked: ","Zamčeno: ")+e.Label+" = "+LiveEntry.Text(value);
    }
    public void ReleaseHolds(){holds.Clear();holdNames.Clear();statOverrides.Clear();Status=UCText.Pick("All locks and temporary overrides released.","Všechna zamčení a dočasné přepisy vypnuty.");}
    public void RefreshTargets()
    {
        Units.Clear();Buildings.Clear();
        if(!InGame)return;
        if(UnitManager.Instance!=null)foreach(UnitBase u in UnitManager.Instance.GetAllUnits())if(u!=null&&!Units.Contains(u))Units.Add(u);
        foreach(BuildingCity b in UnityEngine.Object.FindObjectsOfType<BuildingCity>())if(b!=null&&b.gameObject.activeInHierarchy)Buildings.Add(b);
        Buildings.Sort(delegate(BuildingCity a,BuildingCity b){return string.Compare(a.name,b.name,StringComparison.Ordinal);});
        if(SelectedUnit==null||!Units.Contains(SelectedUnit))SelectedUnit=Units.Count>0?Units[0]:null;
        if(SelectedBuilding==null||!Buildings.Contains(SelectedBuilding))SelectedBuilding=Buildings.Count>0?Buildings[0]:null;
    }
    public static FieldInfo Field(Type type,string name)
    {
        while(type!=null){FieldInfo f=type.GetField(name,Fields|BindingFlags.DeclaredOnly);if(f!=null)return f;type=type.BaseType;}return null;
    }
    public static object Get(object obj,string name){if(obj==null)return null;FieldInfo f=Field(obj.GetType(),name);return f==null?null:f.GetValue(obj);}
    public static object Call(object obj,string name,params object[] args)
    {
        if(obj==null)throw new Exception(UCText.Pick("Target unavailable.","Cíl není dostupný."));
        foreach(MethodInfo m in obj.GetType().GetMethods(Fields))if(m.Name==name&&m.GetParameters().Length==args.Length)return m.Invoke(obj,args);
        throw new Exception(UCText.Pick("Action unavailable in this game version.","Akce v této verzi hry není dostupná."));
    }
    public static bool Alive(object target)
    {
        if(target==null)return false;
        UnityEngine.Object u=target as UnityEngine.Object;return object.ReferenceEquals(u,null)||u!=null;
    }
    static string Key(object obj,string name){UnityEngine.Object u=obj as UnityEngine.Object;return obj.GetType().FullName+":"+(object.ReferenceEquals(u,null)?obj.GetHashCode():u.GetInstanceID())+":"+name;}
    public static string Nice(string name)
    {
        name=name.StartsWith("m_")?name.Substring(2):name;
        if(UCText.Czech) switch(name.ToLowerInvariant())
        {
            case "coins":return "Mince";case "shards":return "Úlomky";case "supermetal":return "Super kov";case "orbs":return "Orby";
            case "happiness":return UCText.Pick("Happiness","Spokojenost");case "moralelevel":return "Úroveň morálky";case "faith":return UCText.Pick("Faith","Víra");case "faithlevel":return "Úroveň víry";
            case "morninglength":return "Délka rána (s)";case "daylength":return "Délka dne (s)";case "sunsetlength":return "Délka západu (s)";
            case "moonriselength":return "Délka východu měsíce (s)";case "eveninglength":return "Délka večera (s)";case "nightlength":return "Délka noci (s)";
            case "currentday":return "Aktuální den";case "waittimer":return "Zbývající čas fáze (s)";case "daytimephase":return "Fáze dne";
            case "hitpoints":return "Životy";case "shieldpoints":return "Štít";case "maxhealth":return "Maximum životů";case "maxshield":return "Maximum štítu";
            case "damage":return "Poškození";case "critchance":return "Šance na kritický zásah";case "speedmultiplier":return "Násobitel rychlosti";
            case "physicaldefense":return "Fyzická obrana";case "magicaldefense":return "Magická obrana";case "cooldownmultiplier":return "Násobitel obnovy útoku";
            case "rangemultiplier":return "Násobitel dosahu";case "areamultiplier":return "Násobitel plochy";case "durationmultiplier":return "Násobitel trvání";
            case "everythingisfree":return "Všechny náklady zdarma";case "experience":return "Zkušenosti";case "rank":return "Hodnost";
            case "wood":return "Dřevo";case "stone":return "Kámen";case "water":return "Voda";case "wheat":return "Pšenice";case "berry":return "Bobule";case "fish":return "Ryby";
        }
        if(name.Length>0) name=char.ToUpperInvariant(name[0])+name.Substring(1); return Regex.Replace(Regex.Replace(name,"([a-z0-9])([A-Z])","$1 $2"),"([A-Z])([A-Z][a-z])","$1 $2");
    }
    void Add(List<LiveEntry> list,string section,string label,object owner,Type type,Func<object> read,Action<object> write,double min,double max,string suffix,string detail)
    {
        list.Add(new LiveEntry{Key=Key(owner,suffix),Label=label,Section=section,Detail=detail,Type=type,Read=read,Write=write,Min=min,Max=max,Scope=Generation,Alive=delegate{return Alive(owner);}});
    }
    bool Derived(string name)
    {
        return Regex.IsMatch(name,"Identifier|NextUnit|NextResource|SortingOrder|Seed|IsCombat|HasCombatStarted|MonsterCount|CurrentUnits|CurrentHungry|CurrentKingdomUnits|CurrentlyInside|CurrentlyWorking|LastAdded|DaytimePhase|BrightnessLength|DarknessLength|TotalLength|IsLoading|Exist|Registered|BornDead|m_Stage|m_Level|m_FaithLevel|m_MoraleLevel",RegexOptions.IgnoreCase);
    }
    void AddFields(List<LiveEntry> list,object obj,string section,bool allowBase=false)
    {
        if(!Alive(obj))return;
        var names=new HashSet<string>();
        for(Type t=obj.GetType();t!=null&&t!=typeof(MonoBehaviour)&&t!=typeof(Behaviour)&&t!=typeof(Component)&&t!=typeof(UnityEngine.Object);t=allowBase?t.BaseType:null)
        foreach(FieldInfo field in t.GetFields(Fields|BindingFlags.DeclaredOnly))
        {
            if(field.IsStatic||field.IsLiteral||field.IsInitOnly||!names.Add(field.Name))continue;
            Type ft=field.FieldType;
            if(ft!=typeof(int)&&ft!=typeof(float)&&ft!=typeof(bool)&&!ft.IsEnum)continue;
            if(obj is UnitBase&&(field.Name=="m_Level"||field.Name=="m_Experience"))continue;
            if(field.Name=="m_Stars"||field.Name=="m_StarsPermanent"||field.Name=="crowns"||field.Name=="version")continue;
            FieldInfo f=field;bool derived=Derived(f.Name);
            double min=0,max=ft==typeof(float)?10000:1000000;
            if(f.Name.IndexOf("Multiplier",StringComparison.OrdinalIgnoreCase)>=0){min=.01;max=100;}
            if(f.Name=="m_WaitTimer"){min=0;max=36000;}
            if(f.Name.EndsWith("Length")){min=1;max=36000;}
            if(f.Name=="m_CurrentDay"){min=1;max=((DaytimeManager)obj).GetDayLimit();derived=false;}
            if(f.Name=="m_MaxUnits"){max=Get(obj,"m_Units") is Array?((Array)Get(obj,"m_Units")).Length:10;min=1;}
            if(f.Name=="m_Rank"){min=0;max=3;}
            if(f.Name=="m_MaxWorkers"||f.Name=="maxWorkers"||f.Name=="m_PossibleWorkers"){min=0;max=64;}
            string label=Nice(f.Name);
            Add(list,section,label,obj,ft,delegate{return f.GetValue(obj);},derived?(Action<object>)null:delegate(object v){SetField(obj,f,v);},min,max,f.Name,derived?UCText.Pick("Calculated or internal value. Read only.","Vypočtená nebo interní hodnota; pouze náhled."):UCText.Pick("Edits this object in the current run.","Změna platí pro tento objekt v aktuální hře."));
        }
    }
    void SetField(object obj,FieldInfo f,object value)
    {
        if(obj is ResourceManager)
        {
            var r=(ResourceManager)obj;int n=value is int?(int)value:0;
            switch(f.Name){case "m_Coins":CampaignRules.SetBalance(r,n);return;case "m_Shards":r.SetShards(n);return;case "m_SuperMetal":r.SetSuperMetal(n);return;case "m_GeologistBonus":r.SetGeologistBonus(n);return;case "m_EverythingIsFree":r.SetEverythingIsFree((bool)value);return;}
        }
        if(obj is FaithManager&&f.Name=="m_Faith"){FaithManager r=(FaithManager)obj;r.AddFaith((int)value-(int)f.GetValue(obj));return;}
        if(obj is PermanentData&&f.Name=="stars"){PermanentDataManager.Instance.SetStars((int)value);if(ResourceManager.Instance!=null)ResourceManager.Instance.SetStarsPermanent((int)value);return;}
        if(obj is HappinessManager&&f.Name=="m_Happiness"){((HappinessManager)obj).SetHappiness((int)value);return;}
        if(obj is DaytimeManager&&f.Name=="m_CurrentDay"){((DaytimeManager)obj).SetDay((int)value);return;}
        if(obj is UnitBase&&f.Name=="m_Experience"){UnitBase u=(UnitBase)obj;u.SetExperience((int)value);u.SetLevel(false);return;}
        if(obj is UnitBase&&f.Name=="m_Rank"){((UnitBase)obj).SetRank((int)value);return;}
        if(obj is UnitBase&&f.Name=="m_Hungry"){((UnitBase)obj).SetHungry((bool)value);return;}
        if(obj is UnitBase&&f.Name=="m_Drunk"){((UnitBase)obj).SetDrunk((bool)value,false);return;}
        if(obj is BuildingCity&&f.Name=="m_PossibleWorkers"){((BuildingCity)obj).SetPossibleWorkers((int)value,false);return;}
        if(obj is BuildingCity&&f.Name=="m_Usages"){((BuildingCity)obj).SetUsages((int)value,false);return;}
        f.SetValue(obj,value);
        if(obj is DaytimeManager&&f.Name.EndsWith("Length"))
        {
            float bright=(int)Get(obj,"morningLength")+(int)Get(obj,"dayLength")+(int)Get(obj,"sunsetLength"),dark=(int)Get(obj,"eveningLength")+(int)Get(obj,"nightLength");
            Field(obj.GetType(),"m_BrightnessLength").SetValue(obj,bright);Field(obj.GetType(),"m_DarknessLength").SetValue(obj,dark);Field(obj.GetType(),"m_TotalLength").SetValue(obj,bright+dark);
        }
    }
    public List<LiveEntry> Entries(int category)
    {
        var list=new List<LiveEntry>();
        if(category==7){AddKingdom(list);return list;}
        if(category==8){AddFields(list,Get(PermanentDataManager.Instance,"m_PermanentData"),UCText.Pick("Profile stats","Statistiky profilu"));return list;}
        if(!InGame)return list;
        switch(category)
        {
            case 1:AddFields(list,ResourceManager.Instance,UCText.Pick("Currencies & resources","Měny a zdroje"));AddMapStars(list);break;
            case 2:AddFields(list,DaytimeManager.Instance,UCText.Pick("Clock and phase lengths","Délky fází a čas"));break;
            case 3:AddUnit(list);break;
            case 4:AddBuilding(list);break;
            case 5:AddFields(list,CombatManager.Instance,UCText.Pick("Combat effects","Bojové efekty"));break;
            case 6:AddFields(list,FaithManager.Instance,UCText.Pick("Faith","Víra"));AddFields(list,HappinessManager.Instance,UCText.Pick("Mood","Nálada"));break;
            case 9:AddFields(list,CityManager.Instance,UCText.Pick("City","Město"));AddFields(list,UnitManager.Instance,UCText.Pick("Army","Armáda"));break;
            case 10:AddBoard(list);break;
        }
        return list;
    }
    void AddMapStars(List<LiveEntry> list)
    {
        var r=ResourceManager.Instance;if(r==null)return;
        var race=RaceDataManager.Instance;
        if(race!=null&&Get(race,"m_RaceData")!=null){
            Add(list,UCText.Pick("Currencies & resources","Měny a zdroje"),UCText.Pick("Crowns","Korunky"),race,typeof(int),
                delegate{return race.GetCrowns();},delegate(object v){race.IncreaseCrowns((int)v-race.GetCrowns());},
                0,1000000,"raceCrowns",UCText.Pick("Kingdom crowns","Korunky království"));
            list[list.Count-1].CanHold=false;
        }
        Add(list,UCText.Pick("Map unlocks","Odemknutí mapy"),UCText.Pick("Map stars","Hvězdy pro mapu"),r,typeof(int),delegate{return r.GetStars();},delegate(object v){mod.OverrideStars=(int)v;r.SetStars((int)v);},0,1000000,"mapStars",UCText.Pick("Overrides map stars for this kingdom. Earned progress is preserved.","Přepis počtu hvězd pro aktuální království; přirozený postup zůstává uložený."));
        list[list.Count-1].CanHold=false;
        list[list.Count-1].CaptureUndo=delegate{int previous=mod.OverrideStars,count=r.GetStars();return delegate{mod.OverrideStars=previous;r.SetStars(count);};};
    }
    void AddKingdom(List<LiveEntry> list)
    {
        var r=RaceDataManager.Instance;if(r==null)return;
        Add(list,UCText.Pick("Kingdom progress","Rozvoj království"),UCText.Pick("Kingdom level","Úroveň království"),r,typeof(int),delegate{return r.GetKingdomLevel();},delegate(object v){r.CheatSetKingdomLevel((int)v);},1,45,"kingdomLevel",UCText.Pick("Recalculates XP. Save using the game menu.","Nativní přepočet zkušenosti. Ulož hru přes běžnou nabídku."));
        LiveEntry level=list[list.Count-1];level.CanHold=false;
        level.CaptureUndo=delegate{
            object data=Get(r,"m_RaceData");int beforeExperience=(int)Get(r,"m_Experience"),beforeLevel=r.GetKingdomLevel(),beforeData=(int)Get(data,"experience");
            return delegate{Field(r.GetType(),"m_Experience").SetValue(r,beforeExperience);Field(r.GetType(),"m_Level").SetValue(r,beforeLevel);Field(data.GetType(),"experience").SetValue(data,beforeData);};
        };
        if(InGame){var w=WorldManager.Instance;Add(list,UCText.Pick("Map unlocks","Odemknutí mapy"),UCText.Pick("Glory","Sláva"),w,typeof(int),delegate{return w.GetGlory();},delegate(object v){w.SetGlory((int)v);},0,1000000,"glory",UCText.Pick("Required for map roads.","Požadavek pro cesty na mapě."));AddMapStars(list);}
    }
    void AddUnit(List<LiveEntry> list)
    {
        UnitBase u=SelectedUnit;if(u==null)return;
        int[] thresholds=CampaignRules.Table(u);
        string section=UCText.Pick("Unit","Jednotka");
        Action<int> setXP=delegate(int xp){u.SetExperience(xp);u.SetLevel(false);};
        Add(list,section,UCText.Pick("Level","Úroveň"),u,typeof(int),delegate{return u.GetLevel();},delegate(object value){
            int level=(int)value;
            if(level!=u.GetLevel())setXP(CampaignRules.LevelFloor(thresholds,level));
        },1,thresholds.Length,"unitLevel",UCText.Pick("Sets XP to the start of the selected level. Mastery XP is kept.","Nastaví zkušenosti na začátek zvolené úrovně. Zkušenosti mistrovství zůstanou."));
        var levelEntry=list[list.Count-1];
        levelEntry.CanHold=false;
        levelEntry.ExperienceLock=Key(u,"m_Experience");
        levelEntry.CaptureUndo=delegate{int before=u.GetExperience();return delegate{setXP(before);};};
        Add(list,section,UCText.Pick("Experience","Zkušenosti"),u,typeof(int),delegate{return u.GetExperience();},delegate(object value){setXP((int)value);},0,thresholds[thresholds.Length-1]-1,"m_Experience",UCText.Pick("Recalculates the unit level.","Přepočítá úroveň jednotky."));
        AddFields(list,u,section,true);
        object health=u.GetHealth();
        if(health!=null)
        {
            foreach(string name in new string[]{"Hitpoints","Shieldpoints","m_ShieldPercentage","m_ShieldRegenTimer","m_ManaRegenTimer"})
            {
                FieldInfo f=Field(health.GetType(),name);if(f==null)continue;string n=name;
                Add(list,UCText.Pick("Health & shield","Zdraví a štít"),Nice(name),u,typeof(float),delegate{return f.GetValue(health);},delegate(object v){
                    if(n=="Hitpoints")Call(health,"SetHitPoints",v);else if(n=="Shieldpoints")Call(health,"SetShieldPoints",v);else f.SetValue(health,v);
                },0,name=="m_ShieldPercentage"?1:1000000,"health."+name,UCText.Pick("Live values for the selected unit.","Živé hodnoty vybrané jednotky."));
            }
        }
        object stats=u.GetUnitStats();if(stats==null)return;
        for(Type t=stats.GetType();t!=null&&t!=typeof(object);t=t.BaseType)
        foreach(FieldInfo f in t.GetFields(Fields|BindingFlags.DeclaredOnly))if(f.FieldType==typeof(Stat))
        {
            Stat stat=(Stat)f.GetValue(stats);if(stat==null)continue;string name=f.Name;
            bool multiplier=name.IndexOf("Multiplier",StringComparison.OrdinalIgnoreCase)>=0;
            Add(list,UCText.Pick("Base stats","Základní statistiky"),Nice(name),u,typeof(float),delegate{return stat.GetBaseValue();},delegate(object v){stat.SetBaseValue((float)v);},multiplier?.01:0,multiplier?100:100000,"stat."+name,UCText.Pick("Base value. Equipment and bonuses remain active.","Základ statistiky; vybavení a další bonusy zůstávají aktivní."));
            Add(list,UCText.Pick("Final stats","Výsledné statistiky"),Nice(name)+UCText.Pick(" · total"," · celkem"),u,typeof(float),delegate{return stat.Value;},delegate(object v){statOverrides[stat]=(float)v;},multiplier?.01:0,multiplier?100:1000000,"statvalue."+name,UCText.Pick("Temporary override. Click LOCKED to restore normal calculation.","Dočasný přepis výsledné statistiky. DRŽÍ přepne zpět na přirozený výpočet."));
            LiveEntry result=list[list.Count-1];
            result.OverrideActive=delegate{return statOverrides.ContainsKey(stat);};result.ClearOverride=delegate{statOverrides.Remove(stat);};
            result.CaptureUndo=delegate{float before;bool had=statOverrides.TryGetValue(stat,out before);return delegate{if(had)statOverrides[stat]=before;else statOverrides.Remove(stat);};};
        }
    }
    void AddBuilding(List<LiveEntry> list)
    {
        BuildingCity b=SelectedBuilding;if(b==null)return;
        AddFields(list,b,UCText.Pick("Building","Budova"),true);
        ResourceStorage storage=b.GetStorage();if(storage==null)return;
        foreach(ResourceType type in Enum.GetValues(typeof(ResourceType)))
        {
            int index=(int)type;int[] spaces=storage.GetStorageSpaces();if(index<0||index>=spaces.Length)continue;
            ResourceType resource=type;
            Add(list,UCText.Pick("Storage capacity","Kapacita skladu"),Nice(type.ToString())+UCText.Pick(" · capacity"," · kapacita"),b,typeof(int),delegate{return storage.GetStorageSpace(resource);},delegate(object v){storage.SetStorageSpace(resource,(int)v);},0,100000,"storage.max."+index,UCText.Pick("Storage capacity for this resource in the selected building.","Kapacita pro tento typ suroviny ve vybrané budově."));
            Add(list,UCText.Pick("Stock","Zásoby ve skladu"),Nice(type.ToString())+UCText.Pick(" · stored"," · uloženo"),b,typeof(int),delegate{return storage.GetResourceQuantity(resource,false);},delegate(object v){SetStoredQuantity(b,storage,resource,(int)v);},0,1000,"storage.amount."+index,UCText.Pick("Stored stock excludes transit. Capacity limits and reservations apply.","Uložené suroviny bez dopravy. Kapacita musí stačit; rezervované dodávky zůstávají zachované."));
            list[list.Count-1].CanHold=false;
        }
    }
    void SetStoredQuantity(BuildingCity building,ResourceStorage storage,ResourceType type,int desired)
    {
        int current=storage.GetResourceQuantity(type,false),delta=desired-current;
        if(delta==0)return;
        if(delta>0)
        {
            if(desired>storage.GetStorageSpace(type))throw new Exception(UCText.Pick("Increase storage capacity first.","Nejdříve zvyš kapacitu pro tuto surovinu."));
            building.GenerateResources(type,delta,false);
        }
        else
        {
            int needed=-delta,available=0;
            var packets=new List<ResourcePacket>();
            foreach(ResourcePacket p in storage.GetAllResourcePackets())if(p.Exists()&&p.GetResourceType()==type&&!p.IsReserved()){packets.Add(p);available+=p.GetAmount();}
            if(available<needed)throw new Exception(UCText.Pick("Carriers have reserved some stock. Try again later.","Část zásob už je rezervována dopravci. Zkus změnu později."));
            foreach(ResourcePacket p in packets)
            {
                if(needed==0)break;
                int take=Math.Min(needed,p.GetAmount());
                if(take==p.GetAmount()){p.Remove();Call(storage,"RemoveResourcePacket",p.GetIdentifier());}
                else Field(p.GetType(),"m_Amount").SetValue(p,p.GetAmount()-take);
                storage.RemoveResourceWithoutPackage(type,take);needed-=take;
            }
        }
        if(ResourceManager.Instance!=null)ResourceManager.Instance.ResourceAmountChanged(type);
    }
    void AddBoard(List<LiveEntry> list)
    {
        Type type=typeof(UnitBase).Assembly.GetType("SuperFantasyKingdom.Clickable.BuildingBoard");
        if(type==null)return;UnityEngine.Object[] boards=UnityEngine.Object.FindObjectsOfType(type);if(boards.Length==0)return;object board=boards[0];
        AddFields(list,board,UCText.Pick("Quest board","Nástěnka"));
        foreach(string kind in new string[]{"Defense","Combat","City"})
        {
            object task=Call(board,"Get"+kind+"Task");if(!Alive(task))continue;
            string section=kind=="Defense"?UCText.Pick("Defense","Obrana"):kind=="Combat"?UCText.Pick("Combat quest","Bojový úkol"):UCText.Pick("City quest","Městský úkol");
            object owner=board;
            Add(list,section,UCText.Pick("Quest progress","Postup úkolů"),owner,typeof(float),delegate{return Call(task,"GetProgress");},delegate(object v){Call(task,"SetProgress",v,true);},0,1000000,kind+".progress",UCText.Pick("Updates quest progress and its indicator.","Nativní aktualizace postupu a ukazatele."));
            Add(list,section,UCText.Pick("Required","Požadováno"),owner,typeof(float),delegate{return Call(task,"GetRequiredAmount");},null,0,1000000,kind+".required",UCText.Pick("Current quest requirement.","Aktuální požadavek úkolů."));
            float[] amounts=Get(task,"amounts") as float[];
            if(amounts!=null)for(int i=0;i<amounts.Length;i++){int stage=i;Add(list,section,UCText.Pick("Stage target ","Cíl etapy ")+(i+1),owner,typeof(float),delegate{return amounts[stage];},delegate(object v){amounts[stage]=(float)v;},1,1000000,kind+".amount."+i,UCText.Pick("Requirement for this quest stage.","Požadavek konkrétní etapy aktivního úkolů."));}
        }
    }
}
