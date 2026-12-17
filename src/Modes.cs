using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Spawner;

internal sealed partial class Expedition
{
    public int ExtraWeeks,LastDraftDay;
    public int RushSaveDay,RushSaveSlot,RushSaveLeft;
    public float RushSaveWait=-1;
    public int BossWins,BossClaims,LastVictoryDay,LastVictorySlot;
    public int LastRushBoss=-1,LastRushDay,LastRushSlot;
    public int[] BossPicks=new int[8];
    public int[] Picks=new int[8];
}
internal static partial class CampaignRules
{
    static bool CustomRun{get{return MainManager.Instance!=null&&!MainManager.Instance.IsChallenge()&&DaytimeManager.Instance!=null;}}
    internal static int CampaignDay{get{return DaytimeManager.Instance==null?0:LogicalDay(Run,DaytimeManager.Instance.CurrentDay());}}
    internal static bool Rush{get{return Current.HasMode("Boss Rush")&&CustomRun;}}
    static int RushStyle{get{return Rush?(int)Current.Read("rushStyle"):0;}}
    static int bossesLeft,sequenceIndex;
    static float restRemaining;
    static string chainMode;
    static Expedition chainRun;
    static bool inSequence;
    static int ExtraBosses(){return Math.Max(RushStyle==1?2:0,(int)Current.Read("bossCount"));}
    static void ClearSequence(){
        encounterBoss=null;resumeSpawn=false;repeatBoss=false;restRemaining=0;bossesLeft=0;sequenceIndex=0;chainMode=null;chainRun=null;
    }
    internal static int RestSeconds{get{return repeatBoss?Math.Max(0,(int)Math.Ceiling(restRemaining)):-1;}}
    internal static int NextEncounter{get{return sequenceIndex+2;}}
    internal static int EncounterTotal{get{return sequenceIndex+bossesLeft+1;}}
    static float AdvanceRest(float remaining,float elapsed,bool blocked){
        return blocked?remaining:remaining-Math.Max(0f,elapsed);
    }
    static bool repeatBoss;
    static readonly System.Random waveRandom=new System.Random();
    static int LogicalDay(Expedition state,int day){
        return day+(state==null?0:state.ExtraWeeks*7);
    }
    static int MorningDay(string mode,int variant,int day,int limit){
        bool looping=mode=="Endless Kingdom"||(mode=="Boss Rush"&&variant==2);
        return looping&&day==29&&limit==29?22:day;
    }
    static bool restoringRush;
    static void SnapshotRush(Expedition state,int day,int slot,int left,float wait){
        if(state.RushSaveDay==day&&state.RushSaveSlot==slot&&state.RushSaveLeft==left&&state.RushSaveWait==wait)return;
        state.RushSaveDay=day;state.RushSaveSlot=slot;state.RushSaveLeft=left;state.RushSaveWait=wait;
        state.Dirty=true;
    }
    static void SaveRush(){
        if(restoringRush||DaytimeManager.Instance==null||DaytimeManager.Instance.IsLoading())return;
        if(!Rush||DaytimeManager.Instance.IsNight()){SnapshotRush(Run,0,0,0,-1);return;}
        if(chainRun==Run&&chainMode==Current.SequenceMode){
            float wait=repeatBoss?Math.Max(0,restRemaining):-1;
            if(Run.LastVictoryDay==CampaignDay&&Run.LastVictorySlot==sequenceIndex&&wait<0)
                wait=bossesLeft>0?Current.Read("bossRest"):0;
            SnapshotRush(Run,CampaignDay,sequenceIndex,bossesLeft,wait);
        }else if(Run.LastVictoryDay==CampaignDay)SnapshotRush(Run,CampaignDay,Run.LastVictorySlot,0,0);
        else SnapshotRush(Run,0,0,0,-1);
    }
    static int ResumeKind(Expedition state,int day){
        if(state==null||day<=0||state.RushSaveDay!=day)return 0;
        if(state.RushSaveWait<0)return 1;
        return state.RushSaveLeft>0?2:3;
    }
    static bool ResumeDay(int __0){
        if(!restoringRush||inSequence)return true;
        if(!Rush||Run==null){restoringRush=false;return true;}
        int kind=ResumeKind(Run,LogicalDay(Run,__0));
        restoringRush=false;
        if(kind==0)return true;
        if(kind==3){ClearSequence();return false;}
        chainRun=Run;chainMode=Current.SequenceMode;sequenceIndex=Run.RushSaveSlot;bossesLeft=Run.RushSaveLeft;
        if(kind==2){repeatBoss=true;restRemaining=Run.RushSaveWait;return false;}
        resumeSpawn=true;
        return true;
    }
    static bool resumeSpawn;
    static void Morning(DaytimeManager __instance)
    {
        ClearSequence();
        if(!CustomRun||Run==null)return;
        int day=__instance.CurrentDay();
        int next=MorningDay(Current.LoopMode,RushStyle,day,__instance.GetDayLimit());
        if(next!=day){
            UltimateChanges.Self.Session.Backup();
            __instance.SetDay(next);
            Run.ExtraWeeks++;Run.Dirty=true;
        }
    }
    static void BossDay(ref bool __result)
    {
        if(CustomRun&&(Current.HasMode("Boss Rush")||Current.Read("dailyBoss")>0)&&DaytimeManager.Instance.CurrentDay()<29)__result=true;
    }
    static int SelectBoss(Expedition state,int day,int slot,int count,bool random){
        if(count<1)throw new ArgumentOutOfRangeException("count");
        day=Math.Max(day,1);
        int index=(day-1+slot)%count;
        if(!random)return index;
        if(state==null)return waveRandom.Next(count);
        int previous=state.LastRushBoss;
        bool valid=previous>=0&&previous<count;
        if(valid&&state.LastRushDay==day&&state.LastRushSlot==slot)return previous;
        if(count>1){
            int seed=unchecked(day*7919+slot);
            foreach(char c in state.Run)seed=unchecked(seed*31+c);
            int pick=new System.Random(seed).Next(valid?count-1:count);
            index=valid&&pick>=previous?pick+1:pick;
        }
        state.LastRushBoss=index;state.LastRushDay=day;state.LastRushSlot=slot;
        state.Dirty=true;
        return index;
    }
    static int PreviewIndex(Expedition original,int day,int slot,int count,bool random){
        var copy=new Expedition{Run=original.Run,LastRushDay=original.LastRushDay,
            LastRushBoss=original.LastRushBoss,LastRushSlot=original.LastRushSlot};
        return SelectBoss(copy,day,slot,count,random);
    }
    internal static Boss Forecast(out int day,out int slot){
        day=CampaignDay;slot=0;
        if(!Rush||Run==null||BossSpawner.Instance==null||day<1)return null;
        if(chainRun==Run&&chainMode==Current.SequenceMode){
            slot=sequenceIndex;
            if(repeatBoss||(Run.LastVictoryDay==day&&Run.LastVictorySlot==slot)){
                if(bossesLeft>0)slot++;
                else{day++;slot=0;}
            }
        }else if(Run.LastVictoryDay==day||DaytimeManager.Instance.IsNight())day++;
        if(DaytimeManager.Instance.CurrentDay()+day-CampaignDay>=29&&RushStyle!=2&&!Current.HasMode("Endless Kingdom"))return null;
        var waves=AccessTools.Field(typeof(BossSpawner),"m_Waves").GetValue(BossSpawner.Instance) as List<Boss>;
        if(waves==null||waves.Count==0)return null;
        return waves[PreviewIndex(Run,day,slot,Math.Min(4,waves.Count),RushStyle==3)];
    }
    static void BossIndex(ref int __0,List<Boss> ___m_Waves,ref bool ___m_BossDead,ref bool ___m_StartedDieAnimation)
    {
        if(!CustomRun||___m_Waves==null||___m_Waves.Count==0)return;
        if(!inSequence&&!resumeSpawn){
            ClearSequence();chainRun=Run;chainMode=Current.SequenceMode;
            bossesLeft=ExtraBosses();
        }
        resumeSpawn=false;
        if(inSequence||Current.HasMode("Boss Rush")||Current.Read("dailyBoss")>0){
            int count=Math.Min(___m_Waves.Count,4);
            if(DaytimeManager.Instance.CurrentDay()<29||inSequence){
                __0=SelectBoss(Run,CampaignDay,sequenceIndex,count,RushStyle==3);
            }
            ___m_BossDead=false;___m_StartedDieAnimation=false;
        }
    }
    static Boss encounterBoss;
    static void RememberBoss(Boss ___m_Boss){
        if(chainRun!=null&&chainRun==Run)encounterBoss=___m_Boss;
    }
    static bool CreditVictory(Expedition state,int day,int slot){
        if(state==null||day<1||slot<0||slot>10||state.BossWins==int.MaxValue)return false;
        if(state.LastVictoryDay>day||(state.LastVictoryDay==day&&state.LastVictorySlot>=slot))return false;
        state.BossWins++;
        state.LastVictoryDay=day;
        state.LastVictorySlot=slot;
        state.Dirty=true;
        return true;
    }
    static void AfterBoss(Boss __0)
    {
        if(ReferenceEquals(encounterBoss,null)||!ReferenceEquals(encounterBoss,__0))return;
        encounterBoss=null;
        if(!CustomRun||chainMode!=Current.SequenceMode||chainRun!=Run||DaytimeManager.Instance.CurrentDay()>=29){ClearSequence();return;}
        if(bossesLeft>0){
            repeatBoss=true;restRemaining=Current.Read("bossRest");

        }else ClearSequence();
    }
    static void WaveTick(bool dashboard)
    {
        if(!repeatBoss||DaytimeManager.Instance==null||DaytimeManager.Instance.IsLoading())return;
        if(!CustomRun||chainMode!=Current.SequenceMode||chainRun!=Run||BossSpawner.Instance==null||
           GameManager.Instance==null||GameManager.Instance.IsGameOver()||DaytimeManager.Instance.IsNight()){
            ClearSequence();return;
        }
        bool blocked=dashboard||DaytimeManager.Instance.IsLoading()||
            (PauseMenuManger.Instance!=null&&PauseMenuManger.Instance.InMenu())||
            (OverlayManager.Instance!=null&&OverlayManager.Instance.IsOpen());
        restRemaining=AdvanceRest(restRemaining,Time.deltaTime,blocked);
        if(blocked||restRemaining>0||Time.deltaTime<=0)return;
        if(BossSpawner.Instance.enabled){
            if(restRemaining< -12f)ClearSequence();
            return;
        }
        try{
            inSequence=true;repeatBoss=false;bossesLeft--;sequenceIndex++;
            AccessTools.Method(typeof(BossSpawner),"OnDayStart").Invoke(BossSpawner.Instance,new object[]{DaytimeManager.Instance.CurrentDay()});
        }catch(Exception e){UltimateChanges.Self.Report("Boss sequence stopped: "+e.Message);ClearSequence();}
        finally{inSequence=false;}
    }
    static bool RewardWindow{get{return Run!=null&&CustomRun&&GameManager.Instance!=null&&!GameManager.Instance.IsGameOver()&&!DaytimeManager.Instance.IsLoading();}}
    internal static bool RewardReady{get{return RewardWindow&&Rush&&Run.BossClaims<Run.BossWins;}}
    static void Revivals(ref int __result){if(CustomRun&&Current.HasMode("Hardcore"))__result=0;}
    static void Free(ref bool __result){if(CustomRun&&Current.HasMode("Sandbox"))__result=true;}
    internal static bool DraftReady{get{return RewardReady||(RewardWindow&&Current.HasMode("Roguelike Draft")&&CampaignDay>=2&&Run.LastDraftDay<CampaignDay);}}
    internal static int[] Choices()
    {
        return Offer().cards;
    }
    static int[] DrawCards(string runId,int seed)
    {
        foreach(char ch in runId)seed=unchecked(seed*31+ch);
        var random=new System.Random(seed);
        var deck=new List<int>{0,1,2,3,4,5,6,7};
        var draws=new int[3];
        for(int i=0;i<3;i++){int j=random.Next(deck.Count);draws[i]=deck[j];deck.RemoveAt(j);}
        return draws;
    }
    internal sealed class RewardOffer{
        readonly Expedition state;
        readonly bool boss;
        readonly int index,stamp;
        internal readonly int[] cards;
        internal bool CanRewrite(){return DraftReady&&state==Run&&stamp<CampaignDay&&state.InkDay==stamp&&Built(25)&&Valid(Run,RewardReady,CampaignDay,cards[0]);}
        internal void Rewrite(){
            if(!CanRewrite())return;
            Spend(0);state.InkDay=CampaignDay;state.InkBoss=boss;state.InkClaim=index;
            state.InkOld=(int[])cards.Clone();state.Dirty=true;
        }
        internal RewardOffer(Expedition run,bool isBoss,int day){
            state=run;stamp=run.InkDay;boss=isBoss;index=isBoss?run.BossClaims:day;
            cards=DrawCards(run.Run,isBoss?unchecked(731+index*7919):index);
        }
        internal bool Valid(Expedition run,bool isBoss,int day,int card){
            return state!=null&&state==run&&stamp==run.InkDay&&boss==isBoss&&Array.IndexOf(cards,card)>=0&&
                (boss?index==run.BossClaims&&index<run.BossWins:day>=2&&day==index&&run.LastDraftDay<day);
        }
        internal bool Apply(Expedition run,bool isBoss,int day,int card){
            if(!Valid(run,isBoss,day,card))return false;
            if(boss){state.BossPicks[card]++;state.BossClaims++;}
            else{state.Picks[card]++;state.LastDraftDay=day;}
            state.Dirty=true;
            return true;
        }
        internal void Choose(int card){
            if(!DraftReady||!Valid(Run,RewardReady,CampaignDay,card))
                throw new InvalidOperationException(UCText.Pick("Reopen rewards.","Znovu otevři odměny."));
            Spend(0);
            if(card>=6){
                var pool=card==6?TripRelics():DraftItems();
                if(pool.Count==0)throw new InvalidOperationException(UCText.Pick("Reopen rewards.","Znovu otevři odměny."));
                var key=pool[waveRandom.Next(pool.Count)];
                if(card==6){
                    if(RelicManager.Instance.AddRelic(key)==null)throw new InvalidOperationException(UCText.Pick("Relic unavailable","Relikvie nedostupná"));
                }else ItemManager.Instance.SpawnDragItem(key,RaceManager.Instance.GetCastlePosition()+Vector2.down,false);
                Apply(state,boss,index,card);
            }else WithVitals(delegate{Apply(Run,RewardReady,CampaignDay,card);});
        }
    }
    static List<string> DraftItems(){
        var a=AddressablesManager.Instance;
        if(a==null||ItemManager.Instance==null||RaceManager.Instance==null)return new List<string>();
        var items=a.GetAllItems();
        return a.GetAllItemIdentifiers().FindAll(x=>!string.IsNullOrEmpty(x)&&items.ContainsKey(x)&&items[x]!=null);
    }
    internal static RewardOffer Offer(){
        var offer=new RewardOffer(Run,RewardReady,CampaignDay);
        for(int i=0;i<offer.cards.Length;i++){
            int id=offer.cards[i];
            if((id==6&&!CanHuntRelic())||(id==7&&DraftItems().Count==0)){
                for(int j=0;j<6;j++)if(Array.IndexOf(offer.cards,j)<0){offer.cards[i]=j;break;}
            }
        }
        if(Run.InkOld!=null&&Run.InkDay==CampaignDay&&Run.InkBoss==RewardReady&&Run.InkClaim==(RewardReady?Run.BossClaims:CampaignDay)){
            var fresh=RewriteCards(Run.InkOld,CampaignDay,CanHuntRelic(),DraftItems().Count>0);
            Array.Copy(fresh,offer.cards,3);
        }
        return offer;
    }
    static int[] RewriteCards(int[] old,int day,bool relic,bool item){
        var pool=new List<int>();
        for(int i=0;i<8;i++)if(Array.IndexOf(old,i)<0&&(i!=6||relic)&&(i!=7||item))pool.Add(i);
        var random=new System.Random(day);int[] result=new int[3];
        for(int i=0;i<3;i++){int j=random.Next(pool.Count);result[i]=pool[j];pool.RemoveAt(j);}
        return result;
    }
#if UC_LOCAL_TEST
    internal static void PickCard(int card){Offer().Choose(card);}
#endif
    static readonly int[] PercentPerCard={15,12,10,8,20,20};
    internal static long RewardPercent(int card,long count){return count*PercentPerCard[card];}
    static float StackedFactor(int card,int count){return 1f+RewardPercent(card,count)/100f;}
    static float RewardFactor(int card){return StackedFactor(card,Cards(card));}
    static int ActiveCards(CampaignProfile profile,Expedition state,int n,bool campaign){
        if(state==null)return 0;
        long total=profile.HasMode("Roguelike Draft")?state.Picks[n]:0;
        if(campaign&&profile.HasMode("Boss Rush"))total+=state.BossPicks[n];
        return (int)Math.Min(int.MaxValue,total);
    }
    internal static int Cards(int n){return ActiveCards(Current,Run,n,CustomRun);}
    // Stable across save/load. Do not advance the game's random generator when reading stats.
    internal static int DailyRoll(UnitBase u)
    {
        if(!Current.HasMode("Randomizer")||Run==null||Run.Run==null||!CustomRun||u==null)return -1;
        unchecked{
            uint h=2166136261u;
            foreach(char c in Run.Run)h=(h^c)*16777619u;
            h=(h^(uint)u.GetIdentifier())*16777619u;
            h=(h^(uint)CampaignDay)*16777619u;
            h^=h>>16;h*=2246822519u;h^=h>>13;
            return (int)(h%27);
        }
    }
    static void ModeStat(Entity actor,string kind,ref float value)
    {
        MonsterBase mob=actor as MonsterBase;
        if(mob!=null){
            if(!CustomRun)return;
            if(Rush&&mob is Boss){
                if(kind=="armor")value+=Current.Read("Bosses.rushArmor",TypeKey(mob));
                if(RushStyle==2&&Run!=null&&(kind=="hp"||kind=="damage"))value*=1+Run.BossWins*(kind=="hp"?.12f:.06f);
                if(kind=="damage"&&Current.Read("enrage")>0&&mob.GetHealth()!=null){
                    var h=mob.GetHealth();
                    float max=h.GetMaxHealth();
                    if(max>0)value*=1+Current.Read("enrage")*.01f*(1-Mathf.Clamp01(h.GetHitpoints()/max));
                }
            }
            if(Current.HasMode("Hardcore")){
                if(kind=="damage")value*=1.6f;
                if(kind=="hp")value*=1.5f;
            }
            if(Run!=null&&Current.HasMode("Endless Kingdom")&&(kind=="hp"||kind=="damage"))
                value*=1+Run.ExtraWeeks*(kind=="hp"?.45f:.2f);
            return;
        }
        if(Current.HasMode("Randomizer")){
            int roll=DailyRoll(actor as UnitBase);
            if(roll>=0){
                switch(roll/9){
                    case 0:if(kind=="damage")value*=1.35f;if(kind=="cooldown")value*=1.2f;break;
                    case 1:if(kind=="damage")value*=.8f;if(kind=="cooldown")value*=.7f;break;
                    case 2:if(kind=="range")value*=1.3f;if(kind=="damage")value*=.9f;break;
                }
            }
        }
        if(kind=="hp")value*=RewardFactor(0);
        if(kind=="damage")value*=RewardFactor(1);
        if(kind=="cooldown")value/=RewardFactor(2);
        if(kind=="range")value*=RewardFactor(3);
    }
    static int poolRevision=-1;
    static AddressablesManager poolSource;
    static readonly List<Monster> candidates=new List<Monster>();
    static bool Eligible(string key)
    {return !Current.Excluded.Contains(key)&&(Current.Allowed.Count==0||Current.Allowed.Contains(key));}
    sealed class RushEncounter{
        internal bool Ambushed;
        internal int Seconds;
        internal int Advance(bool phase,float hp,float max,int interval){
            if(hp<=0||max<=0)return 0;
            if(phase&&!Ambushed&&hp<max*.5f){
                Ambushed=true;Seconds=0;return 2;
            }
            if(interval<=0){Seconds=0;return 0;}
            if(++Seconds<interval)return 0;
            Seconds=0;return 1;
        }
    }
    static readonly ConditionalWeakTable<Boss,RushEncounter> rushEncounters=new ConditionalWeakTable<Boss,RushEncounter>();
    static float RushHealth(float hp,float max,float rate){
        return hp<=0||hp>=max||rate<=0?hp:Math.Min(max,hp+max*rate*.01f);
    }
    static void RushTick(){
        if(!Rush||Run==null||CombatManager.Instance==null||BossSpawner.Instance==null||BossSpawner.Instance.enabled||
            DaytimeManager.Instance.IsLoading()||DaytimeManager.Instance.IsNight()||Time.deltaTime<=0||
            (OverlayManager.Instance!=null&&OverlayManager.Instance.IsOpen())||
            (PauseMenuManger.Instance!=null&&PauseMenuManger.Instance.InMenu()))return;
        var enemies=CombatManager.Instance.GetAllMonsters();
        for(int i=enemies.Count-1;i>=0;i--){
            Boss boss=enemies[i] as Boss;
            if(boss==null)continue;
            var h=boss.GetHealth();if(h==null||!h.IsAlive())continue;
            string key=TypeKey(boss);
            float hp=h.GetHitpoints(),max=h.GetMaxHealth();
            var encounter=rushEncounters.GetValue(boss,delegate(Boss b){return new RushEncounter();});
            int count=encounter.Advance(Current.Read("Bosses.rushPhase",key)>0,hp,max,(int)Current.Read("Bosses.rushSummon",key));
            float healed=RushHealth(hp,max,Current.Read("Bosses.rushHeal",key));
            if(healed>hp)h.SetHitPoints(healed);
            if(count==0||MonsterSpawner.Instance==null||!PreparePool()||candidates.Count==0)continue;
            var spawn=AccessTools.Method(typeof(MonsterSpawner),"SpawnMonster",new[]{typeof(Monster),typeof(int),typeof(Vector3)});
            if(spawn==null)continue;
            for(int j=0;j<count;j++){
                Monster pick=candidates[waveRandom.Next(candidates.Count)];
                if(pick!=null)spawn.Invoke(MonsterSpawner.Instance,new object[]{pick,Math.Max(1,boss.GetLevel()),boss.transform.position});
            }
        }
    }
    static bool PreparePool(){
        var source=AddressablesManager.Instance;if(source==null)return false;
        if(poolRevision!=Revision||poolSource!=source){
            candidates.Clear();
            foreach(var pair in source.GetAllMonster()){
                Monster m=pair.Value;
                if(m==null||m is MiniBoss||m.IsBoss()||!Eligible(TypeKey(m)))continue;
                if(m.GetAnimator()!=null&&m.GetMonsterStats()!=null)candidates.Add(m);
            }
            poolSource=source;poolRevision=Revision;
        }
        return true;
    }
    static void SelectMonster(ref Monster __0,ref int __1)
    {
        if(!CustomRun||__0==null||__0 is MiniBoss)return;
        if(Current.HasMode("Endless Kingdom")&&Run!=null)__1+=Math.Min(100,Run.ExtraWeeks*2);
        if(!Current.HasMode("Randomizer")&&Current.Read("randomWaves")==0&&Eligible(TypeKey(__0)))return;
        if(!PreparePool())return;
        if(candidates.Count!=0)__0=candidates[waveRandom.Next(candidates.Count)];
        else UltimateChanges.Self.Session.Status=UCText.Pick("No eligible monsters. Using original wave.","Žádné vhodne monstrum. Pouzita původní vlna.");
    }
    static void Elite(MonsterBase __instance)
    {
        Monster m=__instance as Monster;
        if(m!=null&&CustomRun&&!m.IsEvolved()&&Current.Read("elite")>0&&waveRandom.NextDouble()*100<Current.Read("elite"))m.Evolve();
    }
    static void ModeHooks(Action<Type,string,string,string> hook)
    {
        hook(typeof(DaytimeManager),"StartNewDay","Morning",null);
        hook(typeof(DaytimeManager),"IsBossDay",null,"BossDay");
        hook(typeof(SuperFantasyKingdom.UI.UIBossPanel),"OnBossSpawn",null,"BossPanelReady");
        hook(typeof(BossSpawner),"OnDayStart","ResumeDay",null);
        hook(typeof(BossSpawner),"SpawnBoss","BossIndex","RememberBoss");
        hook(typeof(CombatManager),"BossDeathAfter",null,"AfterBoss");
        hook(typeof(CombatManager),"GetRevivals",null,"Revivals");
        hook(typeof(ResourceManager),"IsEverythingFree",null,"Free");
        hook(typeof(MonsterSpawner),"SpawnMonster","SelectMonster",null);
        hook(typeof(MonsterBase),"Init",null,"Elite");
    }
}
