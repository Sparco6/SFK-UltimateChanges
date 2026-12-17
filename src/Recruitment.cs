using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using SuperFantasyKingdom;

internal sealed class Captive
{
    public string Species;
    public int Tier,Count,Element,Raised;
    public float Health,Power;
}
internal sealed partial class Expedition
{
    public Captive Fallen;
    public string FallenKey;
    public Dictionary<string,Captive> Pens=new Dictionary<string,Captive>();
    public Dictionary<int,string> Allies=new Dictionary<int,string>();
    public Dictionary<int,int> Tactics=new Dictionary<int,int>();
    public Dictionary<int,int> Mutations=new Dictionary<int,int>();
}
internal static partial class CampaignRules
{
    sealed class CaptureMarker{internal bool Done;}
    static ConditionalWeakTable<MonsterBase,CaptureMarker> rolled=new ConditionalWeakTable<MonsterBase,CaptureMarker>();
    static void Capture(MonsterBase mob)
    {
        if(mob==null||Run==null||DaytimeManager.Instance==null||DaytimeManager.Instance.IsLoading())return;
        int tier=mob is Boss?2:mob is MiniBoss?1:0;
        CaptureMarker marker=rolled.GetValue(mob,delegate(MonsterBase m){return new CaptureMarker();});
        if(marker.Done)return;
        marker.Done=true;
        if(tier==2&&Rush&&chainRun==Run&&chainMode==Current.SequenceMode&&DaytimeManager.Instance.CurrentDay()<29&&ReferenceEquals(mob,encounterBoss)){
            if(!CreditVictory(Run,CampaignDay,sequenceIndex))return;
            UltimateChanges.Self.Session.Status=UCText.Pick("Boss defeated! Choose a reward below or at the castle.","Boss poražen! Vyber odměnu dole nebo na hradě.");
        }
        if(tier==2&&Current.Read("captureBoss")==0)return;
        if(tier==1&&Current.Read("captureMini")==0&&!Current.HasMode("Monster Kingdom"))return;
        string key=TypeKey(mob);
        if(Current.Excluded.Contains(key)||(Current.Allowed.Count>0&&!Current.Allowed.Contains(key)))return;
        if(tier==0&&Built(Tower)){
            Run.Remains=Math.Min(9999,Run.Remains+1);
            Run.FallenKey=key;Run.Fallen=SnapshotMob(mob,tier);Run.Dirty=true;
        }
        float chance=Current.Read("capture",key);
        if(chance<0)chance=Current.HasMode("Monster Kingdom")?35:0;
        if(Built(Barrack))chance=Math.Max(0,chance)+10+(BaitActive?15:0);
        if(Law(Dominion))chance+=10;
        if(chance<=0)return;
        if(waveRandom.NextDouble()*100>=EffectiveChance(chance,(int)Current.Read("rarity",key)))return;
        Captive c;
        if(!Run.Pens.TryGetValue(key,out c)){
            c=SnapshotMob(mob,tier);
            Run.Pens.Add(key,c);
        }
        c.Count=Math.Min(9999,c.Count+1);Run.Dirty=true;
        UltimateChanges.Self.Session.Status=UCText.Pick("Captured ","Zajato ")+c.Species+" × "+c.Count;
    }
    internal static float EffectiveChance(float percent,int rarity)
    {
        return Math.Min(100f,Math.Max(0f,percent)/(1+rarity));
    }
    static Captive SnapshotMob(MonsterBase mob,int tier){return new Captive{Species=mob.GetEntityIdentifier(),Tier=tier,Element=(int)mob.GetElement(),
                Health=Mathf.Max(1,mob.GetStats().maxHealth.GetBaseValue()),Power=Mathf.Max(1,mob.GetStats().damage.GetBaseValue())};}
    internal static string RaiseIssue(Expedition state,CampaignProfile rules,bool hasModel,bool cs){
        if(state==null||state.Fallen==null||String.IsNullOrEmpty(state.FallenKey)||!hasModel||state.Fallen.Tier!=0)
            return cs?"Poraz běžné monstrum":"Defeat a common monster";
        string key=state.FallenKey;
        if(rules.Excluded.Contains(key)||(rules.Allowed.Count>0&&!rules.Allowed.Contains(key)))
            return cs?"Druh není povolen":"Species excluded";
        Captive stock;
        if(state.Pens.TryGetValue(key,out stock)&&stock.Count>=9999)
            return cs?"Kasárna jsou plná":"Barracks full";
        int needed=Quantities[Tower];
        if(state.Remains<needed)return (cs?"Ostatky ":"Remains ")+state.Remains+"/"+needed;
        return null;
    }
    internal static void RaiseFallen(){
        string issue=RaiseIssue(Run,Current,Run!=null&&Model(Run.Fallen)!=null,UCText.Czech);
        if(issue!=null)throw new Exception(issue);
        ReserveRaised(Run);
    }
    static void ReserveRaised(Expedition state){
        Captive c;
        if(!state.Pens.TryGetValue(state.FallenKey,out c)){
            c=state.Fallen;state.Pens.Add(state.FallenKey,c);
        }
        c.Count++;c.Raised++;
        state.Remains-=Quantities[Tower];
        state.Fallen=null;state.FallenKey=null;state.Dirty=true;
    }
    static void MonsterFell(MonsterBase __0){Capture(__0);}
    static void BossFell(Boss __0){Capture(__0);}
    internal static MonsterBase Model(Captive c)
    {
        var catalog=AddressablesManager.Instance;
        if(catalog==null||c==null||string.IsNullOrEmpty(c.Species))return null;
        MonsterBase match=c.Tier==2?(MonsterBase)catalog.GetBoss(c.Species):catalog.GetMonster(c.Species);
        if(match!=null&&match.GetEntityIdentifier()==c.Species)return match;
        if(c.Tier==2){
            foreach(var model in catalog.GetAllBosses().Values)
                if(model!=null&&model.GetEntityIdentifier()==c.Species)return model;
        }else{
            foreach(var model in catalog.GetAllMonster().Values)
                if(model!=null&&model.GetEntityIdentifier()==c.Species)return model;
        }
        return null;
    }
    internal static Captive Companion(UnitBase u)
    {
        string key;Captive c;
        return Run!=null&&u!=null&&Run.Allies.TryGetValue(u.GetIdentifier(),out key)&&Run.Pens.TryGetValue(key,out c)?c:null;
    }
    // Keep the template's frame count and preserve the active clip across a visual refresh.
    static int SampleFrame(int i,int length,int sourceLength){
        if(length<=1||sourceLength<=1)return 0;
        return (int)(((long)i*(sourceLength-1)+(length-1)/2)/(length-1));
    }
    static void ReplaceFrames(object dst,string name,Sprite[] frames,Sprite fallback)
    {
        if(frames==null||frames.Length==0)return;
        Sprite[] old=EditorSession.Get(dst,name) as Sprite[];
        if(old==null||old.Length==0)return;
        Sprite[] result=new Sprite[old.Length];
        for(int i=0;i<result.Length;i++){
            Sprite frame=frames[SampleFrame(i,result.Length,frames.Length)];
            result[i]=frame!=null?frame:(i>0?result[i-1]:fallback);
        }
        EditorSession.Field(dst.GetType(),name).SetValue(dst,result);
        if(ReferenceEquals(old,EditorSession.Get(dst,"m_Sprites")))
            EditorSession.Field(dst.GetType(),"m_Sprites").SetValue(dst,result);
    }
    static Sprite[] Appearance(MonsterBase model,int stage)
    {
        if(model==null)return null;
        object source=model.GetAnimator();
        Sprite[] frames=stage>0?EditorSession.Get(source,"walkEvolve") as Sprite[]:null;
        if(frames==null||frames.Length==0)frames=EditorSession.Get(source,"walk") as Sprite[];
        if(frames==null||frames.Length==0)frames=EditorSession.Get(source,"intro") as Sprite[];
        if(frames!=null&&frames.Length>0&&frames[0]!=null)return frames;
        var icon=model.GetIcon();if(icon!=null)return new[]{icon};
        var renderer=model.GetSpriteRenderer();
        return renderer==null||renderer.sprite==null?null:new[]{renderer.sprite};
    }
    internal static Sprite Portrait(Captive c,int stage)
    {
        if(c==null)return null;
        var sprites=Appearance(Model(c),stage);
        return sprites==null?null:sprites[0];
    }
    static int StrikePhase(int i,int length){
        if(length<=2)return 2;
        int peak=length/2;
        return i<=peak?SampleFrame(i,peak+1,3):2+SampleFrame(i-peak,length-peak,3);
    }
    static int StrikeFrame(int phase,int count){
        return SampleFrame(phase<=2?phase:4-phase,3,count);
    }
    internal static DamageElement CompanionElement(int raw){
        return raw>0&&raw<=9?(DamageElement)raw:DamageElement.Earth;
    }
    static void Dress(UnitBase u)
    {
        Captive c=Companion(u);if(c==null)return;
        try{
            u.SetElement(CompanionElement(c.Element));
            EnsureAllyStats(u);
            MonsterBase model=Model(c);if(model==null)return;
            DressVisual(u,model,Mutation(u));
        }catch(Exception e){
            UltimateChanges.Self.Report("Could not restore companion "+c.Species+": "+e.Message);
        }
    }
    static SpriteRenderer AllyRenderer(UnitBase u){
        var anim=u.GetUnitAnimator();
        var body=anim==null?null:EditorSession.Get(anim,"m_SpriteRenderer") as SpriteRenderer;
        return body!=null?body:u.GetSpriteRenderer();
    }
    static void DressVisual(UnitBase u,MonsterBase model,int stage){
        object anim=u.GetUnitAnimator(),source=model.GetAnimator();
        Sprite[] move=Appearance(model,stage);
        if(move==null||move.Length==0||move[0]==null)return;
        var renderer=AllyRenderer(u);
        if(renderer==null)return;
        var skin=new AllySkin{unit=u,body=renderer,portrait=move[0],stage=stage,species=model.GetEntityIdentifier()};
        skin.frames.Add(move[0]);
        skins[u.GetInstanceID()]=skin;
        renderer.sprite=move[0];
        if(anim==null)return;
        var attack=EditorSession.Get(source,"attack") as Sprite[];
        var special=EditorSession.Get(source,"intro") as Sprite[];
        bool own=attack!=null&&attack.Length>0&&attack[0]!=null;
        if(!own){
            var clip=EditorSession.Get(anim,"attack") as Sprite[];
            attack=new Sprite[clip==null?5:Math.Max(1,clip.Length)];
            for(int i=0;i<attack.Length;i++)attack[i]=move[StrikeFrame(StrikePhase(i,attack.Length),move.Length)];
        }
        ReplaceFrames(anim,"idle",new[]{move[0]},move[0]);
        ReplaceFrames(anim,"walk",move,move[0]);
        ReplaceFrames(anim,"beforeAttack",new[]{move[0],attack[0]},move[0]);
        ReplaceFrames(anim,"attack",attack,move[0]);
        ReplaceFrames(anim,"afterAttack",new[]{attack[attack.Length-1],move[0]},move[0]);
        ReplaceFrames(anim,"special",special!=null&&special.Length>0?special:attack,move[0]);
        foreach(string name in new[]{"hit","death"}){
            var frames=stage>0?EditorSession.Get(source,name+"Evolve") as Sprite[]:null;
            if(frames==null||frames.Length==0)frames=EditorSession.Get(source,name) as Sprite[];
            ReplaceFrames(anim,name,frames==null||frames.Length==0?move:frames,move[0]);
        }
        var active=EditorSession.Get(anim,"m_Sprites") as Sprite[];
        int next=(int)(EditorSession.Get(anim,"m_Index")??0);
        foreach(string name in new[]{"idle","walk","beforeAttack","attack","afterAttack","special","hit","death"}){
            var clip=EditorSession.Get(anim,name) as Sprite[];
            if(clip!=null)foreach(var sprite in clip)if(sprite!=null)skin.frames.Add(sprite);
        }
        var current=active!=null&&active.Length>0?active[Math.Max(0,Math.Min(next-1,active.Length-1))]:null;
        renderer.sprite=current!=null&&skin.frames.Contains(current)?current:skin.portrait;
    }
    sealed class AllySkin {
        internal UnitBase unit;
        internal SpriteRenderer body;
        internal Sprite portrait;
        internal int stage;
        internal string species;
        internal readonly HashSet<Sprite> frames=new HashSet<Sprite>();
    }
    static readonly Dictionary<int,AllySkin> skins=new Dictionary<int,AllySkin>();
    static readonly List<int> expiredSkins=new List<int>();
    internal static void KeepAllySkins(){
        if(skins.Count==0)return;
        expiredSkins.Clear();
        foreach(var pair in skins){
            var skin=pair.Value;
            if(skin.unit==null||skin.body==null||skin.portrait==null){expiredSkins.Add(pair.Key);continue;}
            TavernLook look;
            if(!tavernLooks.TryGetValue(skin.unit,out look)){
                var c=Companion(skin.unit);
                if(c==null||c.Species!=skin.species||Mutation(skin.unit)!=skin.stage){expiredSkins.Add(pair.Key);continue;}
            }else if(look.Name!=skin.species){expiredSkins.Add(pair.Key);continue;}
            if(!skin.body.gameObject.activeInHierarchy||skin.unit.IsDead())continue;
            var current=skin.body.sprite;
            if(current==null||!skin.frames.Contains(current))skin.body.sprite=skin.portrait;
            var alternate=skin.unit.GetSpriteRenderer();
            if(alternate!=null&&alternate!=skin.body&&alternate.enabled&&alternate.sprite!=null&&!skin.frames.Contains(alternate.sprite))
                alternate.sprite=skin.body.sprite;
        }
        foreach(int id in expiredSkins)skins.Remove(id);
    }
    static void CheckAllySkins(){
        if(Run==null||Run.Allies.Count==0)return;
        foreach(var u in UnitManager.Instance.GetAllUnits()){
            if(u==null)continue;
            var c=Companion(u);
            if(c==null)continue;
            AllySkin skin;
            int stage=Mutation(u);
            if(skins.TryGetValue(u.GetInstanceID(),out skin)&&skin.unit==u&&skin.species==c.Species&&skin.stage==stage&&skin.body==AllyRenderer(u))continue;
            var model=Model(c);
            if(model!=null)DressVisual(u,model,stage);
        }
    }
    static void RestoreParty()
    {
        if(Run==null||UnitManager.Instance==null||Run.Allies.Count==0)return;
        foreach(var u in UnitManager.Instance.GetAllUnits())if(u!=null)Dress(u);
    }
    static void AfterUpgrade(){RestoreParty();}
    internal static int Mutation(UnitBase u)
    {
        int n;return Run!=null&&u!=null&&Run.Mutations.TryGetValue(u.GetIdentifier(),out n)?n:0;
    }
    internal static int HirePrice(string key){return Run.Pens[key].Raised>0?0:(int)Current.Read("hireCost",key)*(1+Run.Pens[key].Tier*2)*(1+(int)Current.Read("rarity",key));}
    static bool HireMatches(Expedition original,Expedition now,string key,Captive captive,int count,int raised,int quoted,int current){
        Captive stock;
        return now!=null&&original==now&&count>0&&quoted>=0&&quoted==current&&
            now.Pens.TryGetValue(key,out stock)&&stock!=null&&stock==captive&&stock.Count==count&&stock.Raised==raised;
    }
    internal static Action HireOrder(string key,Unit template){
        var run=Run;
        Captive stock;
        if(run==null||!run.Pens.TryGetValue(key,out stock)||stock.Count<1||template==null)return null;
        int count=stock.Count,raised=stock.Raised,price=HirePrice(key);
        return delegate{
            if(Run!=run||!Run.Pens.ContainsKey(key)||!HireMatches(run,Run,key,stock,count,raised,price,HirePrice(key)))
                throw new Exception(UCText.Pick("Refresh the offer.","Obnov nabídku."));
            Recruit(key,template);
        };
    }
    internal static void Recruit(string key,Unit template)
    {
        Captive c;
        if(Run==null||!Run.Pens.TryGetValue(key,out c)||c.Count<=0||Model(c)==null||template==null)
            throw new Exception(UCText.Pick("Recruit unavailable.","Nábor není dostupný."));
        UnitManager manager=UnitManager.Instance;
        if(manager==null||DaytimeManager.Instance.IsNight()||!manager.CanAddUnit(template,false,false))
            throw new Exception(UCText.Pick("Recruit in daylight with a free slot and an unused unit type.","Nábor vyžaduje den, volné místo a nepoužitý typ jednotky."));
        int price=HirePrice(key);Spend(price);
        UnitBase u=null;
        try{
            u=manager.SpawnUnit(template.GetEntityIdentifier());
            if(u==null)throw new Exception(UCText.Pick("No free formation slot.","Chybí volné místo."));
        }finally{if(u==null)Credit(price);}
        WithVitals(delegate{
            Run.Allies[u.GetIdentifier()]=key;
            if(c.Raised>0)c.Raised--;
            c.Count--;
            Run.Dirty=true;
        },u);
        Dress(u);
    }
    static void EnsureAllyStats(UnitBase u){
        var stats=u.GetStats();
        if(stats==null||stats.maxHealth==null||stats.damage==null)return;
        Binding hp,attack;
        if(!bindings.TryGetValue(stats.maxHealth,out hp)||hp.Owner!=u||hp.Kind!="hp"||
           !bindings.TryGetValue(stats.damage,out attack)||attack.Owner!=u||attack.Kind!="damage")
            WithVitals(delegate{Register(u);},u);
    }
    internal static string AllyVitals(UnitBase u,bool cs){
        var h=u.GetHealth();
        float max=h.GetMaxHealth();
        return (max<0?"Mana ":"HP ")+Math.Abs(h.GetHitpoints()).ToString("0.#")+"/"+Math.Abs(max).ToString("0.#")+
            (cs?"  Útok ":"  ATK ")+u.GetStats().damage.Value.ToString("0.#");
    }
    internal const int EvolutionPercent=15;
    static bool ApplyEvolution(Expedition state,int id,int expected,bool catalyst){
        string key;Captive c;int current;
        if(state==null||!state.Allies.TryGetValue(id,out key)||!state.Pens.TryGetValue(key,out c))return false;
        state.Mutations.TryGetValue(id,out current);
        if(current!=expected||current>=10||(catalyst?state.Catalysts:c.Count)<1)return false;
        state.Mutations[id]=current+1;
        if(catalyst)state.Catalysts--;
        else{c.Count--;c.Raised=Math.Min(c.Raised,c.Count);}
        state.Dirty=true;
        return true;
    }
    internal static Action EvolutionOrder(UnitBase u,bool catalyst){
        var run=Run;
        Captive c=Companion(u);
        if(c==null||u.IsDead()||DaytimeManager.Instance==null||DaytimeManager.Instance.IsNight())return null;
        int id=u.GetIdentifier(),stage=Mutation(u);
        if(stage>=10||(catalyst?run.Catalysts:c.Count)<1)return null;
        return delegate{
            RequireTown();
            if(u==null||run!=Run||Companion(u)!=c||u.GetIdentifier()!=id||Mutation(u)!=stage||
                UnitManager.Instance==null||Array.IndexOf(UnitManager.Instance.GetAllUnits(),u)<0||u.IsDead())
                throw new Exception(UCText.Pick("Reopen evolution.","Znovu otevři evoluci."));
            EnsureAllyStats(u);
            Spend(0);
            WithVitals(delegate{
                if(!ApplyEvolution(run,id,stage,catalyst))throw new Exception(UCText.Pick("Missing catalyst or duplicate.","Chybí katalyzátor nebo duplikát."));
            },u,true);
            Dress(u);
        };
    }
    static Expedition tavernState;
    sealed class TavernLook {public string Name;public Sprite Icon;}
    static readonly ConditionalWeakTable<UnitBase,TavernLook> tavernLooks=new ConditionalWeakTable<UnitBase,TavernLook>();
    static void ReadTavern(SuperFantasyKingdom.Tavern.TavernSaveManager __instance){
        tavernState=null;
        try{
            var data=__instance.GetGameData();
            if(data==null||string.IsNullOrEmpty(data.runID))return;
            SyncSlot();
            tavernState=LoadSlotRun(BepInEx.Paths.ConfigPath,data.runID,SlotNumber,false);
        }catch(Exception e){UltimateChanges.Self.Report("Tavern load: "+e.Message);}
    }
    static void TavernAppearance(int __0,UnitBase __1){
        if(__1==null)return;
        tavernLooks.Remove(__1);
        if(tavernState==null||tavernState.OwnerSlot!=SlotNumber)return;
        try{
            string key;Captive c;int stage;
            if(!tavernState.Allies.TryGetValue(__0,out key)||!tavernState.Pens.TryGetValue(key,out c))return;
            tavernState.Mutations.TryGetValue(__0,out stage);
            var model=Model(c);

            tavernLooks.Add(__1,new TavernLook{Name=c.Species,Icon=Portrait(c,stage)});
            if(model!=null)DressVisual(__1,model,stage);

        }catch(Exception e){UltimateChanges.Self.Report("Tavern appearance: "+e);}
    }
    static void AllyIdle(UnitBase __instance,ref Sprite[] __result){
        AllySkin skin;
        if(!skins.TryGetValue(__instance.GetInstanceID(),out skin)||skin.unit!=__instance||skin.portrait==null)return;
        if(__result!=null&&__result.Length>0&&skin.frames.Contains(__result[0]))return;
        int n=__result==null?1:Math.Max(1,__result.Length);
        __result=new Sprite[n];
        for(int i=0;i<n;i++)__result[i]=skin.portrait;
    }
    static void AllyIcon(Entity __instance,ref Sprite __result){
        var u=__instance as UnitBase;
        if(u==null)return;
        TavernLook look;
        if(tavernLooks.TryGetValue(u,out look)&&look.Icon!=null){__result=look.Icon;return;}
        var companion=Companion(u);
        if(companion!=null){
            var portrait=Portrait(companion,Mutation(u));
            if(portrait!=null)__result=portrait;
        }
    }
    static void AllyName(Entity __instance,ref string __result)
    {
        var u=__instance as UnitBase;TavernLook look;
        if(u!=null&&tavernLooks.TryGetValue(u,out look)){__result=look.Name;return;}
        var c=Companion(u);if(c!=null)__result=c.Species+" · "+__result;
    }
    static void AllyStats(UnitBase u,string kind,ref float value)
    {
        var c=Companion(u);if(c==null)return;
        if(kind=="damage"||kind=="armor"||(kind=="hp"&&value!=0))
            value=CompanionValue(c,kind,value,Mutation(u));
    }
    internal static float CompanionValue(Captive c,string kind,float basis,int stage){
        if(kind=="armor")return basis+c.Tier*2;
        float bonus=1+EvolutionPercent*stage/100f;
        if(kind=="damage")return (basis+(float)Math.Sqrt(c.Power))*bonus;
        if(kind=="hp")return (basis<0?-1:1)*(Math.Abs(basis)+(float)Math.Sqrt(c.Health)*2)*bonus;
        return basis;
    }
}

