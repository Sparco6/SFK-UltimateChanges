using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using Newtonsoft.Json;
using BepInEx;

// Profiles contain only portable gameplay settings. Save-specific entities
// and progression belong to the run, never to a shared profile.
[JsonObject(MemberSerialization.OptIn)]
internal sealed class CampaignProfile
{
    [JsonProperty(Required=Required.Always)] public int Version=4;
    [JsonProperty(Required=Required.Always)] public string Mode="Vanilla";
    [JsonProperty(Required=Required.Always)] public Dictionary<string,float> Values=new Dictionary<string,float>();
    [JsonProperty(Required=Required.Always)] public Dictionary<string,Dictionary<string,float>> Overrides=new Dictionary<string,Dictionary<string,float>>();
    [JsonProperty(Required=Required.Always)] public List<string> Allowed=new List<string>();
    [JsonProperty(Required=Required.Always)] public List<string> Excluded=new List<string>();

    [JsonProperty] public string ScoutType,ShatterType;
    [JsonProperty] public List<string> ExtraModes=new List<string>();
    internal bool HasMode(string mode){return Mode==mode||ExtraModes.Contains(mode);}
    internal string SequenceMode{get{return HasMode("Boss Rush")?"Boss Rush":"Standard";}}
    internal string LoopMode{get{return HasMode("Endless Kingdom")?"Endless Kingdom":SequenceMode;}}
    internal void ToggleMode(string mode){
        if(Array.IndexOf(CampaignRules.Modes,mode)<0)throw new ArgumentException("Unknown mode");
        if(mode=="Vanilla"){ExtraModes.Clear();Mode=mode;return;}
        if(Mode=="Vanilla"){Mode=mode;return;}
        if(mode==Mode){
            if(ExtraModes.Count==0)Mode="Vanilla";
            else{Mode=ExtraModes[0];ExtraModes.RemoveAt(0);}
        }else if(!ExtraModes.Remove(mode))ExtraModes.Add(mode);
    }
    internal float Read(string key,string target=null)
    {
        float value;
        Dictionary<string,float> group;
        if(target!=null && Overrides.TryGetValue(target,out group) && group.TryGetValue(key,out value)) return value;
        return Values.TryGetValue(key,out value)?value:CampaignRules.All[key].Normal;
    }
    internal void Set(string key,float value,string target=null)
    {
        CampaignRule rule=CampaignRules.All[key];
        rule.Check(value);
        if(target==null){if(value==rule.Normal)Values.Remove(key);else Values[key]=value;return;}
        CheckId(target);
        if(!rule.Local)throw new ArgumentException(key);
        Dictionary<string,float> group;
        if(!Overrides.TryGetValue(target,out group))Overrides[target]=group=new Dictionary<string,float>();
        group[key]=value;
    }
    internal void Reset(string key,string target=null)
    {
        if(target==null){Values.Remove(key);return;}
        Dictionary<string,float> group;
        if(Overrides.TryGetValue(target,out group)){group.Remove(key);if(group.Count==0)Overrides.Remove(target);}
    }
    static void CheckId(string id)
    {
        if(string.IsNullOrWhiteSpace(id)||id.Length>128||Regex.IsMatch(id,@"[\x00-\x1f]"))throw new InvalidDataException("Invalid entity ID");
    }
    static void CheckGroup(Dictionary<string,float> group,bool local)
    {
        if(group==null||group.Count>CampaignRules.All.Count)throw new InvalidDataException("Invalid rules");
        foreach(var pair in group){
            CampaignRule r;
            if(!CampaignRules.All.TryGetValue(pair.Key,out r)||(local&&!r.Local))throw new InvalidDataException(pair.Key);
            r.Check(pair.Value);
        }
    }
    internal void Validate()
    {
        if(Version!=4||Array.IndexOf(CampaignRules.Modes,Mode)<0||Overrides==null||Overrides.Count>2048||Allowed==null||Excluded==null||Allowed.Count+Excluded.Count>2048)
            throw new InvalidDataException("Invalid Ultimate Changes 4 profile");
        if(ExtraModes==null||ExtraModes.Count>9||(Mode=="Vanilla"&&ExtraModes.Count>0))throw new InvalidDataException("Invalid mode combination");
        var enabled=new HashSet<string>{Mode};
        foreach(string mode in ExtraModes)
            if(Array.IndexOf(CampaignRules.Modes,mode)<=0||!enabled.Add(mode))throw new InvalidDataException("Invalid extra mode");
        if(ScoutType!=null)CheckId(ScoutType);
        if(ShatterType!=null)CheckId(ShatterType);
        CheckGroup(Values,false);
        foreach(var item in Overrides){CheckId(item.Key);CheckGroup(item.Value,true);}
        var ids=new HashSet<string>();
        foreach(var list in new[]{Allowed,Excluded})foreach(string id in list){CheckId(id);if(!ids.Add(id))throw new InvalidDataException("Duplicate monster: "+id);}
    }
}

