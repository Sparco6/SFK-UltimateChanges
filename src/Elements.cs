using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Status;

internal static partial class CampaignRules {
    sealed class Talent {
        internal float next,end,pulse;
        internal string path;
        internal SpriteRenderer body;
        internal Vector3 position;
        internal int id;
        internal void Clear(){if(body!=null)UnityEngine.Object.Destroy(body.gameObject);body=null;end=0;}
    }
    static readonly Dictionary<UnitBase,Talent> talents=new Dictionary<UnitBase,Talent>();
    static Expedition talentRun;
    static float talentPoll;
    static int talentDay;
    static bool ActiveFighter(UnitBase u){return u!=null&&!u.IsAway()&&!u.IsDead()&&u.gameObject.activeInHierarchy;}
    static string Specialty(UnitBase u){
        var v=Record(u);return v!=null&&v.Ranks>0&&RankLimit(u)!=0?v.Path:null;
    }
    static Talent TalentFor(UnitBase u,string path){
        Talent t;
        if(!talents.TryGetValue(u,out t)||t.path!=path||t.id!=u.GetIdentifier()){
            if(t!=null)t.Clear();
            talents[u]=t=new Talent{path=path,id=u.GetIdentifier()};
        }
        return t;
    }
    static float Share(float damage,float hp){return Math.Max(0,Math.Min(hp-1,damage*.25f));}
    static void Protect(UnitHealth health,ref Damage hit){
        if(!CustomRun||Run==null||Run.Veterans.Count==0||hit.isStatus||hit.isLeak||hit.damageAmount<=0||UnitManager.Instance==null||!(hit.origin is MonsterBase))return;
        var army=UnitManager.Instance.GetAllUnits();
        UnitBase victim=Array.Find(army,u=>u!=null&&u.GetHealth()==health);
        if(!ActiveFighter(victim))return;
        UnitBase guard=null;float best=9.001f;
        foreach(var u in army){
            if(u==victim||!ActiveFighter(u)||Specialty(u)!="Guardian"||u.GetHealth().GetHitpoints()<=1)continue;
            float dist=(u.transform.position-victim.transform.position).sqrMagnitude;
            if(dist<best){best=dist;guard=u;}
        }
        if(guard==null)return;
        var h=guard.GetHealth();float n=Share(hit.damageAmount,h.GetHitpoints());
        if(n>0){h.SetHitPoints(h.GetHitpoints()-n);hit.damageAmount-=n;}
    }
    static void TalentAttack(UnitBase u,MonsterBase enemy,string path,ref Damage hit,ref Reaction state){
        if(UnitManager.Instance==null||Run==null)return;
        if(Run.Allies.Count>0&&Companion(u)!=null){
            foreach(var ally in UnitManager.Instance.GetAllUnits()){
                if(ActiveFighter(ally)&&(ally.transform.position-u.transform.position).sqrMagnitude<=16&&Specialty(ally)=="Beastmaster"){
                    hit.damageAmount*=1.25f;break;
                }
            }
        }
        if(path=="Blood Mage"){
            var h=u.GetHealth();float price=h.GetMaxHealth()*.05f;
            Talent t=TalentFor(u,path);
            if(price>0&&Time.time>=t.next&&h.GetHitpoints()>price+1){
                t.next=Time.time+2;h.SetHitPoints(h.GetHitpoints()-price);hit.damageAmount*=1.6f;
            }
        }
        if(path=="Necromancer"&&!enemy.IsBoss()&&!(enemy is MiniBoss)){
            state.Corpse=enemy;state.Caster=u;state.Place=enemy.transform.position;
            var r=enemy.GetSpriteRenderer();if(r!=null)state.Ghost=r.sprite;
        }
    }
    static void Manifest(UnitBase u,Talent t,Vector3 pos,Sprite sprite,float duration,Color tint){
        t.Clear();t.position=pos;t.end=Time.time+duration;t.pulse=Time.time;
        if(sprite==null)return;
        var r=t.body=new GameObject("UC "+t.path).AddComponent<SpriteRenderer>();
        UnityEngine.Object.Destroy(r.gameObject,duration);
        var model=u.GetSpriteRenderer();
        if(model!=null){r.sortingLayerID=model.sortingLayerID;r.sortingOrder=model.sortingOrder+1;}
        r.sprite=sprite;r.color=tint;r.transform.position=pos;
        r.transform.localScale=Vector3.one*(.85f/Math.Max(.01f,sprite.bounds.size.y));
    }
    static void RaiseEcho(Reaction hit){
        if(!ActiveFighter(hit.Caster)||hit.Ghost==null||hit.Corpse!=null&&hit.Corpse.GetHealth()!=null&&hit.Corpse.GetHealth().IsAlive())return;
        var t=TalentFor(hit.Caster,"Necromancer");if(t.end>Time.time)return;
        Manifest(hit.Caster,t,hit.Place,hit.Ghost,8,new Color(.5f,1,.75f,.8f));
    }
    static void TalentTick(){
        if(Time.time<talentPoll&&Run==talentRun&&talentPoll-Time.time<=.21f)return;
        talentPoll=Time.time+.2f;
        bool play=CustomRun&&Run!=null&&DaytimeManager.Instance!=null&&!DaytimeManager.Instance.IsLoading()&&UnitManager.Instance!=null&&CombatManager.Instance!=null;
        if(!play||talentRun!=Run||talentDay!=CampaignDay){
            foreach(var v in talents.Values)v.Clear();
            talents.Clear();talentRun=Run;talentDay=play?CampaignDay:0;
        }
        if(!play)return;
        var army=UnitManager.Instance.GetAllUnits();
        foreach(var pair in talents)if(pair.Value.body!=null&&(!ActiveFighter(pair.Key)||pair.Value.end<=Time.time||Specialty(pair.Key)!=pair.Value.path||Array.IndexOf(army,pair.Key)<0))pair.Value.Clear();
        if(Run.Veterans.Count==0)return;
        var enemies=CombatManager.Instance.GetAllMonsters();
        if(enemies.Count==0)return;
        foreach(var u in army){
            if(!ActiveFighter(u))continue;
            BluePulse(u);
            string path=Specialty(u);
            if(path!="Assassin"&&path!="Druid"&&path!="Engineer"&&path!="Summoner"&&path!="Necromancer")continue;
            var t=TalentFor(u,path);float now=Time.time;
            bool blink=path=="Assassin",grove=path=="Druid",tower=path=="Engineer";
            if(t.end<=now&&now>=t.next&&path!="Necromancer"){
                var r=u.GetSpriteRenderer();
                if(grove||tower){
                    var art=UltimateChanges.Self.canvasDriver;
                    Manifest(u,t,u.transform.position+Vector3.right*.65f,art.SkillBadge(path),grove?5:8,grove?new Color(.4f,1,.5f,.9f):Color.white);
                    if(grove&&t.body!=null){
                        var ring=new GameObject("UC grove radius");ring.transform.SetParent(t.body.transform,false);
                        var circle=ring.AddComponent<LineRenderer>();
                        circle.useWorldSpace=true;circle.loop=true;circle.positionCount=32;circle.widthMultiplier=.04f;
                        circle.sharedMaterial=t.body.sharedMaterial;circle.startColor=circle.endColor=new Color(.4f,1,.5f,.65f);
                        circle.sortingLayerID=t.body.sortingLayerID;circle.sortingOrder=t.body.sortingOrder;
                        for(int i=0;i<32;i++)circle.SetPosition(i,t.position+new Vector3(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16),0)*3);
                    }
                }else Manifest(u,t,u.transform.position,r==null?null:r.sprite,blink?.4f:9,new Color(.65f,.85f,1,.8f));
                t.next=now+(blink?6:grove?10:12);
            }
            if(t.end<=now||now<t.pulse)continue;
            t.pulse=now+1;
            if(grove){
                foreach(var a in army)if(ActiveFighter(a)&&(a.transform.position-t.position).sqrMagnitude<=9){
                    var h=a.GetHealth();float max=h.GetMaxHealth();
                    if(h.GetHitpoints()<max)h.SetHitPoints(Math.Min(max,h.GetHitpoints()+.04f*max));
                }
                continue;
            }
            MonsterBase target=null;float best=float.MaxValue;
            foreach(var m in enemies){
                if(m==null||!m.GetHealth().IsAlive())continue;
                float dist=(m.transform.position-t.position).sqrMagnitude;
                if(tower&&dist>36)continue;
                float score=blink?m.GetHealth().GetHitpoints():dist;
                if(score<best){target=m;best=score;}
            }
            if(target==null)continue;
            if(!tower){
                t.position=target.transform.position+Vector3.left*.5f;
                if(t.body!=null)t.body.transform.position=t.position;
            }
            float power=u.GetStats().damage.Value*(blink?1.5f:tower?.5f:.4f);
            target.GetHealth().ReceiveDamage(new Damage{origin=u,originIdentifier=u.GetIdentifier(),damageAmount=power,damageType=DamageTypes.Magic,isStatus=true},false,false);
        }
    }
}
public partial class UltimateChangesCanvas {
    internal Sprite SkillBadge(string path){return TrainingIcon(path);}
}
internal static partial class CampaignRules
{
    static readonly StatusType[] adjusted={StatusType.Burn,StatusType.Poison,StatusType.Freeze,StatusType.Shock,StatusType.Wet,StatusType.Fear,StatusType.Charm,StatusType.Bleed,StatusType.Fatigue,StatusType.Radiance,StatusType.Weakness,StatusType.Stun};
    static void RegisterElements()
    {
        Add("Elements","reactions","Elemental reactions (1 on)","Elementární reakce (1 zap)",0,0,1,false,true);
        Add("Elements","toxic","Fire + poison / blast power","Oheň + jed / síla výbuchu",.6f,0,5);
        Add("Elements","shatter","Ice + shock / shatter bonus","Led + blesk / bonus roztříštění",.75f,0,5);
        Add("Elements","chain","Water + shock / chain power","Voda + blesk / síla řetězu",.5f,0,5);
        Add("Elements","blood","Bleeding + fire / blast power","Krvácení + oheň / síla výbuchu",.45f,0,5);
        Add("Elements","terror","Fear + dark / terror bonus","Strach + tma / bonus hrůzy",.65f,0,5);
        Add("Elements","radius","Blast and chain radius","Poloměr výbuchu a řetězu",3,.5f,12);
        Add("Elements","reactionDelay","Reaction cooldown per target (s)","Prodleva reakce pro cíl (s)",1,.2f,10);
        Add("Elements","charmRange","Charm range","Dosah okouzlení",1,.1f,10);
        Add("Elements","companionChance","Monster ally skill chance (%)","Šance schopností spojence (%)",25,0,100);
        Add("Elements","fireChance","Elementalist burn chance (%)","Šance zapálení elementalistou (%)",35,0,100);
        string[] cz={"Horeni","Jed","Mraz","Sok","Mokro","Strach","Okouzleni","Krvaceni","Unava","Zare","Slabost","Omraceni"};
        for(int i=0;i<adjusted.Length;i++){
            string key=adjusted[i].ToString();
            Add("Elements","duration."+key,key+" duration",cz[i]+" / trvani",1,.1f,5);
            Add("Elements","power."+key,key+" potency",cz[i]+" / ucinek",1,.1f,5);
        }
    }
    sealed class HitWindow{internal float Next,MarkUntil,ShatterAt;internal int Scout,Revision;}
    static readonly ConditionalWeakTable<MonsterBase,HitWindow> windows=new ConditionalWeakTable<MonsterBase,HitWindow>();
    [ThreadStatic] static bool reacting;
    struct Reaction
    {
        internal MonsterBase Target;
        internal Vector3 Center;
        internal float Blast;
        internal float BeatDamage;
        internal Veteran Technique;
        internal bool Chain,Mark,Shards,Charm;
        internal UnitBase Caster;internal MonsterBase Corpse;internal Sprite Ghost;internal Vector3 Place;
        internal UnitBase Attacker;
        internal DamageElement Proc;
        internal int Id;
    }
    static DamageElement RankElement(string path,out float chance){
        DamageElement school=DamageElement.None;
        chance=0;
        switch(path){
            case "Elementalist":school=DamageElement.Fire;chance=Current.Read("fireChance");break;
            case "Pyromancer":school=DamageElement.Fire;chance=45;break;
            case "Frost Mage":school=DamageElement.Ice;chance=20;break;
            case "Storm Mage":school=DamageElement.Electric;chance=30;break;
            case "Paladin":school=DamageElement.Light;chance=25;break;
        }
        return school;
    }
    static void BeforeHit(MonsterBaseHealth __instance,ref Damage __0,out Reaction __state)
    {
        __state=new Reaction();
        if(reacting||__0.isStatus||__0.isLeak||__0.damageAmount<=0||!CustomRun)return;
        UnitBase source=__0.origin as UnitBase;
        if(source==null)return;
        MonsterBase enemy=__instance.GetMonster();
        if(enemy==null||!__instance.IsAlive())return;
        StatusManager statuses=enemy.GetStatusManager();
        if(statuses==null)return;
        float charm=UnitSetting(source,".charm");
        if(charm>0&&enemy is Monster&&!(enemy is MiniBoss)&&!enemy.IsBoss()&&enemy.CanReceiveStatusEffects()&&
           !statuses.HasStatusType(StatusType.Charm)&&!statuses.HasStatusType(StatusType.ImmunityAll)&&waveRandom.NextDouble()*100<charm){
            __state.Charm=true;__state.Target=enemy;__state.Attacker=source;__state.Id=enemy.GetIdentifier();
        }
        if(Run!=null&&(Run.Forge>0||Run.Research>0||Study(2)>0)){
            __state.Attacker=source;__state.Target=enemy;__state.Id=enemy.GetIdentifier();
        }
        var veteran=Record(source);
        if(veteran!=null&&(veteran.Blue==3||veteran.Rune!=0)){
            __state.Attacker=source;__state.Target=enemy;__state.Id=enemy.GetIdentifier();
        }
        var companion=Companion(source);
        TalentAttack(source,enemy,Specialty(source),ref __0,ref __state);
        DamageElement school=DamageElement.None;
        float chance=0;
        if(veteran!=null&&veteran.Ranks>0&&RankLimit(source)!=0){
            school=RankElement(veteran.Path,out chance);
            if(BeatLength(veteran.Path)>0||veteran.Path=="Berserker"){
                __state.Technique=veteran;__state.Attacker=source;__state.Target=enemy;__state.Id=enemy.GetIdentifier();
            }
        }
        int roll=DailyRoll(source);
        if(roll>=0&&school==DamageElement.None&&companion==null){
            school=(DamageElement)(roll%9+1);chance=20;
        }
        if(school!=DamageElement.None){
            __0.damageElement=school;
            if(waveRandom.NextDouble()*100<chance)__state.Proc=school;
        }else if(companion!=null){
            var element=CompanionElement(companion.Element);
            __0.damageElement=element;
            if(waveRandom.NextDouble()*100<Current.Read("companionChance"))__state.Proc=element;
        }
        ApplyAlchemy(source,ref __0,ref __state.Proc);
        int forced=(int)UnitSetting(source,".element");
        if(forced>=0){
            __0.damageElement=(DamageElement)forced;
            if(__state.Proc!=DamageElement.None)__state.Proc=__0.damageElement;
        }
        if(__0.damageElement!=DamageElement.None)__0.damageAmount*=(Law(Arcane)?1.2f:1f);
        if(__state.Proc!=DamageElement.None){__state.Attacker=source;__state.Target=enemy;__state.Id=enemy.GetIdentifier();}
        if(Current.ScoutType!=null||Current.ShatterType!=null){
            HitWindow active;
            windows.TryGetValue(enemy,out active);
            bool marked=active!=null&&active.Revision==Revision&&active.MarkUntil>Time.time;
            bool qualified=veteran!=null&&veteran.Ranks>0&&RankLimit(source)!=0;
            if(marked&&active.Scout!=source.GetIdentifier()){
                __0.damageAmount*=1.35f;
                active.MarkUntil=0;
            }
            if(qualified&&veteran.Path=="Sniper"&&Current.ScoutType==TypeKey(source)){
                __state.Mark=true;
            }
            if(qualified&&veteran.Path=="Frost Mage"&&Current.ShatterType==TypeKey(source)&&
               statuses.HasStatusType(StatusType.Freeze)&&(active==null||active.ShatterAt<=Time.time)){
                __state.Shards=true;
                __state.Center=enemy.transform.position;
                __state.Blast=__0.damageAmount*.55f;
            }
            if(__state.Mark||__state.Shards){
                __state.Attacker=source;__state.Target=enemy;__state.Id=enemy.GetIdentifier();
            }
        }
        if(Current.Read("reactions")==0)return;
        HitWindow window;
        if(windows.TryGetValue(enemy,out window)&&Time.time<window.Next)return;
        var e=__0.damageElement;
        float burst=0,bonus=0;
        if((e==DamageElement.Fire&&statuses.HasStatusType(StatusType.Poison))||(e==DamageElement.Poison&&statuses.HasStatusType(StatusType.Burn)))burst+=Current.Read("toxic");
        if(e==DamageElement.Fire&&statuses.HasStatusType(StatusType.Bleed))burst+=Current.Read("blood");
        if((e==DamageElement.Ice&&statuses.HasStatusType(StatusType.Shock))||(e==DamageElement.Electric&&statuses.HasStatusType(StatusType.Freeze)))bonus+=Current.Read("shatter");
        if(e==DamageElement.Dark&&statuses.HasStatusType(StatusType.Fear))bonus+=Current.Read("terror");
        if((e==DamageElement.Water&&statuses.HasStatusType(StatusType.Shock))||(e==DamageElement.Electric&&statuses.HasStatusType(StatusType.Wet))){
            __state.Chain=true;burst+=Current.Read("chain");
        }
        if(burst+bonus<=0)return;
        if(window==null){window=new HitWindow();windows.Add(enemy,window);}
        window.Next=Time.time+Current.Read("reactionDelay");
        __state.Center=enemy.transform.position;__state.Blast+=__0.damageAmount*burst;
        __state.Target=enemy;__state.Attacker=source;__state.Id=enemy.GetIdentifier();
        __0.damageAmount*=1+bonus;
    }
    static partial void ApplyAlchemy(UnitBase source,ref Damage hit,ref DamageElement element);
    internal static int BeatLength(string path){
        return path=="Guardian"?3:path=="Ranger"?4:0;
    }
    static bool AdvanceBeat(Veteran v){
        int length=BeatLength(v.Path);
        if(length==0)return false;
        v.Rhythm=(v.Rhythm+1)%length;
        return v.Rhythm==0;
    }
    static float Rally(float hp,float max){
        return hp>0&&hp<max*.5f?Math.Min(max*.5f,hp+max*.08f):hp;
    }
    static void ResolveTechnique(Reaction hit){
        var v=hit.Technique;
        if(v==null||Run==null||hit.Attacker==null||Record(hit.Attacker)!=v)return;
        if(v.Path=="Berserker"){
            var h=hit.Attacker.GetHealth();
            if(h==null||!h.IsAlive())return;
            float hp=h.GetHitpoints(),next=Rally(hp,h.GetMaxHealth());
            if(next>hp)h.SetHitPoints(next);
            return;
        }
        var target=hit.Target;
        if(target==null||target.GetIdentifier()!=hit.Id||!target.GetHealth().IsAlive())return;
        if(v.Path=="Guardian"&&target.IsBoss())return;
        Run.Dirty=true;
        if(AdvanceBeat(v))Inflict(target,hit.Attacker,v.Path=="Guardian"?DamageElement.Earth:DamageElement.Poison,hit.BeatDamage);
    }
    static void AfterHit(float __result,Damage __0,Reaction __state)
    {
        if(!reacting&&__result>0&&__state.Caster!=null)RaiseEcho(__state);
        if(reacting||__state.Attacker==null||__result<=0)return;
        reacting=true;
        try{
            __state.BeatDamage=__result;
            ResolveTechnique(__state);
            ResolveWork(__state);
            BlueImpact(__state);
            MonsterBase target=__state.Target;
            if((__state.Mark||__state.Shards)&&target!=null&&target.GetIdentifier()==__state.Id){
                var hit=windows.GetValue(target,delegate(MonsterBase m){return new HitWindow();});
                if(__state.Mark){
                    hit.Scout=__state.Attacker.GetIdentifier();hit.MarkUntil=Time.time+3;hit.Revision=Revision;
                }
                if(__state.Shards)hit.ShatterAt=Time.time+2;
            }
            if(__state.Charm&&target!=null&&target.GetIdentifier()==__state.Id&&target.GetHealth().IsAlive()){
                var manager=target.GetStatusManager();
                if(manager!=null&&!manager.HasStatusType(StatusType.Charm))
                    manager.AddStatus(new CharmStatus(1f,3f),__state.Attacker.GetIdentifier(),__state.Attacker);
            }
            if(__state.Proc!=DamageElement.None&&target!=null&&target.GetIdentifier()==__state.Id&&target.GetHealth().IsAlive())
                Inflict(target,__state.Attacker,__state.Proc,__0.damageAmount);
            if(__state.Blast<=0||CombatManager.Instance==null)return;
            var pool=new List<MonsterBase>(CombatManager.Instance.GetAllMonsters());
            float reach=Current.Read("radius");Vector3 center=__state.Center;
            Damage secondary=new Damage{origin=__state.Attacker,originIdentifier=__state.Attacker.GetIdentifier(),
                damageElement=__state.Chain?DamageElement.Electric:__state.Shards?DamageElement.Ice:DamageElement.Fire,damageType=DamageTypes.Magic,isStatus=true,damageAmount=__state.Blast};
            int limit=__state.Chain?4:12;
            for(int i=0;i<limit;i++){
                MonsterBase nearest=null;float best=reach*reach;
                foreach(var m in pool){
                    if(m==null||m==target||!m.GetHealth().IsAlive())continue;
                    float d=(m.transform.position-center).sqrMagnitude;
                    if(d<=best){nearest=m;best=d;}
                }
                if(nearest==null)break;
                pool.Remove(nearest);
                if(__state.Chain)center=nearest.transform.position;
                nearest.GetHealth().ReceiveDamage(secondary,false,false);
                if(__state.Chain)secondary.damageAmount*=.8f;
            }
        }finally{reacting=false;}
    }
    static void Inflict(MonsterBase m,UnitBase source,DamageElement element,float damage)
    {
        if(!m.CanReceiveStatusEffects())return;
        var s=m.GetStatusManager();
        if(s==null||s.HasStatusType(StatusType.ImmunityAll)||s.HasStatusType(StatusType.ImmunityElemental))return;
        Status effect;
        switch(element){
            case DamageElement.Fire:if(s.HasStatusType(StatusType.ImmunityBurn)||s.HasStatusType(StatusType.ImmunityTicking))return;effect=new BurnStatus(damage*.12f,3);break;
            case DamageElement.Plant:
            case DamageElement.Poison:if(s.HasStatusType(StatusType.ImmunityPoison)||s.HasStatusType(StatusType.ImmunityTicking))return;effect=new PoisonStatus(damage*.1f,4);break;
            case DamageElement.Water:if(s.HasStatusType(StatusType.ImmunityWater))return;effect=new WetStatus(.2f,3);break;
            case DamageElement.Electric:if(s.HasStatusType(StatusType.ImmunityShock))return;effect=new ShockStatus(.2f,2);break;
            case DamageElement.Ice:if(m.IsBoss()||s.HasStatusType(StatusType.ImmunityFreeze))return;effect=new FreezeStatus(.25f,1);break;
            case DamageElement.Dark:if(m.IsBoss())return;effect=new FearStatus(.2f,1.5f);break;
            case DamageElement.Light:effect=new RadianceStatus(.15f,3);break;
            default:if(m.IsBoss())return;effect=new StunStatus(1,.4f);break;
        }
        if(!s.HasStatusType(effect.GetStatusType()))s.AddStatus(effect,source.GetIdentifier(),source);
    }
    static void ModifyStatus(StatusManager __instance,Status __0)
    {
        if(__0==null||!CustomRun||!(__instance.GetEntity() is MonsterBase))return;
        var type=__0.GetStatusType();
        if(Array.IndexOf(adjusted,type)<0)return;
        if(__0.duration>0)__0.duration*=Current.Read("duration."+type);
        __0.amount*=Current.Read("power."+type);
    }
    static void CharmDistance(ref float __result){__result*=Current.Read("charmRange");}
    static float CritMultiplier(float multiplier,Damage damage)
    {
        UnitBase u=damage.origin as UnitBase;
        return u==null?multiplier:multiplier*UnitSetting(u,".critDamage");
    }
    static IEnumerable<CodeInstruction> CriticalIL(IEnumerable<CodeInstruction> instructions)
    {
        var getter=AccessTools.Method(typeof(CombatManager),"GetCritDamageMultiplier");
        foreach(var op in instructions){
            yield return op;
            if(op.Calls(getter)){
                yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ldarg_1);
                yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call,AccessTools.Method(typeof(CampaignRules),"CritMultiplier"));
            }
        }
    }
    static void ShieldRecovery(Health __instance,ref float __result)
    {
        var unit=__instance.GetEntity() as UnitBase;
        if(unit!=null)__result*=UnitSetting(unit,".shieldRegen");
    }
    static void ManaRecovery(Health __instance,ref float __result)
    {
        var unit=__instance.GetEntity() as UnitBase;
        if(unit!=null)__result*=UnitSetting(unit,".manaRegen");
    }
    static void RageGen(ref float __result){__result*=Current.Read("rageGen");}
    static void RagePower(ref float __result){__result*=Current.Read("ragePower");}
    static void RageDelay(ref float __result){__result*=Current.Read("rageDelay");}
    static void ManaDelay(ref float __result){__result*=Current.Read("manaDelay");}
    static void ShieldDelay(ref float __result){__result*=Current.Read("shieldDelay");}
    static DamageElement RushSchool(DamageElement original,int selected,bool status,bool leak,float amount){
        if(status||leak||amount<=0||selected<0||selected>9)return original;
        return (DamageElement)selected;
    }
    static void RushStrike(UnitHealth __instance,ref Damage __0){
        Protect(__instance,ref __0);
        Boss boss=__0.origin as Boss;
        if(boss==null||!Rush||Run==null)return;
        int choice=(int)Current.Read("Bosses.element",TypeKey(boss));
        __0.damageElement=RushSchool(__0.damageElement,choice,__0.isStatus,__0.isLeak,__0.damageAmount);
    }
    static void ElementHooks(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(UnitHealth),"ReceiveDamage"),prefix:Patch("RushStrike"));
        h.Patch(AccessTools.Method(typeof(MonsterBaseHealth),"CalculateReceivedDamage"),transpiler:Patch("CriticalIL"));
        h.Patch(AccessTools.Method(typeof(Health),"GetShieldRegenAmount"),postfix:Patch("ShieldRecovery"));
        h.Patch(AccessTools.Method(typeof(Health),"GetManaRegenAmount"),postfix:Patch("ManaRecovery"));
        h.Patch(AccessTools.Method(typeof(CombatManager),"GetRageGeneration"),postfix:Patch("RageGen"));
        h.Patch(AccessTools.Method(typeof(CombatManager),"GetRageEffect"),postfix:Patch("RagePower"));
        h.Patch(AccessTools.Method(typeof(CombatManager),"GetRageRegenTime"),postfix:Patch("RageDelay"));
        h.Patch(AccessTools.Method(typeof(CombatManager),"GetManaTimeToRegenAfterHit"),postfix:Patch("ManaDelay"));
        h.Patch(AccessTools.Method(typeof(CombatManager),"GetShieldTimeToRegenAfterHit"),postfix:Patch("ShieldDelay"));
        h.Patch(AccessTools.Method(typeof(MonsterBaseHealth),"ReceiveDamage"),prefix:Patch("BeforeHit"),postfix:Patch("AfterHit"));
        h.Patch(AccessTools.Method(typeof(StatusManager),"AddStatusInternally"),prefix:Patch("ModifyStatus"));
        h.Patch(AccessTools.Method(typeof(CombatManager),"GetCharmRange"),postfix:Patch("CharmDistance"));
    }
}

