using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using Newtonsoft.Json;
using BepInEx;
using UnityEngine;
using SuperFantasyKingdom;

internal sealed class Veteran
{
    public string RuneItem;
    public int RuneSlot,Rune;
    public int Ranks, Experience, Rhythm, Blue;
    public string Path="";
}
internal sealed partial class Expedition
{
    public string Run;
    public int OwnerSlot;
    public Dictionary<int,Veteran> Veterans=new Dictionary<int,Veteran>();
    [JsonIgnore] internal bool Dirty;
}
internal static partial class CampaignRules
{
    internal static Expedition Run;
    static string RunFile(string folder,string id,int slot)
    {
        using(var sha=SHA256.Create()){
            string hash=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(id))).Replace("-","");
            if(slot<0||slot>5||string.IsNullOrEmpty(id))throw new ArgumentException("Invalid expedition identity");
            return Path.Combine(folder,"UC4-run-"+hash+(slot==0?"":".slot"+slot)+".json");
        }
    }
    static Expedition LoadSlotRun(string folder,string id,int slot,bool create){
        if(slot<1||slot>5)throw new InvalidDataException("No selected game profile");
        string path=RunFile(folder,id,slot);
        bool legacy=!File.Exists(path)&&!File.Exists(path+".bak");
        if(legacy)path=RunFile(folder,id,0);
        if(!File.Exists(path)&&!File.Exists(path+".bak"))
            return create?new Expedition{Run=id,OwnerSlot=slot}:null;
        bool recovered=false;
        var state=RecoverRecord<Expedition>(path,delegate(string file){
            recovered=file!=path;
            var record=ReadExpedition(file,id);
            if(record.OwnerSlot!=(legacy?0:slot))throw new InvalidDataException("Expedition profile mismatch");
            return record;
        });
        state.OwnerSlot=slot;
        // Never modify an older shared record. Fork it on the next native save.
        state.Dirty=legacy||recovered;
        return state;
    }
    static void SaveSlotRun(string folder,Expedition state,string id,int slot){
        if(state==null||slot<1||slot>5||state.OwnerSlot!=slot)throw new InvalidDataException("Expedition profile changed");
        WriteExpedition(RunFile(folder,id,slot),state,id);
    }
    static void BeginLoad(){restoringRush=false;ClearSequence();Run=null;loadedRun=false;}
    static bool loadedRun;
    static void FinishLoad(GameDataManager __instance)
    {
        if(!loadedRun)LoadRun(__instance);
        loadedRun=false;
        RestoreParty();
    }
    static void LoadRun(GameDataManager __instance)
    {
        Run=null;
        loadedRun=true;
        string id=__instance.GetRunID();
        if(string.IsNullOrEmpty(id))return;
        try{
            SyncSlot();
            Run=LoadSlotRun(Paths.ConfigPath,id,SlotNumber,true);
            restoringRush=Run.RushSaveDay>0&&Current.HasMode("Boss Rush");
        }catch(Exception e){UltimateChanges.Self.Report("Expedition unavailable: "+e.Message);}
    }
    static Expedition RecoverExpedition(string path,string id){
        return RecoverRecord<Expedition>(path,delegate(string file){return ReadExpedition(file,id);});
    }
    const int MaxRunBytes=4194304;
    static Expedition ReadExpedition(string path,string id)
    {
        if(new FileInfo(path).Length>MaxRunBytes)throw new InvalidDataException("Expedition exceeds 4 MB");
        var state=JsonConvert.DeserializeObject<Expedition>(File.ReadAllText(path),Settings);
        ValidateRun(state,id);
        return state;
    }
    static void WriteExpedition(string path,Expedition state,string id)
    {
        ValidateRun(state,id);
        byte[] bytes=new UTF8Encoding(false).GetBytes(JsonConvert.SerializeObject(state,Formatting.Indented,Settings));
        if(bytes.Length>MaxRunBytes)throw new InvalidDataException("Expedition exceeds 4 MB");
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllBytes(tmp,bytes);
            PublishRecord(tmp,path,delegate(string file){
                if(ReadExpedition(file,id).OwnerSlot!=state.OwnerSlot)throw new InvalidDataException("Expedition profile mismatch");
            });
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    static void ValidateCreature(string key,Captive c){

            if(c==null||key!="entity/"+c.Species||c.Power<0||c.Health<0||!Enum.IsDefined(typeof(DamageElement),c.Element))
                throw new InvalidDataException("Invalid companion identity or attributes");
            if(String.IsNullOrWhiteSpace(c.Species)||c.Tier<0||c.Tier>2||c.Count<0||c.Count>9999||
               c.Raised<0||c.Raised>c.Count||float.IsInfinity(c.Health)||float.IsNaN(c.Health)||float.IsInfinity(c.Power)||float.IsNaN(c.Power))
                throw new InvalidDataException("Invalid captive");
        }
    static void ValidateRun(Expedition state,string id)
    {
        if(state!=null){
            if(state.Picks!=null&&state.Picks.Length==6)Array.Resize(ref state.Picks,8);
            if(state.BossPicks!=null&&state.BossPicks.Length==6)Array.Resize(ref state.BossPicks,8);
        }
        if(state==null||string.IsNullOrEmpty(id)||state.Run!=id||state.OwnerSlot<0||state.OwnerSlot>5||state.Veterans==null||state.Picks==null||
           state.Picks.Length!=8||state.BossPicks==null||state.BossPicks.Length!=8||state.BossClaims<0||
           state.LastVictoryDay<0||state.LastVictorySlot<0||state.LastVictorySlot>10||state.LastRushBoss< -1||state.LastRushBoss>3||state.LastRushDay<0||state.LastRushSlot<0||state.LastRushSlot>10||
           state.BossClaims>state.BossWins||state.ExtraWeeks<0||state.ExtraWeeks>1000000||state.Districts==null||
           state.Paid==null||state.Pens==null||state.Allies==null||state.Mutations==null)
            throw new InvalidDataException("Invalid or mismatched expedition");
        if(state.RushSaveDay<0||state.RushSaveSlot<0||state.RushSaveSlot>10||state.RushSaveLeft<0||state.RushSaveLeft>10-state.RushSaveSlot||
           float.IsNaN(state.RushSaveWait)||state.RushSaveWait>60||(state.RushSaveWait<0&&state.RushSaveWait!=-1))
            throw new InvalidDataException("Invalid boss checkpoint");
        if(state.InkOld!=null&&state.InkOld.Length!=3)throw new InvalidDataException("Invalid scribe history");
        if(!ValidGrand(state)||!ValidLaws(state)||!ValidCourt(state)||state.CastleStorageTier<0||state.CastleStorageTier>2||state.Forge<0||state.Forge>10||state.Research<0||state.Research>10||state.Remains<0||state.Remains>9999||
           state.Elixir<0||state.Elixir>3||state.ElixirDay<0||state.TrainingDay<0||state.BaitDay<0||state.Catalysts<0)
            throw new InvalidDataException("Invalid facility progress");
        foreach(var payment in state.Paid)
            if(payment.Value<0||!state.Districts.ContainsKey(payment.Key))throw new InvalidDataException("Invalid annex payment");
        long claims=0;
        for(int i=0;i<8;i++){
            if(state.Picks[i]<0||state.BossPicks[i]<0)throw new InvalidDataException("Invalid reward");
            claims+=state.BossPicks[i];
        }
        if(claims!=state.BossClaims)throw new InvalidDataException("Boss reward count mismatch");
        foreach(var v in state.Veterans.Values)
            if(v==null||v.Rune<0||v.Rune>4||v.RuneSlot<0||v.Blue<0||v.Blue>3||v.Rhythm<0||v.Rhythm>3||v.Ranks<0||v.Experience<0||v.Experience>9000)throw new InvalidDataException("Invalid veteran");
        foreach(var entry in state.Pens)ValidateCreature(entry.Key,entry.Value);
        if(state.Fallen!=null||state.FallenKey!=null){
            ValidateCreature(state.FallenKey,state.Fallen);
            if(state.Fallen.Tier!=0||state.Fallen.Count!=0||state.Fallen.Raised!=0)
                throw new InvalidDataException("Invalid tower revival candidate");
        }
        foreach(string key in state.Allies.Values)
            if(key==null||!state.Pens.ContainsKey(key))throw new InvalidDataException("Missing companion species");
        if(state.Tactics==null)throw new InvalidDataException("Missing tactics");
        foreach(var pair in state.Tactics)
            if(!state.Allies.ContainsKey(pair.Key)||pair.Value<1||pair.Value>3)throw new InvalidDataException("Invalid companion tactics");
        foreach(var allyId in state.Mutations.Keys)
            if(!state.Allies.ContainsKey(allyId))throw new InvalidDataException("Missing evolved ally");
        foreach(int tier in state.Mutations.Values)
            if(tier<0||tier>10)throw new InvalidDataException("Invalid evolution tier");
        foreach(int kind in state.Districts.Values)
            if(kind<1||kind>=Costs.Length)throw new InvalidDataException("Unknown facility");
    }
    static void SaveRun(GameDataManager __instance)
    {
        if(Run==null||Run.Run!=__instance.GetRunID())return;
        try{
            SaveRush();
            if(!Run.Dirty)return;
            SaveSlotRun(Paths.ConfigPath,Run,__instance.GetRunID(),SelectedSlot()+1);
            Run.Dirty=false;
        }catch(Exception e){
            UltimateChanges.Self.Session.Status=UCText.Pick("Mod progress could not be saved.","Postup modu se nepodařilo uložit.");
            UltimateChanges.Self.Report("Expedition save failed: "+e.Message);
        }
    }
    internal static Veteran Record(UnitBase u,bool create=false)
    {
        if(Run==null||u==null)return null;
        int id=u.GetIdentifier();Veteran v;
        if(!Run.Veterans.TryGetValue(id,out v)&&create){Run.Veterans[id]=v=new Veteran();Run.Dirty=true;}
        return v;
    }
    internal static int RankLimit(UnitBase u)
    {
        int n=(int)Current.Read("rankLimit",TypeKey(u));
        return n==0&&Current.HasMode("Evolution Mode")?-1:n;
    }
    internal static int TrainingPrice(UnitBase u)
    {
        Veteran v=Record(u);
        return Scaled(10+5*Math.Min(100000,v==null?0:v.Ranks),Current.Read("upgradeCost",TypeKey(u)));
    }
    static int MasteryCapacity(int cap,int native){
        return Math.Min(9000,Math.Max(0,cap-native)*100);
    }
    static int EarnMastery(int stored,int award,int capacity){
        return Math.Max(stored,(int)Math.Min(capacity,(long)stored+award));
    }
    internal static string MasteryText(int stored,int cap,int native,bool cs){
        int capacity=MasteryCapacity(cap,native);
        string text=capacity==0?(cs?"Mistrovství vypnuto":"Mastery disabled"):
            (cs?"ZK mistrovství ":"Mastery XP ")+Math.Min(stored,capacity)+" / "+capacity;
        if(stored>capacity)text+=(cs?" (uloženo ":" (saved ")+stored+")";
        return text;
    }
    internal static int Mastery(UnitBase u,Veteran v)
    {
        if(v==null)return 0;
        int cap=(int)Current.Read("levelCap",TypeKey(u));
        int native=Table(u).Length;
        return u.GetLevel()<native?0:Math.Min(MasteryCapacity(cap,native),v.Experience)/100;
    }
    static void MasteryGain(UnitBase __instance,int __state)
    {
        if(Run==null||__state<=0)return;
        var v=Record(__instance,true);
        int capacity=MasteryCapacity((int)Current.Read("levelCap",TypeKey(__instance)),Table(__instance).Length);
        int xp=EarnMastery(v.Experience,__state,capacity);
        if(xp==v.Experience)return;
        if(xp/100!=v.Experience/100)WithVitals(delegate{v.Experience=xp;},__instance);
        else v.Experience=xp;
        Run.Dirty=true;
    }
    internal static void Spend(int price)
    {
        if(Run==null||Run.OwnerSlot!=SelectedSlot()+1||GameDataManager.Instance==null||GameDataManager.Instance.GetRunID()!=Run.Run)
            throw new Exception(UCText.Pick("Load a kingdom first.","Nejdříve načti království."));
        if(ResourceManager.Instance==null||price<0||ResourceManager.Instance.GetCoins()<price)
            throw new Exception(UCText.Pick("Not enough coins.","Nedostatek mincí."));
        UltimateChanges.Self.Session.Backup();
        if(price>0)Credit(-price);
    }
    internal static readonly string[] RankPaths={"Guardian","Berserker","Paladin","Ranger","Sniper","Elementalist","Pyromancer","Frost Mage","Storm Mage","Assassin","Beastmaster","Engineer","Necromancer","Blood Mage","Druid","Summoner"};
    internal static readonly int[] PathGroups={0,0,0,1,1,1,2,2,2,0,1,1,2,2,2,2};
    internal static int TrainingGroup(UnitBase unit){
        var attack=unit.GetAttackType();
        return attack==UnitAttackType.Melee?0:attack==UnitAttackType.Magic?2:1;
    }
    internal static int ActiveRank(int earned,int cap){return cap<0?earned:Math.Min(cap,earned);}
    internal static string RankLabel(int earned,int cap,bool cs){
        int active=ActiveRank(earned,cap);
        string label=cap==0?(cs?"Vypnuto":"Off"):active+" / "+(cap<0?"∞":cap.ToString());
        if(active<earned)label+=(cs?" (získáno ":" (earned ")+earned+")";
        return label;
    }
    static string RankIssue(int group,string path,string locked,int rank,int cap,bool pending,bool cs){
        int index=Array.IndexOf(RankPaths,path);
        if(cap==0||rank==int.MaxValue||(cap>0&&rank>=cap))return cs?"Limit hodností":"Rank limit reached";
        if(pending)return cs?"Nejdřív vylepši jednotku":"Upgrade unit first";
        if(index<0||(rank>0?path!=locked:PathGroups[index]!=group))return cs?"Jiná specializace":"Different specialization";
        return null;
    }
    internal static string TrainingIssue(UnitBase u,string path,bool cs){
        if(u==null||UnitManager.Instance==null||Array.IndexOf(UnitManager.Instance.GetAllUnits(),u)<0)
            return cs?"Jednotka chybí":"Unit unavailable";
        if(DaytimeManager.Instance==null||DaytimeManager.Instance.IsNight())return cs?"Pouze ve dne":"Daylight only";
        if(u.IsDead())return cs?"Jednotka padla":"Unit defeated";
        if(u.IsAway()||u.IsPinned())return cs?"Jednotka je zaneprázdněná":"Unit busy";
        var normal=u as Unit;
        bool pending=normal!=null&&normal.GetUpgrade()!=null&&Current.Read("independentRanks")==0&&!Current.HasMode("Evolution Mode");
        var v=Record(u);
        return RankIssue(TrainingGroup(u),path,v==null?null:v.Path,v==null?0:v.Ranks,RankLimit(u),pending,cs);
    }
    internal static Action TrainingOrder(UnitBase u,string path){
        var run=Run;
        var v=Record(u);
        int rank=v==null?0:v.Ranks,price=TrainingPrice(u),revision=Revision;
        string key=TypeKey(u);
        return delegate{
            if(run==null||run!=Run||revision!=Revision||u==null||TypeKey(u)!=key)
                throw new Exception(UCText.Pick("Reopen training.","Znovu otevři výcvik."));
            var now=Record(u);
            if((now==null?0:now.Ranks)!=rank||TrainingPrice(u)!=price)
                throw new Exception(UCText.Pick("Refresh the offer.","Obnov nabídku."));
            string issue=TrainingIssue(u,path,UCText.Czech);
            if(issue!=null)throw new Exception(issue);
            Spend(price);
            WithVitals(delegate{var record=Record(u,true);record.Ranks++;record.Path=path;Run.Dirty=true;},u);
        };
    }
    static partial void ApplyProgress(Entity actor,string kind,ref float value)
    {
        UnitBase u=actor as UnitBase;
        if(u==null||Run==null)return;
        if(kind=="hp"&&Law(Guard))value*=1.15f;
        EquipmentBonus(u,kind,ref value);
        AllyStats(u,kind,ref value);
        Veteran v=Record(u);if(v==null)return;
        if(v.Blue>0&&u.GetRank()==3&&!u.IsHero()&&Companion(u)==null){
            int group=TrainingGroup(u);
            if(kind=="cooldown")value*=.90f;
            if(v.Blue>=2){
                if(group==0&&kind=="area")value*=1.5f;
                if(group==1&&kind=="amount")value+=1;
                if(group==2&&kind=="duration")value*=1.5f;
            }
        }
        int cap=RankLimit(u),n=ActiveRank(v.Ranks,cap);
        int levels=Mastery(u,v);
        if(kind=="damage"||kind=="hp")value*=1+.05f*levels;
        if(n==0)return;
        ApplyRank(v,n,TypeKey(u),kind,ref value);
    }
    internal static float RankChange(string path,int rank,string key,string stat){
        var candidate=new Veteran{Path=path};
        float before=1,after=1;
        if(rank>0)ApplyRank(candidate,rank,key,stat,ref before);
        ApplyRank(candidate,rank+1,key,stat,ref after);
        return (after/before-1f)*100f;
    }
    static void ApplyRank(Veteran v,int n,string key,string kind,ref float value){
        switch(v.Path){
            case "Guardian":if(kind=="hp")value*=1.4f;if(kind=="damage")value*=.8f;break;
            case "Berserker":if(kind=="hp")value*=.75f;if(kind=="damage")value*=1.3f;if(kind=="cooldown")value*=.85f;break;
            case "Paladin":if(kind=="cooldown")value*=1.15f;break;
            case "Pyromancer":if(kind=="area")value*=1.2f;if(kind=="range")value*=.85f;break;
            case "Frost Mage":if(kind=="damage")value*=.8f;break;
            case "Storm Mage":if(kind=="hits")value++;if(kind=="cooldown")value*=1.2f;break;
            case "Elementalist":if(kind=="damage")value*=.85f;break;
        }
        switch(kind){
            case "damage":value*=1+.01f*n*Current.Read("rankDamage",key);if(v.Path=="Sniper")value*=1.5f;else if(v.Path=="Ranger")value*=.72f;break;
            case "hp":value*=1+.01f*n*Current.Read("rankHealth",key);break;
            case "range":value*=1+.01f*n*Current.Read("rankRange",key);if(v.Path=="Sniper")value*=1.3f;break;
            case "cooldown":value/=1+.01f*n*Current.Read("rankSpeed",key);if(v.Path=="Ranger")value*=.8f;else if(v.Path=="Sniper")value*=1.25f;break;
            case "amount":if(v.Path=="Ranger")value+=1;break;
            case "area":if(v.Path=="Elementalist")value*=1.35f;break;
            case "duration":if(v.Path=="Elementalist")value*=1.25f;break;
        }
    }
}