internal sealed class CampaignRule
{
    internal string Key,Group,English,Czech;
    internal float Normal,Min,Max;
    internal bool Local,Whole;
    internal string Label{get{return UCText.Pick(English,Czech);}}
    internal void Check(float n)
    {
        if(float.IsNaN(n)||float.IsInfinity(n)||n<Min||n>Max||(Whole&&Math.Truncate(n)!=n))
            throw new ArgumentOutOfRangeException(Key,Min+" - "+Max);
    }
}

internal static partial class CampaignRules
{
    internal static readonly string[] Modes={"Vanilla","Monster Kingdom","Endless Kingdom","Horde Mode","Boss Rush","Randomizer","Roguelike Draft","Hardcore","Sandbox","Evolution Mode","Survival Economy"};
    internal static readonly Dictionary<string,CampaignRule> All=new Dictionary<string,CampaignRule>();
    internal static readonly List<CampaignRule> Ordered=new List<CampaignRule>();
    internal static CampaignProfile Current=new CampaignProfile();
    internal static int Revision{get;private set;}
    static readonly JsonSerializerSettings Settings=new JsonSerializerSettings{
        TypeNameHandling=TypeNameHandling.None,MissingMemberHandling=MissingMemberHandling.Error,
        MaxDepth=8,CheckAdditionalContent=true,MetadataPropertyHandling=MetadataPropertyHandling.Ignore
    };
    static void Add(string group,string key,string en,string cs,float normal=1,float min=.1f,float max=10,bool local=false,bool whole=false)
    {
        var rule=new CampaignRule{Group=group,Key=key,English=en,Czech=cs,Normal=normal,Min=min,Max=max,Local=local,Whole=whole};
        rule.Check(normal);All.Add(key,rule);Ordered.Add(rule);
    }
    internal static string StarKey(int profile,int kingdom)
    {
        // Keep 2.1 keys for the original slot only. The game numbers slots from zero internally.
        return (profile==0?"":"Slot"+(profile+1)+"_")+"Kingdom"+kingdom;
    }
    internal static string FileFor(string name)
    {
        if(name==null||!Regex.IsMatch(name,@"\A[A-Za-z0-9_-]{1,40}\z"))throw new ArgumentException(UCText.Pick("Use 1-40 letters, digits, _ or -","Použij 1-40 písmen, číslic, _ nebo -"));
        return Path.Combine(Paths.ConfigPath,"UltimateChanges4."+name+".json");
    }
    internal static CampaignProfile Load(string name)
    {
        return ReadProfile(FileFor(name));
    }
    internal static CampaignProfile ReadProfile(string path){
        if(new FileInfo(path).Length>1048576)throw new InvalidDataException("Profile exceeds 1 MB");
        var p=JsonConvert.DeserializeObject<CampaignProfile>(File.ReadAllText(path),Settings);
        if(p==null)throw new InvalidDataException("Empty profile");
        p.Validate();return p;
    }
    internal static void Save(string name,CampaignProfile profile)
    {
        WriteProfile(FileFor(name),profile);
    }
    static bool BrokenRecord(Exception e){
        return e is InvalidDataException||e is JsonException||e is ArgumentException||e is OverflowException;
    }
    static T RecoverRecord<T>(string path,Func<string,T> read){
        if(File.Exists(path)){
            try{return read(path);}
            catch(Exception e){if(!BrokenRecord(e)||!File.Exists(path+".bak"))throw;}
        }
        var previous=read(path+".bak");
        if(reportRecovery!=null)reportRecovery("Loaded previous valid record: "+Path.GetFileName(path)+".bak");
        return previous;
    }
    static void PublishRecord(string tmp,string path,Action<string> validate){
        if(!File.Exists(path)){File.Move(tmp,path);return;}
        string backup=path+".bak";
        try{validate(path);}
        catch(Exception e){
            if(!BrokenRecord(e))throw;
            backup=path+".damaged";
            if(File.Exists(backup))backup+="."+Guid.NewGuid().ToString("N");
        }
        File.Replace(tmp,path,backup);
    }
    static void WriteProfile(string path,CampaignProfile profile){
        profile.Validate();
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        string json=JsonConvert.SerializeObject(profile,Formatting.Indented,Settings);
        if(Encoding.UTF8.GetByteCount(json)>1048576)throw new InvalidDataException("Profile exceeds 1 MB");
        try{
            File.WriteAllText(tmp,json,new UTF8Encoding(false));
            PublishRecord(tmp,path,delegate(string file){ReadProfile(file);});
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    internal static void Commit(CampaignProfile next)
    {
        if(SelectedSlot()!=activeSlot||activeSlot<0)throw new InvalidOperationException(UCText.Pick("Select a save slot first.","Nejdřív vyber profil hry."));
        WithVitals(delegate{WriteProfile(ActivePath,next);Current=next;Revision++;});
    }
    internal static CampaignProfile Copy()
    {
        return JsonConvert.DeserializeObject<CampaignProfile>(JsonConvert.SerializeObject(Current,Settings),Settings);
    }
    static int activeSlot=-2;
    static Action<string> reportRecovery;
    internal static string SlotFile(int slot){
        if(slot<0||slot>=5)throw new ArgumentOutOfRangeException("slot");
        return "UltimateChanges4.active.slot"+(slot+1)+".json";
    }
    static int SelectedSlot(){
        int slot=UnityEngine.PlayerPrefs.GetInt("Profile",0);
        return slot>=0&&slot<5?slot:-1;
    }
    internal static string ActivePath{get{return Path.Combine(Paths.ConfigPath,SlotFile(activeSlot));}}
    internal static string CheatSection(int slot,int legacy){
        if(slot<1||slot>5)return null;
        return slot==legacy?"Cheats":"CheatsSlot"+slot;
    }
    internal static int SlotNumber{get{return activeSlot+1;}}
    static CampaignProfile ReadSlot(string folder,int slot,string prefix){
        string path=Path.Combine(folder,prefix+SlotFile(slot));
        if(File.Exists(path)||File.Exists(path+".bak"))return RecoverRecord<CampaignProfile>(path,ReadProfile);
        string legacy=Path.Combine(folder,prefix+"UltimateChanges4.active.json");
        if(File.Exists(legacy)){
            for(int i=0;i<5;i++){
                string other=Path.Combine(folder,prefix+SlotFile(i));
                if(File.Exists(other)||File.Exists(other+".bak"))return new CampaignProfile();
            }
            var migrated=ReadProfile(legacy);
            WriteProfile(path,migrated);
            return migrated;
        }
        return new CampaignProfile();
    }
    internal static bool SyncSlot(){
        int slot=SelectedSlot();
        if(activeSlot==slot)return false;
        if(Run!=null&&Run.OwnerSlot!=slot+1)BeginLoad();
        if(tavernState!=null&&tavernState.OwnerSlot!=slot+1)tavernState=null;
        activeSlot=slot;
        Current=new CampaignProfile();
        Revision++;
        if(slot>=0){
            try{Current=ReadSlot(Paths.ConfigPath,slot,"");}
            catch(Exception ex){reportRecovery("Slot "+(slot+1)+" rules ignored. Vanilla settings active. "+ex.Message);}
        }
        return true;
    }
    internal static void Initialize(UltimateChanges owner){
        reportRecovery=owner.Report;
        SyncSlot();
    }
}
