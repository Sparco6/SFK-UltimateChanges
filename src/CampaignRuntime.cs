using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;
using SuperFantasyKingdom.Spawner;
using SuperFantasyKingdom.Projectile;

internal static partial class CampaignRules
{
    // Weak keys allow Unity to recycle or dispose actors without a permanent registry.
    sealed class Binding
    {
        internal Entity Owner;
        internal string Key,Kind,Target;
        internal int Revision=-1;
        internal float Setting;
    }
    static readonly ConditionalWeakTable<Stat,Binding> bindings=new ConditionalWeakTable<Stat,Binding>();
    static readonly ConditionalWeakTable<ResourceStorage,Building> stores=new ConditionalWeakTable<ResourceStorage,Building>();
    static readonly HashSet<string> seenMonsters=new HashSet<string>();
    internal static IEnumerable<string> MonsterTypes{get{return seenMonsters;}}
    internal static string BuildingKey(Building b){return "building/"+b.GetBuildingType();}
    internal static string TypeKey(Entity actor){return "entity/"+actor.GetEntityIdentifier();}
    static void Register(Entity __instance)
    {
        UnitBase unit=__instance as UnitBase;
        MonsterBase mob=__instance as MonsterBase;
        if(unit==null&&mob==null)return;
        Stats s=__instance.GetStats();if(s==null)return;
        string group=unit!=null?(unit.IsHero()?"Heroes":"Units"):(mob.IsBoss()?"Bosses":"Enemies");
        string target=TypeKey(__instance);
        if(mob!=null){seenMonsters.Add(target);rolled.Remove(mob);windows.Remove(mob);if(mob is Boss)rushEncounters.Remove((Boss)mob);}
        Action<Stat,string> bind=delegate(Stat stat,string kind){
            if(stat==null)return;
            bindings.Remove(stat);
            bindings.Add(stat,new Binding{Owner=__instance,Target=target,Kind=kind,Key=group+"."+kind});
        };
        // Health is constructed before Entity.Init. Preserve the existing fractions
        // across the first stat binding without healing wounded or revived actors.
        var health=__instance.GetHealth();
        var before=health is Health&&health.IsAlive()?new VitalSnapshot(__instance):default(VitalSnapshot);
        bind(s.damage,"damage");bind(s.maxHealth,"hp");bind(s.maxShield,"shield");
        before.Restore(false);
        bind(s.physicalDefense,"armor");bind(s.magicalDefense,"resist");bind(s.critChance,"crit");
        bind(s.knockbackMultiplier,"knockback");
        if(mob!=null){bind(mob.GetMonsterStats().moveSpeed,"speed");return;}
        bind(s.speedMultiplier,"speed");
        UnitStats u=unit.GetUnitStats();
        bind(u.cooldownMultiplier,"cooldown");bind(u.rangeMultiplier,"range");
        bind(u.areaMultiplier,"area");bind(u.durationMultiplier,"duration");
        bind(u.amount,"amount");bind(u.maxHits,"hits");
    }
    // DamageLibrary copies raw base values and modifiers for each attack.
    // Share the rule binding so the copy applies the modifier exactly once.
    static void BindAttack(DamageLibrary __instance,StatContainer __0){
        LinkAttackStat(__0.damage,__instance.damage);
        LinkAttackStat(__0.critChance,__instance.critChance);
        LinkAttackStat(__0.knockbackMultiplier,__instance.knockbackMultiplier);
    }
    static void LinkAttackStat(Stat source,Stat copy){
        Binding binding;
        if(source==null||copy==null||ReferenceEquals(source,copy)||!bindings.TryGetValue(source,out binding))return;
        bindings.Remove(copy);
        bindings.Add(copy,binding);
    }
    static void StoreInit(Building __instance)
    {
        ResourceStorage s=__instance.GetStorage();if(s==null)return;
        stores.Remove(s);stores.Add(s,__instance);
    }
    internal static void StatResult(Stat stat,ref float value)
    {
        Binding b;
        if(!bindings.TryGetValue(stat,out b)||b.Owner==null)return;
        if(b.Revision!=Revision){b.Setting=Current.Read(b.Key,b.Target);b.Revision=Revision;}
        switch(b.Kind){
            case "amount":case "hits":value+=b.Setting;break;
            case "crit":value+=b.Setting*.01f;break;
            default:value*=b.Setting;break;
        }
        ModeStat(b.Owner,b.Kind,ref value);
        ApplyProgress(b.Owner,b.Kind,ref value);
        if(b.Owner is UnitBase&&b.Kind=="damage"&&Run!=null)value*=1+.05f*Run.Laurels+(Run.BlessDay>0&&Run.BlessDay==CampaignDay?.15f:0);
    }
    static partial void ApplyProgress(Entity actor,string kind,ref float value);
    static int Scaled(int v,float factor)
    {
        if(factor==1||v<=0)return v;
        return factor==0?0:Mathf.Max(1,Mathf.RoundToInt(Mathf.Min(1000000000f,v*factor)));
    }
    static float UnitSetting(UnitBase u,string suffix)
    {
        return Current.Read((u.IsHero()?"Heroes":"Units")+suffix,TypeKey(u));
    }
    internal static int Tactic(UnitBase u){
        int order;
        return Run!=null&&u!=null&&Run.Tactics.TryGetValue(u.GetIdentifier(),out order)?order:0;
    }
    static int AllyPriority(int order,float hp,float max){
        if(order==1)return (int)TargetingMode.Nearest;
        if(order==2)return (int)TargetingMode.LeastHealth;
        if(order!=3||max<=0||hp<=0)return -1;
        if(hp<=max*.35f)return (int)TargetingMode.Nearest;
        if(hp<=max*.7f)return (int)TargetingMode.LeastHealth;
        return (int)TargetingMode.Strongest;
    }
    static void Aim(Ability __instance,ref TargetingMode __result)
    {
        if(__result==TargetingMode.Fixed||__result==TargetingMode.Special||__result==TargetingMode.Status)return;
        UnitBase u=__instance.GetUnitBase();
        if(u==null)return;
        int choice=(int)UnitSetting(u,".target");
        if(choice>=0){__result=(TargetingMode)choice;return;}
        if((int)__result<0||(int)__result>6||Run==null||Run.Tactics.Count==0)return;
        int order=Tactic(u);
        if(order==0||Companion(u)==null)return;
        var health=u.GetHealth();
        if(health==null)return;
        int priority=AllyPriority(order,health.GetHitpoints(),health.GetMaxHealth());
        if(priority>=0)__result=(TargetingMode)priority;
    }
    static void RecruitCost(UnitBase __instance,ref int __result)
    {
        __result=Scaled(__result,UnitSetting(__instance,".cost"));
    }
    static void ScaleVelocity(ProjectileBase projectile,ref float speed)
    {
        if(projectile==null||Current.Values.Count==0&&Current.Overrides.Count==0)return;
        var unit=projectile.GetOriginEntity() as UnitBase;
        if(unit!=null)speed*=UnitSetting(unit,".velocity");
    }
    static void Velocity(ProjectileBase ___projectile,ref float __result){ScaleVelocity(___projectile,ref __result);}
    static void ScriptVelocity(ProjectileS ___m_Projectile,ref float __result){ScaleVelocity(___m_Projectile,ref __result);}
    static int[] ExperienceTable(string field)
    {
        return (int[])AccessTools.Field(typeof(Helper),field).GetValue(null);
    }
    static class Thresholds
    {
        internal static readonly int[] Units=ExperienceTable("m_ExperienceRequiredUnit");
        internal static readonly int[] Heroes=ExperienceTable("m_ExperienceRequiredHero");
    }
    internal static int[] Table(UnitBase unit){return unit.IsHero()?Thresholds.Heroes:Thresholds.Units;}
    // The final entry is an overflow sentinel. Reaching it sends native level lookup back to level ten.
    internal static int LevelFloor(int[] table,int level){
        if(level<1||level>table.Length)throw new ArgumentOutOfRangeException("level");
        return level==1?0:table[level-2];
    }
    internal static int SplitExperience(int previous,int award,int ceiling,out int excess)
    {
        long room=Math.Max(0L,(long)ceiling-previous);
        int applied=(int)Math.Min(room,award);
        excess=award-applied;
        return applied;
    }
    static void Gain(UnitBase __instance,ref int __0,out int __state)
    {
        __state=0;
        if(__0<=0)return;
        float rate=UnitSetting(__instance,".xp");
        int cap=(int)Current.Read("levelCap",TypeKey(__instance));
        if(!__instance.IsHero()&&Law(Drill)&&rate>0){__0+=Quarter(Run.TrainingRemainder,__instance.GetIdentifier(),__0);Run.Dirty=true;}
        if(rate==1&&cap==0)return;
        int award=Scaled(__0,rate);
        int[] table=Table(__instance);
        bool mastery=Run!=null&&cap>table.Length;
        int ceiling=mastery?table[table.Length-2]:table[table.Length-1]-1;
        int excess;
        __0=SplitExperience(__instance.GetExperience(),award,ceiling,out excess);
        if(mastery)__state=excess;
    }
    static void Price(UnitBase __0,ref ResourceAmount __result)
    {
        if(__0==null||__result.amount<=0||__result.amount==999)return;
        float f=Current.Read("upgradeCost",TypeKey(__0));
        if(CustomRun&&Current.HasMode("Survival Economy"))f*=1.5f;
        if(f!=1)__result=new ResourceAmount(__result.type,Scaled(__result.amount,f));
    }
    static void Speed(ref float __result){__result*=Current.Read("workerSpeed")*RewardFactor(4);}
    static float ProductionRate(BuildingResource owner){
        float speed=Current.Read("production",BuildingKey(owner))*RewardFactor(5)*(Law(Industry)?1.25f:1f);
        return CustomRun&&Current.HasMode("Survival Economy")?speed*.65f:speed;
    }
    static void Duration(BuildingResource __instance,ref float __result)
    {
        float speed=ProductionRate(__instance);
        if(speed!=1&&__result>0)__result=Mathf.Max(.01f,__result/speed);
    }
    static float QueueElapsed(float elapsed,float rate,float remaining){
        if(elapsed<=0||rate==1)return elapsed;
        float step=elapsed*rate;
        // The native queue completes only when the timer becomes strictly negative.
        return step==remaining&&remaining>0?step+Math.Max(.000001f,step*.000001f):step;
    }
    static float DemandDelta(float elapsed,BuildingDemand owner,float remaining){
        return QueueElapsed(elapsed,ProductionRate(owner)*(UltimateChanges.QuickProduction?10f:1f),remaining);
    }
    static IEnumerable<CodeInstruction> DemandClock(IEnumerable<CodeInstruction> code){
        var timer=AccessTools.Field(typeof(BuildingDemand),"WaitTimer");
        var delta=AccessTools.PropertyGetter(typeof(Time),"deltaTime");
        var adjust=AccessTools.Method(typeof(CampaignRules),"DemandDelta");
        CodeInstruction prior=null;
        foreach(var op in code){
            yield return op;
            if(prior!=null&&prior.LoadsField(timer)&&op.Calls(delta)){
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Ldfld,timer);
                yield return new CodeInstruction(OpCodes.Call,adjust);
            }
            prior=op;
        }
    }
    static void Yield(BuildingResource __instance,ref int __result)
    {__result=Scaled(__result,Current.Read("yield",BuildingKey(__instance)));}
    static readonly Dictionary<ResourceType,string> storageKeys=new Dictionary<ResourceType,string>();
    static readonly ConditionalWeakTable<ResourceStorage,object> castleLinked=new ConditionalWeakTable<ResourceStorage,object>();
    static void LinkStorage(ResourceStorage __instance,bool ___scaleWithBase){
        castleLinked.Remove(__instance);
        if(___scaleWithBase)castleLinked.Add(__instance,new object());
    }
    static int CastleFactor(int tier,bool linked){
        return linked&&tier==1?2:linked&&tier==2?4:1;
    }
    static int CapacityFor(ResourceStorage storage,ResourceType type,int original)
    {
        if(original<=0)return original;
        Building b;
        string id=null,key;
        float rate=1;
        if(stores.TryGetValue(storage,out b)&&b!=null){
            id=BuildingKey(b);
            if(District(b as BuildingCity)==Warehouse)rate=2;
        }
        if(Run!=null&&Run.CastleStorageTier>0&&CityManager.Instance!=null){
            var castle=CityManager.Instance.GetCastle();
            object marker;
            if(castle!=null&&castle.GetUpgradeAmount()==3)
                rate*=CastleFactor(Run.CastleStorageTier,castle.GetStorage()==storage||castleLinked.TryGetValue(storage,out marker));
        }
        rate*=Current.Read("storage",id);
        if(storageKeys.TryGetValue(type,out key))rate*=Current.Read(key,id);
        return Scaled(original,rate);
    }
    static void Storage(ResourceStorage __instance,ResourceType __0,ref int __result)
    {
        __result=CapacityFor(__instance,__0,__result);
    }
    static void Space(ResourceStorage __instance,ResourceType __0,int[] ___m_Storage,ref int __result)
    {
        // Preserve the game's choice of real or reserved quantity, including overfilled stores.
        int original=___m_Storage[(int)__0];
        __result+=CapacityFor(__instance,__0,original)-original;
    }
    static void StorageDisplay(ResourceStorage __instance,ref int[] __result)
    {
        if(__result==null)return;
        int[] changed=null;
        for(int i=0;i<__result.Length;i++){
            int size=CapacityFor(__instance,(ResourceType)i,__result[i]);
            if(size==__result[i])continue;
            if(changed==null)changed=(int[])__result.Clone();
            changed[i]=size;
        }
        if(changed!=null)__result=changed;
    }
    static CraftingRecipe AdjustRecipe(CraftingRecipe recipe,BuildingCrafting owner)
    {
        string id=BuildingKey(owner);
        return ScaleRecipe(recipe,Current.Read("recipeInput",id),owner is BuildingItemMaker?1:Current.Read("recipeOutput",id));
    }
    static CraftingRecipe ScaleRecipe(CraftingRecipe recipe,float input,float output){
        if(input!=1&&recipe.ingredients!=null){
            recipe.ingredients=(ResourceAmount[])recipe.ingredients.Clone();
            for(int i=0;i<recipe.ingredients.Length;i++){
                var material=recipe.ingredients[i];
                recipe.ingredients[i]=new ResourceAmount(material.type,Scaled(material.amount,input));
            }
        }
        if(output!=1){
            int basis=recipe.product==ResourceType.Coins?3:recipe.product==ResourceType.Shards?1:recipe.amount;
            recipe.amount=Scaled(basis,output);
        }
        return recipe;
    }
    static void RecipeList(BuildingCrafting __instance,ref List<CraftingRecipe> __result)
    {
        if(__result==null)return;
        string id=BuildingKey(__instance);
        if(Current.Read("recipeInput",id)==1&&Current.Read("recipeOutput",id)==1)return;
        var copy=new List<CraftingRecipe>(__result.Count);
        foreach(var recipe in __result)copy.Add(AdjustRecipe(recipe,__instance));
        __result=copy;
    }
    static void RecipeDrop(DroppedShardSpawner spawner,Vector3 position,int amount,ResourceType type,bool onScreen,BuildingCrafting owner){
        spawner.Spawn(position,Scaled(amount,Current.Read("recipeOutput",BuildingKey(owner))),type,onScreen);
    }
    static IEnumerable<CodeInstruction> RecipeIL(IEnumerable<CodeInstruction> instructions)
    {
        var item=AccessTools.PropertyGetter(typeof(List<CraftingRecipe>),"Item");
        var adjust=AccessTools.Method(typeof(CampaignRules),"AdjustRecipe");
        var drop=AccessTools.Method(typeof(DroppedShardSpawner),"Spawn",new[]{typeof(Vector3),typeof(int),typeof(ResourceType),typeof(bool)});
        var replacement=AccessTools.Method(typeof(CampaignRules),"RecipeDrop");
        foreach(var op in instructions){
            if(drop!=null&&op.Calls(drop)){
                var owner=new CodeInstruction(OpCodes.Ldarg_0);
                owner.labels.AddRange(op.labels);
                yield return owner;
                yield return new CodeInstruction(OpCodes.Call,replacement);
                continue;
            }
            yield return op;
            if(!op.Calls(item))continue;
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return new CodeInstruction(OpCodes.Call,adjust);
        }
    }
    static void Workplace(BuildingCity __instance,ref int __result)
    {
        if(__result>0)__result+=(int)Current.Read("workers",BuildingKey(__instance));
    }
    static void Faith(ref int __0){__0=Scaled(__0,Current.Read("faith"));}
    static void Mood(ref int __0){__0=Mathf.RoundToInt(__0*Current.Read("mood"));}
    static void Productivity(ref float __result){__result*=Current.Read("productivity");}
    static void Population(ref int ___m_MonstersToSpawn)
    {
        float factor=Current.Read("population");
        if(Current.HasMode("Horde Mode"))factor*=3;
        if(Run!=null&&Run.PortalDay>0&&Run.PortalDay==CampaignDay&&___m_MonstersToSpawn>0){
            factor*=1.5f+.25f*Run.PortalTier;Run.PortalStarted=true;Run.Dirty=true;
        }
        ___m_MonstersToSpawn=Scaled(___m_MonstersToSpawn,factor);
    }
    static void Interval(ref float ___m_SpawnTimer)
    {
        float f=Current.Read("interval");
        if(f!=1&&___m_SpawnTimer>Time.time)
            ___m_SpawnTimer=Time.time+Mathf.Max(.075f,(___m_SpawnTimer-Time.time)*f);
    }
    static void Evolution(ref float ___m_EvolutionChance,out float __state)
    {
        __state=___m_EvolutionChance;
        float chance=Current.Read("evolution");
        if(chance>=0)___m_EvolutionChance=chance*.01f;
    }
    static void RestoreEvolution(ref float ___m_EvolutionChance,float __state){___m_EvolutionChance=__state;}
    // Only the countdown in DaytimeManager.Update uses this delta.
    static float ClockDelta()
    {
        DaytimeManager d=DaytimeManager.Instance;
        if(repeatBoss)return 0;
        return Time.deltaTime*(d==null||d.IsLoading()?1:Current.Read(d.IsNight()?"nightSpeed":"daySpeed"));
    }
    static IEnumerable<CodeInstruction> ClockIL(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo get=AccessTools.PropertyGetter(typeof(Time),"deltaTime");
        foreach(var i in instructions){
            if(i.Calls(get))i.operand=AccessTools.Method(typeof(CampaignRules),"ClockDelta");
            yield return i;
        }
    }
    // Snapshot once around a rule change. Never refill a wounded unit just because its maximum changed.
    struct VitalSnapshot
    {
        readonly Entity actor;
        readonly float hp,shield,hpFraction,shieldFraction;
        internal VitalSnapshot(Entity entity){
            actor=entity;
            var health=entity.GetHealth();
            hp=health.GetMaxHealth();shield=health.GetMaxShield();
            hpFraction=hp!=0?Mathf.Clamp01(health.GetHealthPercentageAbs()):0;
            shieldFraction=shield>0?Mathf.Clamp01(health.GetShieldPercentageAbs()):0;
        }
        internal void Restore(bool evolution){
            if(actor==null)return;
            var health=actor.GetHealth();
            if(health==null||!health.IsAlive())return;
            float max=health.GetMaxHealth(),barrier=health.GetMaxShield();
            // Mana uses a negative maximum. The native percentage setter keeps its sign.
            if(hp!=max&&((hp>0&&max>0)||(hp<0&&max<0))){
                float fraction=evolution?EvolutionFraction(hp,max,hpFraction):hpFraction;
                health.SetHealthPercentage(fraction);
                AccessTools.Method(typeof(Health),"HealthPctChanged").Invoke(health,new object[]{fraction});
            }
            if(shield>0&&barrier>=0&&shield!=barrier){
                health.SetShieldPercentage(shieldFraction);
                AccessTools.Method(typeof(Health),"ShieldPercentChanged").Invoke(health,new object[]{barrier>0?shieldFraction:0f});
            }
        }
    }
    static float EvolutionFraction(float oldMax,float newMax,float fraction){
        if(oldMax<0&&newMax<0){oldMax=-oldMax;newMax=-newMax;}
        if(fraction<=0||oldMax<=0||newMax<=oldMax)return fraction;
        return 1f-(1f-fraction)*oldMax/newMax;
    }
    static void WithVitals(Action change,Entity single=null,bool evolution=false)
    {
        var before=new List<VitalSnapshot>();
        Action<Entity> record=delegate(Entity entity){
            if(entity!=null&&entity.GetHealth() is Health&&entity.GetHealth().IsAlive())before.Add(new VitalSnapshot(entity));
        };
        if(single!=null)record(single);
        else if(CustomRun&&!DaytimeManager.Instance.IsLoading()){
            if(UnitManager.Instance!=null)foreach(var unit in UnitManager.Instance.GetAllUnits())record(unit);
            if(CombatManager.Instance!=null)foreach(var enemy in CombatManager.Instance.GetAllMonsters())record(enemy);
        }
        change();
        foreach(var old in before)old.Restore(evolution);
    }
    static float lastRegen;
    internal static void Tick(bool dashboard)
    {
#if UC_STAT_CHECK
        CheckLiveStats();
#endif
        WaveTick(dashboard);
        TalentTick();
        if(Time.time<=lastRegen)return;
        lastRegen=Time.time+1;
        DistrictTick();
        LawTick();CourtTick();GrandTick();
        if(!dashboard)RushTick();
        if(UnitManager.Instance==null||DaytimeManager.Instance==null||DaytimeManager.Instance.IsLoading())return;
        CheckAllySkins();
        if(Current.Overrides.Count==0&&Current.Read("Heroes.regen")==0&&Current.Read("Units.regen")==0)return;
        foreach(UnitBase unit in UnitManager.Instance.GetAllUnits()){
            if(unit==null)continue;
            float amount=Current.Read(unit.IsHero()?"Heroes.regen":"Units.regen",TypeKey(unit));
            if(amount<=0)continue;
            var h=unit.GetHealth();
            if(h!=null&&h.IsAlive()&&h.GetHitpoints()<h.GetMaxHealth())h.SetHitPoints(Mathf.Min(h.GetMaxHealth(),h.GetHitpoints()+amount));
        }
    }
    static HarmonyMethod Patch(string name){return name==null?null:new HarmonyMethod(typeof(CampaignRules),name);}
    internal static void Install(Harmony h)
    {
        Action<Type,string,string,string> hook=delegate(Type type,string method,string before,string after){
            h.Patch(AccessTools.Method(type,method),prefix:Patch(before),postfix:Patch(after));
        };
        hook(typeof(SuperFantasyKingdom.UI.UIUnitDetails),"Init",null,"BluePanel");
        ElementHooks(h);
        h.Patch(AccessTools.Method(typeof(CityManager),"Build",new[]{typeof(BuildingCity),typeof(Vector2),typeof(bool)}),postfix:Patch("ShiftBuiltPlot"));
        hook(typeof(RoadBuilder),"LoadRoads","ExtendHumanRoads",null);
        hook(typeof(RoadBuilder),"AddRoadButtons","ExtendHumanRoads",null);
        WorkerRules(hook);
        hook(typeof(TaxManager),"BeforeMorningStart","MorningIncome",null);
        hook(typeof(BuildingCity),"GetBuildingSize",null,"GrandSize");
        hook(typeof(ResourceManager),"ResourceGenerated",null,"HarvestBonus");
        hook(typeof(SuperFantasyKingdom.UI.UIUnitDetails),"OnMouseEnterRank","UnitProgressTip",null);
        hook(typeof(SuperFantasyKingdom.UI.UIUnitDetails),"OnMouseEnterLevel","UnitProgressTip",null);
        hook(typeof(Ability),"GetTargeting",null,"Aim");
        hook(typeof(UnitBase),"GetCost",null,"RecruitCost");
        hook(typeof(ProjectileMove),"GetVelocity",null,"Velocity");
        hook(typeof(ProjectileSMove),"GetVelocity",null,"ScriptVelocity");
        ModeHooks(hook);
        hook(typeof(SuperFantasyKingdom.TitleScreen.TitleScreenHeroSelectionManager),"CheckCurseButtons",null,"AttachRunSelector");
        hook(typeof(SuperFantasyKingdom.UI.UIOverlayGameOver),"Generate",null,"FinalReport");
        hook(typeof(Entity),"Init",null,"Register");
        h.Patch(AccessTools.Constructor(typeof(DamageLibrary),new[]{typeof(StatContainer),typeof(Entity)}),postfix:Patch("BindAttack"));
        hook(typeof(Entity),"GetName",null,"AllyName");
        hook(typeof(Entity),"GetIcon",null,"AllyIcon");
        hook(typeof(UnitBase),"GetIdleSprites",null,"AllyIdle");
        hook(typeof(SuperFantasyKingdom.Tavern.TavernSaveManager),"Load",null,"ReadTavern");
        hook(typeof(SuperFantasyKingdom.Tavern.TavernUnits),"SetUnit",null,"TavernAppearance");
        hook(typeof(CombatManager),"MonsterDeath","MonsterFell",null);
        hook(typeof(CombatManager),"BossDeath","BossFell",null);
        hook(typeof(UnitManager),"UpgradeUnit",null,"AfterUpgrade");
        hook(typeof(RaceManager),"GetCanBeBuiltMultipleTimes",null,"RepeatPlots");
        hook(typeof(BuildingOutpost),"GetRequiredKingdomLevel",null,"OutpostLevel");
        hook(typeof(SuperFantasyKingdom.UI.UIBuildingOverlayElementUpgrade),"GetCosts",null,"Renovation");
        hook(typeof(WorldManager),"GetEventChanceBonus",null,"Events");
        hook(typeof(WorldManager),"AddGlory","GloryIncome",null);
        hook(typeof(BuildingCity),"GetCost",null,"ConstructionCost");
        hook(typeof(SuperFantasyKingdom.UI.UIOverlayBuildingSelection),"AddBuildingButtons",null,"PlotOpened");
        hook(typeof(BuildingDecoration),"WalkPast","DecorationStart",null);
        hook(typeof(BuildingDecoration),"Start","DecorationStart",null);
        hook(typeof(Building),"OnClick","EnterFacility",null);
        hook(typeof(Building),"GetTitle",null,"FacilityTitle");
        hook(typeof(Building),"GetDescription","DescriptionAvailable","FacilityDescription");
        h.Patch(AccessTools.Method(typeof(OverlayManager),"OverlayVariable",new[]{typeof(Building),typeof(List<SuperFantasyKingdom.UI.UIBuildingOverlayElement>),typeof(string)}),prefix:Patch("CityOptions"));
        hook(typeof(CityManager),"RemoveBuilding","Removed",null);
        hook(typeof(Building),"Init",null,"StoreInit");
        hook(typeof(UnitBase),"AddExperience","Gain","MasteryGain");
        hook(typeof(GameDataManager),"Load","BeginLoad","FinishLoad");
        hook(typeof(GameDataManager),"Magic","LoadRun",null);
        hook(typeof(GameDataManager),"Save",null,"SaveRun");
        h.Patch(AccessTools.Method(typeof(UnitManager),"GetUpgradeCost",new[]{typeof(UnitBase)}),postfix:Patch("Price"));
        hook(typeof(Worker),"GetMoveSpeed",null,"Speed");
        hook(typeof(Carrier),"GetMoveSpeed",null,"CarrierSpeed");
        hook(typeof(BuildingResource),"GetTimer",null,"Duration");
        hook(typeof(BuildingResource),"GetAmount",null,"Yield");
        hook(typeof(ResourceStorage),"Init",null,"LinkStorage");
        hook(typeof(ResourceStorage),"GetStorageSpace",null,"Storage");
        hook(typeof(ResourceStorage),"SpaceForResource",null,"Space");
        hook(typeof(ResourceStorage),"GetStorageSpaces",null,"StorageDisplay");
        h.Patch(AccessTools.DeclaredMethod(typeof(BuildingDemand),"Update"),transpiler:Patch("DemandClock"));
        hook(typeof(BuildingCrafting),"GetCraftingRecipes",null,"RecipeList");
        foreach(var method in AccessTools.GetDeclaredMethods(typeof(BuildingCrafting))){
            switch(method.Name){
                case "CanCraft":case "Craft":case "StartCrafting":case "DoCrafting":
                case "ClearDefaultRecipe":case "CreateJobs":case "RegisterJobSupplier":case "SelectRecipe":case "CanAcceptWorker":
                    h.Patch(method,transpiler:Patch("RecipeIL"));break;
            }
        }
        hook(typeof(BuildingCity),"GetMaxWorkers",null,"Workplace");
        hook(typeof(FaithManager),"AddFaith","Faith",null);
        hook(typeof(FaithManager),"GetProductivity",null,"Productivity");
        hook(typeof(HappinessManager),"AddToHappiness","Mood",null);
        hook(typeof(MonsterSpawner),"SetMonstersToSpawn",null,"Population");
        hook(typeof(MonsterSpawner),"SpawnMonster",null,"Interval");
        h.Patch(AccessTools.Method(typeof(MonsterSpawner),"SpawnMonster"),prefix:Patch("Evolution"),finalizer:Patch("RestoreEvolution"));
        h.Patch(AccessTools.Method(typeof(DaytimeManager),"Update"),transpiler:Patch("ClockIL"));
    }
}