internal static partial class CampaignRules {
    enum Art {none,volley,slash,fire,ice,shock,venom,wet,light,fear,stun,drain,heal,ward}
    sealed class BlueSkill {
        internal readonly int every,targets;
        internal readonly Art main,extra;
        internal readonly bool timed;
        internal BlueSkill(int n,int count,Art a,Art b,bool pulse){every=n;targets=count;main=a;extra=b;timed=pulse;}
    }
    static readonly Dictionary<string,BlueSkill> blueBook=new Dictionary<string,BlueSkill>(StringComparer.OrdinalIgnoreCase){
        {"Abomination",new BlueSkill(4,3,Art.venom,Art.drain,false)},
        {"Angel",new BlueSkill(6,3,Art.light,Art.heal,true)},
        {"Archer",new BlueSkill(3,2,Art.volley,Art.none,false)},
        {"Banshee",new BlueSkill(5,3,Art.fear,Art.none,false)},
        {"Bard",new BlueSkill(5,1,Art.light,Art.ward,true)},
        {"Bee",new BlueSkill(3,2,Art.venom,Art.none,false)},
        {"Berserker",new BlueSkill(4,3,Art.slash,Art.drain,false)},
        {"Brute",new BlueSkill(3,2,Art.stun,Art.none,false)},
        {"Clown",new BlueSkill(4,1,Art.fear,Art.shock,false)},
        {"Colossus",new BlueSkill(5,4,Art.stun,Art.ward,false)},
        {"Crossbowman",new BlueSkill(4,3,Art.volley,Art.shock,false)},
        {"Cyclops",new BlueSkill(4,4,Art.slash,Art.none,false)},
        {"Dancer",new BlueSkill(4,2,Art.wet,Art.heal,true)},
        {"Deathpriest",new BlueSkill(5,2,Art.fear,Art.drain,true)},
        {"Devil",new BlueSkill(4,3,Art.fire,Art.fear,false)},
        {"Dinosaur",new BlueSkill(5,4,Art.slash,Art.fear,false)},
        {"Djinn",new BlueSkill(4,3,Art.shock,Art.wet,false)},
        {"Druid",new BlueSkill(6,3,Art.venom,Art.heal,true)},
        {"Dryad",new BlueSkill(5,2,Art.venom,Art.ward,true)},
        {"Efreet",new BlueSkill(3,3,Art.fire,Art.none,false)},
        {"Flamewalker",new BlueSkill(4,4,Art.fire,Art.none,false)},
        {"FrostMage",new BlueSkill(4,3,Art.ice,Art.none,false)},
        {"Ghost",new BlueSkill(3,1,Art.fear,Art.drain,false)},
        {"Ghoul",new BlueSkill(3,1,Art.venom,Art.drain,false)},
        {"Gremlin",new BlueSkill(4,2,Art.shock,Art.stun,false)},
        {"Griffin",new BlueSkill(3,2,Art.volley,Art.shock,false)},
        {"Halfling",new BlueSkill(2,1,Art.volley,Art.none,false)},
        {"Headless",new BlueSkill(4,2,Art.fear,Art.slash,false)},
        {"Jailer",new BlueSkill(4,2,Art.stun,Art.ice,false)},
        {"Jester",new BlueSkill(5,2,Art.shock,Art.fear,true)},
        {"Jouster",new BlueSkill(3,2,Art.slash,Art.stun,false)},
        {"Leech",new BlueSkill(2,1,Art.wet,Art.drain,false)},
        {"Lich",new BlueSkill(5,3,Art.ice,Art.drain,false)},
        {"Magus",new BlueSkill(4,2,Art.fire,Art.shock,false)},
        {"Marksman",new BlueSkill(3,1,Art.volley,Art.stun,false)},
        {"Mechanic",new BlueSkill(5,2,Art.shock,Art.ward,true)},
        {"Miner",new BlueSkill(5,3,Art.stun,Art.none,true)},
        {"Minotaur",new BlueSkill(4,3,Art.stun,Art.slash,false)},
        {"Monk",new BlueSkill(4,1,Art.light,Art.heal,true)},
        {"Observer",new BlueSkill(5,4,Art.light,Art.none,true)},
        {"Paladin",new BlueSkill(4,2,Art.light,Art.ward,false)},
        {"Pixie",new BlueSkill(4,1,Art.ice,Art.heal,true)},
        {"Psion",new BlueSkill(4,3,Art.fear,Art.shock,false)},
        {"Rogue",new BlueSkill(3,1,Art.volley,Art.venom,false)},
        {"Runescribe",new BlueSkill(6,3,Art.fire,Art.ward,true)},
        {"Satyr",new BlueSkill(5,3,Art.wet,Art.shock,true)},
        {"Shaman",new BlueSkill(6,3,Art.shock,Art.heal,true)},
        {"Shroom",new BlueSkill(5,5,Art.venom,Art.none,true)},
        {"Spearman",new BlueSkill(3,3,Art.slash,Art.none,false)},
        {"StormCaller",new BlueSkill(4,5,Art.shock,Art.none,false)},
        {"Succubus",new BlueSkill(4,2,Art.fear,Art.heal,false)},
        {"Swordsman",new BlueSkill(3,2,Art.slash,Art.none,false)},
        {"Treant",new BlueSkill(5,2,Art.stun,Art.heal,true)},
        {"Troll",new BlueSkill(4,2,Art.stun,Art.drain,false)},
        {"Vampire",new BlueSkill(3,2,Art.slash,Art.drain,false)},
        {"Werewolf",new BlueSkill(3,2,Art.slash,Art.fear,false)},
        {"AlienEgg",new BlueSkill(6,2,Art.venom,Art.none,true)},
        {"Ballista",new BlueSkill(3,4,Art.volley,Art.none,false)},
        {"BoneSpikes",new BlueSkill(4,3,Art.slash,Art.venom,false)},
        {"BookBloat",new BlueSkill(5,1,Art.fear,Art.heal,true)},
        {"BookGolem",new BlueSkill(5,1,Art.light,Art.stun,true)},
        {"Brazier",new BlueSkill(6,4,Art.fire,Art.none,true)},
        {"Cannon",new BlueSkill(4,2,Art.volley,Art.fire,false)},
        {"Catapult",new BlueSkill(5,4,Art.volley,Art.stun,false)},
        {"DarkElemental",new BlueSkill(3,2,Art.fear,Art.none,false)},
        {"DarkPylon",new BlueSkill(6,4,Art.fear,Art.none,true)},
        {"EarthElemental",new BlueSkill(4,3,Art.stun,Art.none,false)},
        {"FaithTree",new BlueSkill(7,4,Art.light,Art.ward,true)},
        {"FireElemental",new BlueSkill(3,2,Art.fire,Art.none,false)},
        {"FlameThrower",new BlueSkill(5,5,Art.fire,Art.none,false)},
        {"IceElemental",new BlueSkill(3,2,Art.ice,Art.none,false)},
        {"LightningElemental",new BlueSkill(3,3,Art.shock,Art.none,false)},
        {"Palisade",new BlueSkill(6,2,Art.stun,Art.ward,true)},
        {"Scarecrow",new BlueSkill(7,5,Art.fear,Art.none,true)},
        {"TeslaCoil",new BlueSkill(5,4,Art.shock,Art.none,true)},
        {"Trebuchet",new BlueSkill(5,5,Art.volley,Art.fire,false)},
        {"WaterElemental",new BlueSkill(3,3,Art.wet,Art.none,false)},
        {"WindElemental",new BlueSkill(3,3,Art.volley,Art.none,false)},
    };
    static BlueSkill LookupBlue(string id){
        string key=(id??"").Substring((id??"").LastIndexOf('/')+1).Replace(" ","").Replace("_","").Replace("(Clone)","").TrimEnd('1','2','3');
        BlueSkill skill;
        if(blueBook.TryGetValue(key,out skill))return skill;
        return key.StartsWith("Unit",StringComparison.OrdinalIgnoreCase)&&blueBook.TryGetValue(key.Substring(4),out skill)?skill:null;
    }
    static BlueSkill BlueFor(UnitBase u){
        return LookupBlue(u.GetEntityIdentifier())??LookupBlue(u.name)??LookupBlue(u.GetType().Name)??blueBook["Swordsman"];
    }
    static readonly string[] blueCZ={"","Salva","Sek","Oheň","Mráz","Výboj","Jed","Voda","Záře","Strach","Omráčení","léčení sebe","léčení spojence","štít spojence"};
    static readonly string[] blueEN={"","Volley","Cleave","Burn","Freeze","Shock","Poison","Wet","Radiance","Fear","Stun","leech","ally heal","ally shield"};
    static string BlueLabel(BlueSkill s,bool cs){
        var names=cs?blueCZ:blueEN;
        return names[(int)s.main]+" ×"+s.targets+(s.extra==Art.none?"":" + "+names[(int)s.extra])+"\n"+(s.timed?(cs?"Po ":"Every ")+s.every+" s":cs?"Každý "+s.every+". zásah":"Every "+s.every+" hits");
    }
    sealed class BlueClock {internal Expedition run;internal int count,rune;internal float next;internal BlueSkill skill;}
    static readonly ConditionalWeakTable<UnitBase,BlueClock> blueTimers=new ConditionalWeakTable<UnitBase,BlueClock>();
    static BlueClock ClockFor(UnitBase u){
        var clock=blueTimers.GetOrCreateValue(u);
        if(clock.run!=Run){clock.run=Run;clock.next=0;clock.count=clock.rune=0;clock.skill=BlueFor(u);}
        return clock;
    }
    static bool Master(UnitBase u,Veteran v){
        return v!=null&&v.Blue==3&&!u.IsHero()&&u.GetRank()==3&&Companion(u)==null;
    }
    static void BluePulse(UnitBase u){
        if(!Master(u,Record(u)))return;
        var clock=ClockFor(u);
        if(!clock.skill.timed||Time.time<clock.next)return;
        clock.next=Time.time+clock.skill.every;
        ReleaseBlue(u,clock.skill,null,u.GetStats().damage.Value);
    }
    static void BlueImpact(Reaction hit){
        var u=hit.Attacker;var v=Record(u);
        if(v==null||!ActiveFighter(u))return;
        var m=hit.Target;
        if(m==null||m.GetIdentifier()!=hit.Id)return;
        if(v.Rune>0&&GearMatches(u.GetItems(),v.RuneSlot,v.RuneItem)&&m.GetHealth().IsAlive()){
            var timer=ClockFor(u);
            if(Cycle(ref timer.rune,3))Inflict(m,u,v.Rune==1?DamageElement.Fire:v.Rune==2?DamageElement.Ice:v.Rune==3?DamageElement.Electric:DamageElement.Poison,hit.BeatDamage);
        }
        if(!Master(u,v))return;
        var clock=ClockFor(u);
        if(!clock.skill.timed&&Cycle(ref clock.count,clock.skill.every))ReleaseBlue(u,clock.skill,m,hit.BeatDamage);
    }
    static void ReleaseBlue(UnitBase u,BlueSkill skill,MonsterBase original,float power){
        if(CombatManager.Instance==null)return;
        var center=original==null?u.transform.position:original.transform.position;
        bool volley=skill.main==Art.volley||skill.main==Art.slash;
        float radius=skill.timed?9:skill.main==Art.slash?3:6;
        var pool=new List<MonsterBase>();
        foreach(var m in CombatManager.Instance.GetAllMonsters()){
            if(m==null||!m.GetHealth().IsAlive()||(volley&&m==original))continue;
            if((m.transform.position-center).sqrMagnitude<=radius*radius)pool.Add(m);
        }
        pool.Sort((a,b)=>(a.transform.position-center).sqrMagnitude.CompareTo((b.transform.position-center).sqrMagnitude));
        if(!volley&&original!=null&&pool.Remove(original))pool.Insert(0,original);
        for(int i=0;i<Math.Min(skill.targets,pool.Count);i++){
            var m=pool[i];
            if(m==null||!m.GetHealth().IsAlive())continue;
            BlueStrike(skill.main,u,m,Math.Max(1,power));
            if(skill.extra>Art.none&&skill.extra<Art.drain&&m!=null&&m.GetHealth().IsAlive())BlueStrike(skill.extra,u,m,Math.Max(1,power));
        }
        if(skill.extra<Art.drain)return;
        UnitBase patient=null;float low=1;
        foreach(var ally in UnitManager.Instance.GetAllUnits()){
            if(!ActiveFighter(ally)||skill.extra==Art.drain&&ally!=u)continue;
            var h=ally.GetHealth();
            if(h==null||!h.IsAlive()||h.GetMaxHealth()<=0||skill.extra==Art.ward&&h.GetMaxShield()<=0)continue;
            float f=skill.extra==Art.ward?h.GetShieldPercentageAbs():h.GetHitpoints()/h.GetMaxHealth();
            if(f<low){low=f;patient=ally;}
        }
        if(patient==null)return;
        var health=patient.GetHealth();
        if(skill.extra==Art.ward)health.SetShieldPercentage(Math.Min(1,low+.2f));
        else health.SetHitPoints(Math.Min(health.GetMaxHealth(),health.GetHitpoints()+Math.Max(2,health.GetMaxHealth()*.06f)));
    }
    static void BlueStrike(Art art,UnitBase u,MonsterBase m,float power){
        if(art==Art.volley||art==Art.slash){
            m.GetHealth().ReceiveDamage(new Damage{origin=u,originIdentifier=u.GetIdentifier(),damageAmount=power*.45f,damageType=DamageTypes.Magic,isStatus=true},false,false);
            return;
        }
        Inflict(m,u,art==Art.fire?DamageElement.Fire:art==Art.ice?DamageElement.Ice:art==Art.shock?DamageElement.Electric:
            art==Art.venom?DamageElement.Poison:art==Art.wet?DamageElement.Water:art==Art.light?DamageElement.Light:art==Art.fear?DamageElement.Dark:DamageElement.Earth,power);
    }
    sealed class HitCycle {internal Expedition state;internal int forge,aid,runes;}
    static readonly ConditionalWeakTable<UnitBase,HitCycle> cycles=new ConditionalWeakTable<UnitBase,HitCycle>();
    static int WorkInterval(int level){return level<=0?0:12-Math.Min(level,10);}
    internal static string WorkHint(int level,bool smith,bool cs){
        int next=WorkInterval(Math.Min(10,level+1));
        return (cs?(smith?"Omráčí":"Léčí 2 HP"):(smith?"Stun":"Heal 2 HP"))+(cs?" po ":" every ")+next+(cs?" zás.":" hits");
    }
    static bool Cycle(ref int count,int every){
        if(every<=0||++count<every)return false;
        count=0;return true;
    }
    static void ResolveWork(Reaction hit){
        if(Run==null||!ActiveFighter(hit.Attacker)||(Run.Forge==0&&Run.Research==0&&Study(2)==0))return;
        var c=cycles.GetOrCreateValue(hit.Attacker);
        if(c.state!=Run){c.state=Run;c.forge=c.aid=c.runes=0;}
        if(Cycle(ref c.aid,WorkInterval(Run.Research))){
            UnitBase patient=null;float lowest=1;
            foreach(var u in UnitManager.Instance.GetAllUnits()){
                if(!ActiveFighter(u))continue;
                var h=u.GetHealth();if(h==null||!h.IsAlive()||h.GetMaxHealth()<=0)continue;
                float fraction=h.GetHitpoints()/h.GetMaxHealth();
                if(fraction<lowest){lowest=fraction;patient=u;}
            }
            if(patient!=null){var h=patient.GetHealth();h.SetHitPoints(Math.Min(h.GetMaxHealth(),h.GetHitpoints()+2));}
        }
        var target=hit.Target;
        if(target==null||target.GetIdentifier()!=hit.Id||!target.GetHealth().IsAlive())return;
        if(!target.IsBoss()&&Cycle(ref c.forge,WorkInterval(Run.Forge)))Inflict(target,hit.Attacker,DamageElement.Earth,hit.BeatDamage);
        if(Study(2)>0){
            c.runes=c.runes%60+1;
            if(c.runes%6==0)Inflict(target,hit.Attacker,DamageElement.Fire,hit.BeatDamage);
            if(Study(2)>=2&&c.runes%5==0)Inflict(target,hit.Attacker,DamageElement.Electric,hit.BeatDamage);
            if(Study(2)>=3&&c.runes%4==0)Inflict(target,hit.Attacker,DamageElement.Ice,hit.BeatDamage);
        }
    }
}