public partial class UltimateChangesCanvas
{
    bool kennels;
    int speciesIndex,styleIndex,allyIndex;
    string lastBarracksTarget;
    void MonsterPortrait(Transform p,Captive species,int stage,int x,int y)
    {
        Sprite art=CampaignRules.Portrait(species,stage);
        if(art==null)return;
        var icon=Obj("Recruit portrait",p,x,y,44,44).AddComponent<UnityEngine.UI.Image>();
        icon.sprite=art;icon.preserveAspect=true;icon.raycastTarget=false;
    }
    void Barracks(Transform p)
    {
        Btn(p,L("Rules","Pravidla"),1000,57,195,40,delegate{kennels=false;OpenBench();});
        var run=CampaignRules.Run;
        if(!Session.InGame||run==null||AddressablesManager.Instance==null){
            Label(p,L("Load a kingdom first.","Nejdříve načti království."),274,158,940,55,18,Gold);return;
        }
        var keys=new List<string>(run.Pens.Keys);
        if(target!=null&&!keys.Contains(target))keys.Add(target);
        foreach(string id in CampaignRules.MonsterTypes)if(!keys.Contains(id))keys.Add(id);
        foreach(string id in CampaignRules.Current.Allowed)if(!keys.Contains(id))keys.Add(id);
        foreach(string id in CampaignRules.Current.Excluded)if(!keys.Contains(id))keys.Add(id);
        keys.Sort(StringComparer.Ordinal);
        if(target!=null&&lastBarracksTarget!=target)speciesIndex=keys.IndexOf(target);
        lastBarracksTarget=target;
        Label(p,L("CAPTURED SPECIES   /   WAVE FILTER","ZAJATÉ DRUHY   /   FILTR VLN"),274,118,948,30,14,Accent);
        if(keys.Count==0){
            Label(p,L("Encounter monsters first. Set a capture chance or choose Monster Kingdom.","Nejdříve potkej monstra. Nastav šanci zajetí nebo zvol Monster Kingdom."),274,163,954,58,17,White);return;
        }
        speciesIndex=Mathf.Clamp(speciesIndex,0,keys.Count-1);
        string key=keys[speciesIndex];Captive c;run.Pens.TryGetValue(key,out c);
        Btn(p,"<",274,164,45,46,delegate{speciesIndex=(speciesIndex+keys.Count-1)%keys.Count;OpenBench();});
        Btn(p,">",1200,164,45,46,delegate{speciesIndex=(speciesIndex+1)%keys.Count;OpenBench();});
        MonsterPortrait(p,c,0,338,165);
        Label(p,key.Substring(key.IndexOf('/')+1)+"   × "+(c==null?0:c.Count)+"      "+(speciesIndex+1)+" / "+keys.Count,396,164,790,46,20,White);
        var profile=CampaignRules.Current;
        for(int i=0;i<3;i++){
            int choice=i;
            bool selected=i==1?profile.Allowed.Contains(key):i==2?profile.Excluded.Contains(key):!profile.Allowed.Contains(key)&&!profile.Excluded.Contains(key);
            Btn(p,new[]{L("Default","Původní"),L("Allow list","Povolit"),L("Exclude","Vyloučit")}[i],274+i*325,230,314,44,delegate{RuleAction(delegate{
                var next=CampaignRules.Copy();next.Allowed.Remove(key);next.Excluded.Remove(key);
                if(choice==1)next.Allowed.Add(key);if(choice==2)next.Excluded.Add(key);
                CampaignRules.Commit(next);OpenBench();
            });},selected?Chosen:RowColor);
        }
        Label(p,L("When the allow list has entries, only listed species qualify.","Pokud je seznam povolených druhů neprázdný, platí pouze vybrané druhy."),274,281,962,36,15,Muted);
        Label(p,L("RECRUIT   /   CHOOSE A UNIT AS THE COMBAT TEMPLATE","NÁBOR   /   VÝBĚR BOJOVÉHO VZORU"),274,347,950,34,14,Accent);
        var available=new List<Unit>();
        foreach(var pair in AddressablesManager.Instance.GetAllUnits()){
            Unit unit=pair.Value;
            if(unit!=null&&!unit.IsHero()&&unit.GetEntityIdentifier()==pair.Key&&UnitManager.Instance.CanAddUnit(unit,false,false))available.Add(unit);
        }
        available.Sort(delegate(Unit a,Unit b){return string.CompareOrdinal(a.GetEntityIdentifier(),b.GetEntityIdentifier());});
        if(available.Count>0){
            styleIndex=Mathf.Clamp(styleIndex,0,available.Count-1);Unit style=available[styleIndex];
            Btn(p,"<",274,394,45,44,delegate{styleIndex=(styleIndex+available.Count-1)%available.Count;OpenBench();});
            Label(p,style.GetEntityIdentifier()+"  /  "+style.GetAttackType(),343,394,480,44,17,White);
            Btn(p,">",837,394,45,44,delegate{styleIndex=(styleIndex+1)%available.Count;OpenBench();});
            int price=c==null?0:CampaignRules.HirePrice(key);
            var order=CampaignRules.HireOrder(key,style);
            Btn(p,L("Hire","Najmout")+" · "+price+L(" coins"," mincí"),900,394,346,44,delegate{RuleAction(delegate{order();OpenBench();});}).interactable=order!=null&&CampaignRules.Model(c)!=null&&!DaytimeManager.Instance.IsNight()&&ResourceManager.Instance.GetCoins()>=price;
        }else Label(p,L("No available unit template or free slot.","Chybí vhodná jednotka nebo volné místo."),274,394,958,44,17,Gold);
        Label(p,L("The recruit inherits attacks, equipment and XP from the template. The monster adds its appearance, element and stat bonuses.","Vzor poskytuje útoky, vybavení a XP. Monstrum přidá vzhled, element a bonusy statistik."),274,455,950,64,16,Muted);
        int rarity=(int)CampaignRules.Current.Read("rarity",key);
        string quality=(UCText.Czech?new[]{"Běžný","Vzácný","Epický","Legendární"}:new[]{"Common","Rare","Epic","Legendary"})[rarity];
        Label(p,quality+L("   •   Chance ÷ ","   •   Šance ÷ ")+(rarity+1)+L("   •   Cost × ","   •   Cena × ")+(rarity+1),274,519,950,33,15,Accent);
        Label(p,L("COMPANIONS   /   EVOLVE WITH A CATALYST OR DUPLICATE","SPOJENCI   /   EVOLUCE ZA KATALYZÁTOR NEBO DALŠÍ ÚLOVEK"),274,560,942,36,14,Accent);
        var allies=Session.Units.FindAll(delegate(UnitBase u){return CampaignRules.Companion(u)!=null;});
        if(allies.Count==0){Label(p,L("No recruited monsters yet.","Zatím žádná naverbovaná monstra."),274,617,942,42,16,Muted);return;}
        allyIndex=Mathf.Clamp(allyIndex,0,allies.Count-1);var ally=allies[allyIndex];
        Btn(p,"<",274,617,45,44,delegate{allyIndex=(allyIndex+allies.Count-1)%allies.Count;OpenBench();});
        MonsterPortrait(p,CampaignRules.Companion(ally),CampaignRules.Mutation(ally),338,617);
        Label(p,CampaignRules.Companion(ally).Species+"  #"+ally.GetIdentifier()+"   •   "+CampaignRules.Mutation(ally)+" / 10",396,617,432,44,17,White);
        Btn(p,">",837,617,45,44,delegate{allyIndex=(allyIndex+1)%allies.Count;OpenBench();});
        int stage=CampaignRules.Mutation(ally);
        var captive=CampaignRules.Companion(ally);
        string reason=stage>=10?L("Maximum tier","Nejvyšší stupeň"):ally.IsDead()?L("Revive this ally first.","Nejdřív oživ spojence."):
            DaytimeManager.Instance.IsNight()?L("Daylight only","Pouze ve dne"):L("Health and damage","Životy a útok")+"   +"+(stage*CampaignRules.EvolutionPercent)+"%  →  +"+((stage+1)*CampaignRules.EvolutionPercent)+"%";
        Label(p,reason,274,675,960,38,16,Accent);
        for(int i=0;i<2;i++){
            bool useCatalyst=i==0;
            var evolve=CampaignRules.EvolutionOrder(ally,useCatalyst);
            string caption=useCatalyst?L("Use catalyst","Použít katalyzátor"):L("Use duplicate","Použít duplikát");
            int stock=useCatalyst?run.Catalysts:captive.Count;
            Btn(p,caption+"   ("+stock+")",274+i*490,722,475,48,delegate{RuleAction(delegate{evolve();OpenBench();});}).interactable=evolve!=null;
        }
    }
}