internal static partial class CampaignRules
{
    static string ProgressSummary(Veteran veteran,int cap,int mastery,int mutation,int order,bool cs){
        var rows=new List<string>();
        if(veteran!=null&&veteran.Ranks>0){
            string[] paths=RankPaths;
            string[] labels={"Strážce","Berserk","Paladin","Hraničář","Odstřelovač","Elementalista","Pyromant","Ledový mág","Bouřkový mág","Vrah","Krotitel","Inženýr","Nekromant","Krvavý mág","Druid","Vyvolávač"};
            int i=Array.IndexOf(paths,veteran.Path);
            if(i>=0){
                string name=cs?labels[i]:paths[i];
                rows.Add(name+"  "+RankLabel(veteran.Ranks,cap,cs));
                int beat=BeatLength(veteran.Path);
                if(cap!=0&&beat>0){
                    string effect=beat==3?(cs?"Omráčení":"Stun"):(cs?"Jed":"Poison");
                    rows.Add(effect+"  "+veteran.Rhythm+" / "+beat);
                }
            }
        }
        if(mastery>0)rows.Add((cs?"Mistrovství  ":"Mastery  ")+mastery);
        if(mutation>=0){
            rows.Add((cs?"Mutace  ":"Mutation  ")+mutation+" / 10");
            if(order>0&&order<=3)rows.Add((cs?new[]{"","Obránce","Lovec","Přizpůsobivý"}:new[]{"","Defender","Hunter","Adaptive"})[order]);
        }
        return string.Join("\n",rows.ToArray());
    }
    static bool UnitProgressTip(SuperFantasyKingdom.UI.UIUnitDetails __instance,MethodBase __originalMethod,
        UnityEngine.Localization.LocalizedString ___stringRank,UnityEngine.Localization.LocalizedString ___stringLevel){
        if(Run==null||!CustomRun||TooltipManager.Instance==null)return true;
        try{
            var unit=AccessTools.Method(typeof(SuperFantasyKingdom.UI.UIUnitDetails),"GetUnit").Invoke(__instance,null) as UnitBase;
            if(unit==null||!unit.Exists()||UnitManager.Instance==null)return true;
            bool present=false;
            foreach(var member in UnitManager.Instance.GetAllUnits())if(member==unit){present=true;break;}
            if(!present)return true;
            var v=Record(unit);
            bool ally=Companion(unit)!=null;
            var gear=unit.GetItems();
            string bonuses=GearSummary(gear==null?0:gear.Count,Current.Read("itemDamage"),Current.Read("itemArmor"),UCText.Czech);
            int cap=(int)Current.Read("levelCap",TypeKey(unit)),native=Table(unit).Length;
            bool showXP=__originalMethod.Name=="OnMouseEnterLevel"&&cap>native&&unit.GetLevel()>=native;
            if(v==null&&!ally&&bonuses.Length==0&&!showXP)return true;
            string extra=ProgressSummary(v,RankLimit(unit),Mastery(unit,v),ally?Mutation(unit):-1,Tactic(unit),UCText.Czech);
            if(ally)extra+="\n"+AllyVitals(unit,UCText.Czech);
            if(showXP)extra+=(extra.Length>0?"\n":"")+MasteryText(v==null?0:v.Experience,cap,native,UCText.Czech);
            if(bonuses.Length>0)extra+=(extra.Length>0?"\n":"")+bonuses;
            if(extra.Length==0)return true;
            string original=__originalMethod.Name=="OnMouseEnterRank"?___stringRank.GetLocalizedString():___stringLevel.GetLocalizedString(new object[]{unit.GetLevel()});
            var tips=TooltipManager.Instance;
            tips.FollowSelectedElement();
            tips.SetAnchor(TooltipManager.AnchorPresets.TopLeft);
            tips.Display(original+"\n<color=#FFDF7A>"+extra+"</color>",Vector3.zero,true);
            return false;
        }catch(Exception e){UltimateChanges.Self.Report("Unit details: "+e.Message);return true;}
    }
}