internal static partial class CampaignRules
{
    static string ReportText(Expedition state,bool cs){
        var lines=new List<string>();
        long ranks=0,mutations=0,offers=0;
        int annexes=0;
        foreach(var veteran in state.Veterans.Values)ranks+=veteran.Ranks;
        foreach(var level in state.Mutations.Values)mutations+=level;
        foreach(var amount in state.Picks)offers+=amount;
        foreach(var kind in state.Districts.Values)if(IsWing(kind))annexes++;
        Action<string,string,long> add=delegate(string en,string cz,long total){
            if(total>0)lines.Add((cs?cz:en)+"  "+total);
        };
        add("Extra weeks","Týdny navíc",state.ExtraWeeks);
        if(state.BossWins>0){
            add("Boss victories","Poražení bossové",state.BossWins);
            lines.Add((cs?"Vybrané odměny  ":"Rewards claimed  ")+state.BossClaims+"/"+state.BossWins);
        }
        add("Daily bonuses","Denní bonusy",offers);
        add("Companions","Spojenci",state.Allies.Count);
        add("Mutations","Mutace",mutations);
        add("Extra ranks","Hodnosti navíc",ranks);
        add("Facilities","Budovy",state.Districts.Count-annexes);
        add("Annexes","Přístavby",annexes);
        return string.Join("\n",lines.ToArray());
    }
    static void FinalReport(SuperFantasyKingdom.UI.UIOverlayGameOver __instance){
        try{
            if(Run==null||GameDataManager.Instance==null||Run.Run!=GameDataManager.Instance.GetRunID())return;
            UltimateChanges.Self.SyncLanguage();
            string text=ReportText(Run,UCText.Czech);
            if(text.Length==0)return;
            var root=__instance.transform;
            for(int i=root.childCount-1;i>=0;i--){
                var node=root.GetChild(i).Find("Panel/Stats/Description");
                if(node==null)continue;
                var label=node.GetComponent<TMPro.TextMeshProUGUI>();
                if(label==null)continue;
                var tip=label.gameObject.AddComponent<ExpeditionTip>();
                tip.report=text;
                label.raycastTarget=true;
                string extra=label.text+"  <color=#FFDF7A>[+]</color>";
                if(label.GetPreferredValues(extra).x<=label.rectTransform.rect.width)label.text=extra;
                else label.fontStyle|=TMPro.FontStyles.Underline;
                break;
            }
        }catch(Exception e){UltimateChanges.Self.Report("Expedition summary: "+e.Message);}
    }
}
public sealed class ExpeditionTip:MonoBehaviour,UnityEngine.EventSystems.IPointerEnterHandler,UnityEngine.EventSystems.IPointerExitHandler
{
    internal string report;
    bool shown;
    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData data){
        var manager=TooltipManager.Instance;
        if(manager==null||string.IsNullOrEmpty(report))return;
        var rect=(RectTransform)transform;
        manager.SetAnchor(TooltipManager.AnchorPresets.Top);
        manager.Display(report,rect.TransformPoint(new Vector3(rect.rect.center.x,rect.rect.yMin-7,0)),true);
        shown=true;
    }
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData data){OnDisable();}
    void OnDisable(){
        if(shown&&TooltipManager.Instance!=null)TooltipManager.Instance.Hide();
        shown=false;
    }
}