internal static partial class CampaignRules {
    static int BlueCost(int gold,int earned){
        return earned<0||earned>=3||gold<=0?0:gold+3*(earned+1);
    }
    static ResourceType BlueMaterial(UnitBase u){
        return u.GetRace()==RaceManager.Instance.GetRace()?u.GetMaterial():ResourceType.Ingot;
    }
    static int BlueQuote(UnitBase u,int earned){
        if(earned>=3||Current.HasMode("Sandbox")||ResourceManager.Instance.IsEverythingFree())return 0;
        var material=BlueMaterial(u);
        int gold=u.GetRace()==RaceManager.Instance.GetRace()?8*UnitManager.Instance.GetUpgradeCost(material):10;
        var price=new ResourceAmount(material,gold);
        Price(u,ref price);
        return BlueCost(price.amount,earned);
    }
    static Sprite blueGlyph;
    static Sprite BlueStar(){
        if(blueGlyph!=null)return blueGlyph;
        var t=new Texture2D(11,11,TextureFormat.RGBA32,false);
        t.filterMode=FilterMode.Point;t.wrapMode=TextureWrapMode.Clamp;
        string[] pixels={".....k.....","....kwk....","....kwk....","kkkkwwwkkkk","kbwwwwwwbbk",".kbwwwbbbk.","..kbbbbbk..","..kbbdbbk..",".kbbdkdbbk.",".kbdk.kdbk.",".kkk...kkk."};
        for(int y=0;y<11;y++)for(int x=0;x<11;x++){
            char c=pixels[y][x];
            t.SetPixel(x,10-y,c=='k'?new Color32(20,21,58,255):c=='w'?new Color32(126,242,255,255):c=='b'?new Color32(26,158,255,255):c=='d'?new Color32(47,65,194,255):new Color32(0,0,0,0));
        }
        t.Apply();return blueGlyph=Sprite.Create(t,new Rect(0,0,11,11),Vector2.one*.5f,11);
    }
    static void BluePanel(SuperFantasyKingdom.UI.UIUnitDetails __instance,UnitBase __0,bool __1,bool __2){
        try{
            var u=__0;
            var sidebar=__instance.transform.Find("Panel/Sidebar");
            if(sidebar==null)return;
            var old=sidebar.Find("UC blue");
            if(old!=null){old.name="old";old.gameObject.SetActive(false);UnityEngine.Object.Destroy(old.gameObject);}
            if(!__1||!__2||!CustomRun||Run==null||u==null||u.IsHero()||!u.Exists()||u.IsDead()||!u.HasRanks()||u.GetRank()!=3||Companion(u)!=null||UnitManager.Instance==null||Array.IndexOf(UnitManager.Instance.GetAllUnits(),u)<0)return;
            var native=sidebar.Find("ButtonContainer");
            if(native==null||native.Find("ButtonLabel")==null||native.Find("Button/Cost")==null)return;
            var panel=UnityEngine.Object.Instantiate(native,sidebar,false);
            panel.name="UC blue";native.gameObject.SetActive(false);
            panel.gameObject.SetActive(true);
            var btn=panel.Find("Button").GetComponent<UnityEngine.UI.Button>();
            btn.onClick=new UnityEngine.UI.Button.ButtonClickedEvent();
            var header=panel.Find("Header/ButtonLabel").GetComponent<TMPro.TMP_Text>();
            var detail=panel.Find("ButtonLabel").GetComponent<TMPro.TMP_Text>();
            header.gameObject.SetActive(true);
            var price=panel.Find("Button/Cost");
            var stars=new UnityEngine.UI.Image[3];
            for(int i=0;i<3;i++){
                var star=new GameObject("Blue "+i,typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
                star.transform.SetParent(header.transform,false);star.sprite=BlueStar();star.raycastTarget=false;
                star.rectTransform.sizeDelta=new Vector2(18,18);star.rectTransform.anchoredPosition=new Vector2((i-1)*21,0);stars[i]=star;
            }
            header.text="";
            detail.gameObject.SetActive(true);
            detail.rectTransform.anchorMin=detail.rectTransform.anchorMax=new Vector2(.5f,0);
            detail.rectTransform.pivot=new Vector2(.5f,1);detail.rectTransform.sizeDelta=new Vector2(170,38);
            detail.rectTransform.anchoredPosition=new Vector2(0,-2);detail.enableAutoSizing=true;
            detail.fontSizeMin=8;detail.fontSizeMax=14;detail.alignment=TMPro.TextAlignmentOptions.Center;
            var state=Run;
            Action draw=delegate{
                var v=Record(u);int n=v==null?0:v.Blue;
                for(int i=0;i<3;i++)stars[i].color=i<n?Color.white:new Color(.24f,.28f,.42f,1);
                int cost=BlueQuote(u,n);var type=BlueMaterial(u);
                string second=UCText.Czech?new[]{"Plocha +50 %","Střela navíc","Trvání +50 %"}[TrainingGroup(u)]:new[]{"Area +50%","Extra shot","Duration +50%"}[TrainingGroup(u)];
                detail.text=n==0?UCText.Pick("Cooldown −10%","Prodleva −10 %"):n==1?second:BlueLabel(BlueFor(u),UCText.Czech);
                btn.gameObject.SetActive(n<3);
                if(n==3)return;
                foreach(Transform child in price)child.gameObject.SetActive(false);
                UIManager.DrawCosts(price,new[]{new ResourceAmount(type,cost)});
                btn.interactable=u.CanRankUp()&&type!=ResourceType.None&&ResourceManager.Instance.GetResourceAvailableAmount(type,true)>=cost;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(delegate{
                    if(!CustomRun||state!=Run||u==null||u.IsDead()||!u.CanRankUp()||u.GetRank()!=3||BlueMaterial(u)!=type||Companion(u)!=null||
                       Array.IndexOf(UnitManager.Instance.GetAllUnits(),u)<0||BlueQuote(u,n)!=cost)return;
                    var record=Record(u,true);if(record.Blue!=n)return;
                    var r=ResourceManager.Instance;
                    if(cost>0&&(r.GetResourceAvailableAmount(type,true)<cost||!PayMaterials(cost,()=>r.GetResourceAvailableAmount(type,false),()=>ConsumeIngredients(r,type,cost),x=>r.AddResource(type,x))))return;
                    record.Blue++;state.Dirty=true;
                    BluePanel(__instance,u,true,true);
                });
            };
            draw();
        }catch(Exception e){UltimateChanges.Self.Report("Blue promotion: "+e.Message);}
    }
}
