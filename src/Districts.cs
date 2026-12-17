using System;
using System.Collections.Generic;
using UnityEngine;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;
using HarmonyLib;

internal sealed partial class Expedition
{
    // Districts occupy a slot attached to a city plot. The native save retains
    // the original building, so removing the mod leaves a playable city.
    public Dictionary<string,int> Districts=new Dictionary<string,int>();
    public Dictionary<string,int> Paid=new Dictionary<string,int>();
    public int CastleStorageTier,HoneyDay,InkDay,InkClaim;
    public bool InkBoss;
    public int[] InkOld;
    public int Research,Forge,ElixirDay,Elixir,TrainingDay,Remains;
}
internal static partial class CampaignRules
{
    internal const int Barrack=1,Grounds=2,Smith=3,Alchemist=4,Warehouse=5,Lab=6,Academy=7,Tower=8;
    internal static readonly int[] Costs={0,12,10,16,12,8,18,20,22,4,5,7,9,10,12,24,16,24,20,30,28,22,25,8,14,10,16};
    internal static string Plot(BuildingCity b)
    {
        Vector3 p=b.GetPosition();
        return b.GetBuildingType()+"@"+Mathf.RoundToInt(p.x*100)+","+Mathf.RoundToInt(p.y*100);
    }
    internal static int District(BuildingCity b)
    {
        int n;return Run!=null&&b!=null&&Run.Districts.Count!=0&&Run.Districts.TryGetValue(Plot(b),out n)?n:0;
    }
    internal static bool Built(int kind)
    {
        if(Run==null||!Run.Districts.ContainsValue(kind)||CityManager.Instance==null)return false;
        foreach(var b in CityManager.Instance.GetBuildings())if(b!=null&&!b.ShouldRemove()&&District(b)==kind)return true;
        return false;
    }
    static void CheckPlot(BuildingCity b)
    {
        if(!CustomRun||Run==null||b==null||b.ShouldRemove()||!CityManager.Instance.GetBuildings().Contains(b)||DaytimeManager.Instance.IsNight())
            throw new Exception(UCText.Pick("Choose an existing city plot in daylight.","Ve dne vyber existující městskou parcelu."));
    }
    internal static float BuildFactor(BuildingCity b){
        return Current.HasMode("Sandbox")?0:Current.Read("buildCost",BuildingKey(b))*(Law(Builders)?.8f:1f)*(Current.HasMode("Survival Economy")?1.5f:1);
    }
    internal static bool IsWing(int k){return k>=9&&k<=14||k>=23&&k<=26;}
    internal static void Jewel(BuildingCity b,UnitBase unit,int slot,string item){
        CheckPlot(b);
        int k=District(b);
        if(k!=(unit==null?24:26))throw new InvalidOperationException();
        var pool=unit==null?DraftItems():null;
        if(unit==null&&pool.Count==0)throw new InvalidOperationException();
        if(unit!=null){
            CheckGearUnit(unit);
            if(!GearMatches(unit.GetItems(),slot,item))throw new InvalidOperationException();
        }
        Spend(0);
        var r=ResourceManager.Instance;
        const ResourceType type=ResourceType.Ingot;
        int n=k==24?3:2;
        bool free=Current.HasMode("Sandbox");
        if(!free&&(r.GetResourceAvailableAmount(type,true)<n||!PayMaterials(n,()=>r.GetResourceAvailableAmount(type,false),()=>ConsumeIngredients(r,type,n),a=>r.AddResource(type,a))))
            throw new InvalidOperationException(UCText.Pick("Not enough ingots","Chybí cihly"));
        try{
            if(k==24)ItemManager.Instance.SpawnDragItem(pool[waveRandom.Next(pool.Count)],RaceManager.Instance.GetCastlePosition()+Vector2.down,false);
            else{
                var v=Record(unit,true);
                int roll=waveRandom.Next(1,5);
                if(v.Rune==roll)roll=roll%4+1;
                v.Rune=roll;v.RuneItem=item;v.RuneSlot=slot;
            }
        }catch{if(!free)r.AddResource(type,n);throw;}
        WorkedAt[k]=b;WorkedUntil[k]=Time.time+2.5f;Run.Dirty=true;
    }
    internal static int AnnexCost(BuildingCity b,int kind)
    {
        return Scaled(Costs[kind],BuildFactor(b));
    }
    internal static void Construct(BuildingCity b,int kind)
    {
        CheckPlot(b);
        if(!IsWing(kind)||District(b)!=0||Built(kind))throw new Exception(UCText.Pick("Occupied plot or duplicate facility.","Obsazená parcela nebo duplicitní budova."));
        string id=Plot(b);
        int price=AnnexCost(b,kind);Spend(price);
        if(kind==23)Run.HoneyDay=CampaignDay;
        Run.Paid[id]=price;Run.Districts[id]=kind;Run.Dirty=true;
    }
    internal static int Refund(BuildingCity b)
    {
        int paid;return Run.Paid.TryGetValue(Plot(b),out paid)?Mathf.FloorToInt(paid*Current.Read("refund")*.01f):0;
    }
    internal static bool Standalone(bool decoration,int kind){
        return decoration&&(FitsPlot(kind,false)||FitsPlot(kind,true));
    }
    static bool DropDistrict(Expedition state,string plot,int expected){
        int kind;
        if(state==null||plot==null||expected<1||!state.Districts.TryGetValue(plot,out kind)||kind!=expected)return false;
        state.Districts.Remove(plot);
        state.Paid.Remove(plot);
        state.Dirty=true;
        return true;
    }
    static void Removed(BuildingCity __0){
        if(Run==null||__0==null)return;
        int kind=District(__0);
        if(kind==0||!DropDistrict(Run,Plot(__0),kind))return;
        if(kind<15||IsWing(kind)){WorkedAt[kind]=null;WorkedUntil[kind]=0;}else if(kind==22){Run.LodgeUpgrades=0;DismissLodge(__0);}else Run.GrandLevels[kind-15]=0;
    }
    internal static Action RemovalOrder(BuildingCity b){
        var state=Run;
        int kind=District(b),amount=Refund(b);
        string plot=Plot(b);
        return delegate{
            CheckPlot(b);
            if(state==null||state!=Run||kind==0||District(b)!=kind||Plot(b)!=plot||Refund(b)!=amount)
                throw new Exception(UCText.Pick("Reopen the building.","Znovu otevři budovu."));
            Spend(0);
            if(Standalone(b is BuildingDecoration,kind)){
                b.Demolish();
                CityManager.Instance.RemoveBuilding(b,true,false);
            }else Removed(b);
            if(state.Districts.ContainsKey(plot))throw new Exception(UCText.Pick("Removal failed.","Odstranění se nezdařilo."));
            if(amount>0)ResourceManager.Instance.AddResource(ResourceType.Coins,amount);
        };
    }
    internal static bool Removable(BuildingCity b)
    {
        if(b==null||b.ShouldRemove()||District(b)!=0)return false;
        switch(b.GetBuildingType()){
            case BuildingType.Wood:case BuildingType.Sawmill:case BuildingType.Quarry:case BuildingType.Farm:
            case BuildingType.Smelter:case BuildingType.Windmill:case BuildingType.Brewery:case BuildingType.Bakery:
            case BuildingType.Decoration:case BuildingType.Well:case BuildingType.Fisher:case BuildingType.Forager:break;
            default:return false;
        }
        if(b.GetPossibleWorkers()>0)return false;
        var store=b.GetStorage();
        if(store!=null){
            foreach(ResourceType resource in Enum.GetValues(typeof(ResourceType))){
                int n=(int)resource;
                if(n<0||n>=store.GetStorageSpaces().Length)continue;
                if(store.GetResourceQuantity((ResourceType)n,false)>0)return false;
            }
        }
        return true;
    }
    internal static void Demolish(BuildingCity b)
    {
        CheckPlot(b);
        if(!Removable(b))throw new Exception(UCText.Pick("Empty the building and remove its workers first.","Nejdřív vyprázdni budovu a odeber dělníky."));
        Spend(0);
        var cost=b.GetCost(false);
        var refund=new List<ResourceAmount>();
        if(cost!=null&&!ResourceManager.Instance.IsEverythingFree())foreach(var part in cost){
            int n=Mathf.FloorToInt(part.amount*Current.Read("refund")*.01f);
            if(n>0&&(part.type==ResourceType.Coins||part.type==ResourceType.Wood||part.type==ResourceType.Stone||part.type==ResourceType.Board||part.type==ResourceType.Ingot))
                refund.Add(new ResourceAmount(part.type,n));
        }
        b.Demolish();CityManager.Instance.RemoveBuilding(b,true,false);
        foreach(var r in refund)ResourceManager.Instance.AddResource(r);
    }
    internal static readonly BuildingType[] Repeatable={
        BuildingType.Sawmill,BuildingType.Well,BuildingType.Quarry,BuildingType.Farm,
        BuildingType.Mine,BuildingType.Smelter,BuildingType.Windmill,BuildingType.Brewery,
        BuildingType.Bakery,BuildingType.Hunter,BuildingType.Fisher,BuildingType.Forager};
    static void RepeatPlots(ref BuildingType[] __result)
    {
        if(!CustomRun||__result==null)return;
        List<BuildingType> allowed=null;
        foreach(var type in Repeatable){
            if(Array.IndexOf(__result,type)>=0||Current.Read("repeatPlots","building/"+type)==0)continue;
            if(allowed==null)allowed=new List<BuildingType>(__result);
            allowed.Add(type);
        }
        if(allowed!=null)__result=allowed.ToArray();
    }
    static void OutpostLevel(BuildingOutpost __instance,ref int __result)
    {
        if(!CustomRun)return;
        int level=(int)Current.Read("outpostLevel",BuildingKey(__instance));
        if(level>=0)__result=level;
    }
    static void Events(ref float __result){if(CustomRun)__result*=Current.Read("encounters");}
    static void GloryIncome(ref int __0){if(CustomRun&&__0>0)__0=Scaled(__0,Current.Read("gloryGain"));}
    static void Renovation(Building __0,ref ResourceAmount[] __result)
    {
        if(__0!=null)ScaleCosts(__0,"renovation",ref __result);
    }
    static void ConstructionCost(BuildingCity __instance,ref ResourceAmount[] __result)
    {
        ScaleCosts(__instance,"buildCost",ref __result);
    }
    static void ScaleCosts(Building owner,string key,ref ResourceAmount[] __result)
    {
        if(!CustomRun||__result==null)return;
        float rate=Current.HasMode("Sandbox")?0:Current.Read(key,BuildingKey(owner))*(key=="buildCost"&&Law(Builders)?.8f:1f)*(Current.HasMode("Survival Economy")?1.5f:1);
        if(rate==1)return;
        var copy=(ResourceAmount[])__result.Clone();
        for(int i=0;i<copy.Length;i++)copy[i].amount=Scaled(copy[i].amount,rate);
        __result=copy;
    }
    internal static readonly ResourceType[] Materials={ResourceType.None,ResourceType.Wood,ResourceType.Bread,ResourceType.Ingot,ResourceType.Berry,ResourceType.Wood,ResourceType.Gold,ResourceType.Board,ResourceType.None,ResourceType.Wheat,ResourceType.Flour,ResourceType.Raw,ResourceType.Wheat,ResourceType.Stone,ResourceType.Gold};
    internal static readonly int[] Quantities={0,3,2,2,3,2,3,3,3,2,1,1,3,4,2};
    internal static readonly ResourceType[] Products={ResourceType.Flour,ResourceType.Bread,ResourceType.Cooked,ResourceType.Beer,ResourceType.Gold,ResourceType.Ingot};
    internal static bool BaitActive{get{return Run!=null&&Run.BaitDay>0&&Run.BaitDay==CampaignDay;}}
    internal static ResourceType Product(int kind){
        return kind>=9&&kind<9+Products.Length?Products[kind-9]:kind==Warehouse?ResourceType.Board:ResourceType.None;
    }
    internal static bool OutputFits(int kind){
        var product=Product(kind);
        if(product==ResourceType.None)return true;
        if(RaceManager.Instance==null||CityManager.Instance==null)return false;
        var destination=RaceManager.Instance.GetBuildingTypeToTakeFrom(product);
        if((int)destination==666)return false;
        var host=CityManager.Instance.GetBuilding(destination);
        // As in AddResource, an absent producer routes goods to starting stock.
        if(host==null)return true;
        var store=host.GetStorage();
        return store!=null&&store.SpaceForResource(product,false)>0&&store.SpaceForResource(product,true)>0;
    }
    // Building.TakeResource consumes the last unreserved packet once per requested unit.
    // The HUD quantity includes reservations and can be capped by the storage limit.
    internal static readonly float[] WorkedUntil=new float[27];
    internal static readonly BuildingCity[] WorkedAt=new BuildingCity[27];
    internal static string MaterialIssue(int kind,bool cs){
        var type=Materials[kind];
        if(type==ResourceType.None||Current.HasMode("Sandbox"))return null;
        int needed=Quantities[kind];
        int total=ResourceManager.Instance.GetResourceAvailableAmount(type,true);
        if(total<needed)return StockIssue(cs,total,needed,false,false);
        var target=RaceManager.Instance.GetBuildingTypeToTakeFrom(type);
        if((int)target==666)return cs?"Chybí zdroj":"No supply";
        var host=CityManager.Instance.GetBuilding(target);
        if(host==null)return null;
        var store=host.GetStorage();
        if(store==null)return cs?"Chybí sklad":"No storage";
        int available=PlanMaterials(store,type,needed,null);
        return StockIssue(cs,Math.Max(0,available),needed,true,available<0);
    }
    static readonly System.Reflection.FieldInfo packetAmount=AccessTools.Field(typeof(ResourcePacket),"m_Amount");
    static int PlanMaterials(ResourceStorage store,ResourceType type,int needed,List<ResourcePacket> plan){
        var packets=store.GetAllResourcePackets();
        int free=0;
        for(int i=packets.Count-1;i>=0&&free<needed;i--){
            var item=packets[i];
            if(item==null||!item.Exists()||item.IsReserved()||item.IsCollectable()||item.GetResourceType()!=type)continue;
            int quantity=item.GetAmount();
            if(quantity<1||!ReferenceEquals(store.GetResourcePacket(item.GetIdentifier()),item))continue;
            int use=Math.Min(quantity,needed-free);
            if(use<quantity&&(packetAmount==null||packetAmount.FieldType!=typeof(int)||packetAmount.IsInitOnly))return -1;
            if(plan!=null)plan.Add(item);
            free+=use;
        }
        return free;
    }
    static bool SpendPackets(ResourceStorage store,ResourceType type,int needed){
        if(needed<1)return false;
        var plan=new List<ResourcePacket>();
        if(PlanMaterials(store,type,needed,plan)!=needed)return false;
        foreach(var item in plan){
            int id=item.GetIdentifier(),qty=item.GetAmount();
            if(item.IsReserved()||!item.Exists()||!ReferenceEquals(store.GetResourcePacket(id),item))return false;
            if(!ReferenceEquals(store.TakeResourcePacket(id,false),item))return false;
            if(qty>needed){
                // Reinsert the same object so an unassigned delivery still points at the remainder.
                try{packetAmount.SetValue(item,qty-needed);}
                finally{store.AddResourcePacket(item,false);}
                return true;
            }
            needed-=qty;
        }
        return needed==0;
    }
    static bool ConsumeIngredients(ResourceManager manager,ResourceType type,int needed){
        var target=RaceManager.Instance.GetBuildingTypeToTakeFrom(type);
        if((int)target==666)return false;
        var host=CityManager.Instance.GetBuilding(target);
        if(host==null){
            // In 0.8.075 the starting-stock branch subtracts correctly and returns false.
            // PayMaterials independently verifies the exact change and refunds a mismatch.
            if(manager.GetResourceAvailableAmount(type,false)<needed)return false;
            manager.SpendResource(type,needed);
            return true;
        }
        var storage=host.GetStorage();
        if(storage==null||!SpendPackets(storage,type,needed))return false;
        manager.ResourceAmountChanged(type);
        return true;
    }
    static string StockIssue(bool cs,int free,int needed,bool reserved,bool bulk){
        if(bulk)return cs?"Nelze dělit balík":"Cannot split stack";
        if(free>=needed)return null;
        return (reserved?(cs?"Volné ":"Free "):(cs?"Zásoba ":"Stock "))+Math.Max(0,free)+"/"+needed;
    }
    internal static int CastlePrice(int tier){
        return tier==0?10:tier==1?20:0;
    }
    internal static void UpgradeCastleStorage(BuildingCastle castle,Expedition state,int tier,bool sandbox){
        RequireTown();
        int price=CastlePrice(tier);
        if(state!=Run||castle==null||castle!=CityManager.Instance.GetCastle()||castle.GetUpgradeAmount()!=3||
           Run.CastleStorageTier!=tier||price==0||sandbox!=Current.HasMode("Sandbox"))
            throw new InvalidOperationException(UCText.Pick("Reopen the castle.","Znovu otevři hrad."));
        var r=ResourceManager.Instance;
        const ResourceType type=ResourceType.Ingot;
        if(!sandbox&&(r.GetResourceAvailableAmount(type,true)<price||
           !PayMaterials(price,()=>r.GetResourceAvailableAmount(type,false),()=>ConsumeIngredients(r,type,price),n=>r.AddResource(type,n))))
            throw new InvalidOperationException(UCText.Pick("Not enough available ingots.","Chybí volné zlaté cihly."));
        state.CastleStorageTier=tier+1;
        state.Dirty=true;
        if(JobManager.Instance!=null)JobManager.Instance.CheckAllJobs();
    }
    static bool PayMaterials(int needed,Func<int> read,Func<bool> spend,Action<int> refund){
        int before=read();
        bool paid=false;
        try{
            paid=spend()&&before-read()==needed;
        }finally{
            if(!paid){
                int removed=before-read();
                if(removed>0)refund(removed);
            }
        }
        return paid;
    }
    internal static void Craft(BuildingCity b,int option)
    {
        CheckPlot(b);int kind=District(b);
        if(kind==0)throw new Exception("Missing facility");
        ResourceManager r=ResourceManager.Instance;
        ResourceType type=Materials[kind];int needed=Quantities[kind];
        if(kind==Academy&&Run.Research>=10||kind==Smith&&Run.Forge>=10)throw new Exception(UCText.Pick("All tiers complete.","Všechny stupně dokončeny."));
        if(kind==Tower&&Run.Remains<needed)throw new Exception(UCText.Pick("Defeat more monsters first.","Nejdříve poraz další monstra."));
        if(kind==Barrack&&BaitActive)throw new Exception(UCText.Pick("Bait is already active today.","Návnada už je dnes aktivní."));
        if(kind==Lab&&Run.Allies.Count==0)throw new Exception(UCText.Pick("Recruit a monster first.","Nejdříve najmi monstrum."));
        if(kind==Grounds&&UnitManager.Instance==null)throw new Exception("No units");
        var product=Product(kind);
        if(!OutputFits(kind))throw new Exception(UCText.Pick("No room for the product. Check storage.","Na výrobek není místo. Zkontroluj sklad."));
        string issue=MaterialIssue(kind,UCText.Czech);
        if(issue!=null)throw new Exception(issue);
        Spend(0);
        int stock=product==ResourceType.None?0:r.GetResourceAvailableAmount(product,false);
        bool charged=type!=ResourceType.None&&!Current.HasMode("Sandbox");
        if(charged&&!PayMaterials(needed,()=>r.GetResourceAvailableAmount(type,false),()=>ConsumeIngredients(r,type,needed),n=>r.AddResource(type,n)))
            throw new InvalidOperationException(UCText.Pick("Stock changed. Try again.","Zásoby se změnily. Zkus to znovu."));
        Run.Dirty=true;
        switch(kind){
            case Grounds:TrainArmy(4);break;
            case Smith:Run.Forge++;break;
            case Academy:Run.Research++;break;

            case Alchemist:Run.ElixirDay=CampaignDay;Run.Elixir=option;break;
            case Tower:RaiseFallen();break;
            case Barrack:Run.BaitDay=CampaignDay;break;
            case Lab:Run.Catalysts++;break;
            default:
                if(product==ResourceType.None)break;
                try{r.AddResource(product,1);}
                finally{if(charged&&r.GetResourceAvailableAmount(product,false)<=stock)r.AddResource(type,needed);}
                if(r.GetResourceAvailableAmount(product,false)<=stock){
                    throw new Exception(UCText.Pick("No room for the product. Check storage.","Na výrobek není místo. Zkontroluj sklad."));
                }
                break;
        }
        if(kind>=9){WorkedAt[kind]=b;WorkedUntil[kind]=Time.time+2.5f;}
    }
    static void TrainArmy(int xp)
    {
        foreach(var u in UnitManager.Instance.GetAllUnits())
            if(u!=null&&!u.IsDead()&&!u.IsAway()){
                if(u.IsHero()){if(CombatManager.Instance!=null)CombatManager.Instance.AddHeroExperience(xp);}
                else UnitManager.Instance.AddExperience(u,xp);
            }
    }
    static void DistrictTick()
    {
        if(!CustomRun||Run==null||DaytimeManager.Instance.IsLoading()||!DaytimeManager.Instance.IsMorning()||UnitManager.Instance==null)return;
        if(Run.TrainingDay==CampaignDay||!Built(Grounds))return;
        Run.TrainingDay=CampaignDay;Run.Dirty=true;TrainArmy(2);
    }
    static partial void ApplyAlchemy(UnitBase source,ref Damage hit,ref DamageElement element)
    {
        if(Run==null||Run.ElixirDay!=CampaignDay||Run.Elixir==0)return;
        hit.damageElement=Run.Elixir==1?DamageElement.Fire:Run.Elixir==2?DamageElement.Ice:DamageElement.Poison;
        if(waveRandom.NextDouble()<.25)element=hit.damageElement;
    }
}
internal sealed partial class Expedition{public int BaitDay,Catalysts;}

public partial class UltimateChangesCanvas
{
    bool districtView;
    int plotIndex,facility=9;
    BuildingCity confirmRemoval;
    int confirmKind;
    internal static string[] FacilityNames(bool czech){return czech?new[]{"Volné","Kasárna monster","Cvičiště","Pokročilá kovárna","Alchymista","Sklad","Laboratoř monster","Akademie","Věž nekromanta","Ruční mlýn","Chlebová pec","Udírna","Varna","Drtič kamene","Tavicí pec","Čarodějova věž","Velké tržiště","Velká katedrála","Královská banka","Prastarý portál","Královská univerzita","Gladiátorská aréna","Dělnická ubytovna","Včelín","Klenotník","Písařský stůl","Očarovatel"}:
            new[]{"Empty","Monster Barracks","Training Grounds","Advanced Blacksmith","Alchemist","Warehouse","Monster Laboratory","Academy","Necromancer Tower","Hand mill","Bread oven","Smokehouse","Brew kettle","Rock crusher","Smelting furnace","Wizard Tower","Grand Marketplace","Grand Cathedral","Royal Bank","Ancient Portal","Royal University","Gladiator Arena","Workers' Lodge","Apiary","Jeweler","Scribe's Desk","Enchanter"};}
    void DistrictPanel(Transform p)
    {
        Btn(p,L("Rules","Pravidla"),1000,57,195,40,delegate{districtView=false;OpenBench();});
        var list=Session.Buildings.FindAll(delegate(BuildingCity item){
            return item!=null&&!item.ShouldRemove()&&CityManager.Instance!=null&&CityManager.Instance.GetBuildings().Contains(item);
        });
        var state=CampaignRules.Run;
        if(!Session.InGame||state==null||list.Count==0){
            Label(p,L("Load a kingdom first.","Nejdříve načti království."),274,158,940,55,18,Gold);return;
        }
        plotIndex=Mathf.Clamp(plotIndex,0,list.Count-1);
        BuildingCity b=list[plotIndex];
        int active=CampaignRules.District(b);
        var names=FacilityNames(UCText.Czech);
        string[] descriptions=UCText.Czech?new[]{"","Šance na zajetí +10 %. Návnada přidá dalších 15 % dnes.","Každé ráno +2 XP. Výcvik přidá 4 XP dostupným jednotkám.","Pravidelné omráčení mimo bossy. Stupeň "+state.Forge+"/10.","Dnešní útoky získají element a 25 % šanci na efekt.","Dvojnásobná kapacita této budovy. Vyrob 1 prkno.","Katalyzátor nahrazuje duplikát pro evoluci. Zásoba "+state.Catalysts,"Zásahy léčí nejzraněnějšího. Stupeň "+state.Research+"/10.","Ostatky "+state.Remains+" • Oživ poslední běžné monstrum pro bezplatný nábor. "}:
            new[]{"","+10% capture chance. Craft bait for another 15% today.","Gain 2 XP each morning. Drill grants 4 XP to available units.","Periodic stun except bosses. Tier "+state.Forge+"/10.","Infuse attacks for today with a 25% chance to inflict a status.","Double this plot's storage. Convert wood into one board.","A catalyst replaces a duplicate for ally evolution. Stock "+state.Catalysts,"Hits heal the most wounded ally. Tier "+state.Research+"/10.","Remains "+state.Remains+" • Raise the last common monster for free recruitment. "};
        Label(p,L("Build one annex per existing city plot. Select the host building below.","Na jednu parcelu se vejde jedna přístavba. Vyber hlavní budovu."),274,103,965,40,16,Muted);
        Btn(p,"<",274,155,48,44,delegate{confirmRemoval=null;plotIndex=(plotIndex+list.Count-1)%list.Count;OpenBench();});
        Label(p,b.GetBuildingType()+"  #"+b.GetIdentifier()+"    /    "+names[active]+"     "+(plotIndex+1)+" / "+list.Count,344,155,820,44,20,Accent);
        Btn(p,">",1200,155,48,44,delegate{confirmRemoval=null;plotIndex=(plotIndex+1)%list.Count;OpenBench();});
        if(active>=15){
            Label(p,FacilityHints(UCText.Czech)[active],274,270,920,54,18,White);
            Label(p,L("Click this building in town.","Klikni na budovu ve městě."),274,350,920,54,18,Accent);return;
        }
        if(active>0&&active<9){
            var model=Obj("Facility",p,672,236,168,196).AddComponent<UnityEngine.UI.Image>();
            model.sprite=House(active,16);model.preserveAspect=true;model.raycastTarget=false;
        }else for(int pos=0;pos<10;pos++){
            int i=pos<6?9+pos:17+pos;
            int n=i;
            bool selected=(active==0?facility:active)==i;
            var button=Btn(p,names[i],274+pos%2*490,222+pos/2*50,478,46,delegate{facility=n;confirmRemoval=null;OpenBench();},selected?Chosen:RowColor,17);
            var badge=Obj("Crest",button.transform,12,6,33,33).AddComponent<UnityEngine.UI.Image>();
            badge.sprite=Wing(i);badge.raycastTarget=false;
            button.interactable=active==0||selected;
        }
        int chosen=active==0?facility:active;
        Label(p,chosen>=9?FacilityHints(UCText.Czech)[chosen]:descriptions[chosen],274,480,958,52,17,White);
        string cost=chosen>=23?L("Use in town","Použij ve městě"):CampaignRules.Quantities[chosen]+" "+(chosen==8?L("remains","ostatky"):CampaignRules.Materials[chosen].ToString());
        if(chosen<23&&chosen!=CampaignRules.Tower&&CampaignRules.Current.HasMode("Sandbox"))cost=L("Free in Sandbox","V režimu Pískoviště zdarma");
        Label(p,L("Recipe cost   ","Cena receptu   ")+cost,274,536,940,37,16,Muted);
        if(active==0){
            int price=CampaignRules.AnnexCost(b,chosen);
            Btn(p,L("Build ","Postavit ")+names[chosen]+"   •   "+price+L(" coins"," mincí"),274,592,966,54,delegate{RuleAction(delegate{CampaignRules.Construct(b,chosen);OpenBench();});},Chosen);
            if(CampaignRules.Removable(b)){
                bool confirmed=confirmRemoval==b&&confirmKind==0;
                Btn(p,confirmed?L("Confirm demolition of host building","Potvrdit demolici hostitelské budovy"):L("Demolish host building...","Zbourat hostitelskou budovu..."),274,695,478,48,delegate{
                    if(!confirmed){confirmKind=0;confirmRemoval=b;OpenBench();return;}
                    RuleAction(delegate{confirmRemoval=null;CampaignRules.Demolish(b);Session.RefreshTargets();OpenBench();});
                },new Color(.3f,.11f,.12f),15);
            }
        }else{
            int count=active==4?3:1;
            for(int i=0;i<count;i++){
                int option=i+1;
                string action=count==1?L("Craft / activate","Vyrobit / aktivovat"):new[]{L("Fire","Oheň"),L("Ice","Led"),L("Poison","Jed")}[i];
                bool bait=active==CampaignRules.Barrack&&CampaignRules.BaitActive;
                if(active==CampaignRules.Barrack)action=bait?L("Bait active today","Návnada je dnes aktivní"):L("Craft bait","Vyrobit návnadu");
                Btn(p,action,274+i*326,592,count==1?966:313,52,delegate{RuleAction(delegate{CampaignRules.Craft(b,option);OpenBench();ruleMessage.text=L("Recipe completed.","Recept dokončen.");});},Chosen).interactable=!bait;
            }
            bool standalone=CampaignRules.Standalone(b is BuildingDecoration,active);
            bool confirm=confirmRemoval==b&&confirmKind==active;
            string remove=standalone?L("Clear plot","Uvolnit parcelu"):L("Remove annex","Odebrat přístavbu");
            var order=CampaignRules.RemovalOrder(b);
            Btn(p,(confirm?L("Confirm: ","Potvrdit: "):"")+remove+"   +"+CampaignRules.Refund(b),274,693,478,48,delegate{
                if(!confirm){confirmKind=active;confirmRemoval=b;OpenBench();return;}
                RuleAction(delegate{confirmRemoval=null;order();Session.RefreshTargets();OpenBench();});
            });
            if(active==1||active==6)Btn(p,L("Open Barracks","Otevřít kasárna"),765,693,475,48,delegate{tab=Array.IndexOf(tabs,"Recruitment");districtView=false;kennels=true;OpenBench();});
        }
    }
}
internal sealed partial class Expedition {
    public int[] Decrees=new int[3];
    public int ExtraDecrees,TaxDay,ShiftDay;
    public Dictionary<int,int> HarvestRemainder=new Dictionary<int,int>();
    public Dictionary<int,int> TrainingRemainder=new Dictionary<int,int>();
}
internal static partial class CampaignRules {
    internal const int Industry=1,Trade=2,Drill=3,Guard=4,Harvest=5,Tax=6,Arcane=7,Dominion=8,Builders=9,NightWork=10;
    static bool Law(int id){return Run!=null&&Array.IndexOf(Run.Decrees,id)>=0;}
    static bool ValidLaws(Expedition s){
        if(s.Decrees==null||s.Decrees.Length!=3||s.ExtraDecrees<0||s.ExtraDecrees>2||s.TaxDay<0||s.ShiftDay<0||
           s.HarvestRemainder==null||s.TrainingRemainder==null)return false;
        foreach(var map in new[]{s.HarvestRemainder,s.TrainingRemainder})foreach(int value in map.Values)if(value<0||value>3)return false;
        for(int i=0;i<3;i++){
            int id=s.Decrees[i];
            if(id<0||id>10||id!=0&&(i>s.ExtraDecrees||Array.IndexOf(s.Decrees,id)!=i))return false;
        }
        return true;
    }
    internal static int LawCost(Expedition s,int slot,int id){
        if(slot<0||slot>2||id<0||id>10)return -1;
        if(id==0)return slot==s.ExtraDecrees+1?10*slot:-1;
        if(slot>s.ExtraDecrees||Array.IndexOf(s.Decrees,id)>=0)return -1;
        return s.Decrees[slot]==0?0:5;
    }
    internal static Action LawOrder(int slot,int id){
        var s=Run;
        int cost=LawCost(s,slot,id),old=s.Decrees[slot];
        if(cost<0)return null;
        return delegate{
            RequireTown();
            var castle=CityManager.Instance.GetCastle();
            if(s!=Run||castle==null||castle.GetUpgradeAmount()<1||old!=s.Decrees[slot]||LawCost(s,slot,id)!=cost)
                throw new Exception(UCText.Pick("Reopen decrees","Znovu otevři výnosy"));
            if(id==0){
                Spend(0);
                var r=ResourceManager.Instance;
                const ResourceType t=ResourceType.Ingot;
                if(r.GetResourceAvailableAmount(t,true)<cost||!PayMaterials(cost,()=>r.GetResourceAvailableAmount(t,false),()=>ConsumeIngredients(r,t,cost),n=>r.AddResource(t,n)))
                    throw new Exception(UCText.Pick("Not enough ingots","Chybí zlaté cihly"));
                s.ExtraDecrees++;
            }else{
                WithVitals(delegate{
                    Spend(cost);
                    s.Decrees[slot]=id;
                    if(id==Tax)s.TaxDay=CampaignDay;
                });
            }
            s.Dirty=true;
        };
    }
    static int Quarter(Dictionary<int,int> map,int key,int amount){
        int n;map.TryGetValue(key,out n);
        long total=(long)n+amount;map[key]=(int)(total%4);return (int)(total/4);
    }
    static void HarvestBonus(ResourceManager __instance,ResourceType __0,int __1){
        if(__1<=0||!Law(Harvest)||!CustomRun||DaytimeManager.Instance.IsLoading()||!__instance.IsFood(__0))return;
        int bonus=Quarter(Run.HarvestRemainder,(int)__0,__1);
        Run.Dirty=true;
        if(bonus<=0)return;
        var target=RaceManager.Instance.GetBuildingTypeToTakeFrom(__0);
        if((int)target==666)return;
        var b=CityManager.Instance.GetBuilding(target);
        if(b!=null){
            var store=b.GetStorage();if(store==null)return;
            bonus=Math.Min(bonus,Math.Min(store.SpaceForResource(__0,true),store.SpaceForResource(__0,false)));
        }
        if(bonus>0)__instance.AddResource(__0,bonus);
    }
    static bool TaxDue(Expedition s,int day){return day>s.TaxDay&&Array.IndexOf(s.Decrees,Tax)>=0;}
    static void LawTick(){
        if(Run==null||!CustomRun||DaytimeManager.Instance.IsLoading()||ResourceManager.Instance==null)return;
        var r=ResourceManager.Instance;
        int day=CampaignDay,phase=(int)DaytimeManager.Instance.GetDaytimePhase();
        if(phase==0&&day>Run.HoneyDay&&HappinessManager.Instance!=null&&Built(23)){
            Run.HoneyDay=day;Run.Dirty=true;
            r.AddResource(ResourceType.Berry,1);HappinessManager.Instance.AddToHappiness(1);
        }
        if(phase==0&&TaxDue(Run,day)&&HappinessManager.Instance!=null){
            Run.TaxDay=day;Run.Dirty=true;
            r.AddResource(ResourceType.Coins,5);HappinessManager.Instance.AddToHappiness(-2);
        }
        if(phase<2||phase>4||!Law(NightWork)||Run.ShiftDay==day||Current.Read("shift"+phase)!=0)return;
        foreach(var food in r.GetFoods()){
            if(r.GetResourceAvailableAmount(food,true)<1)continue;
            if(!PayMaterials(1,()=>r.GetResourceAvailableAmount(food,false),()=>ConsumeIngredients(r,food,1),n=>r.AddResource(food,n)))continue;
            Run.ShiftDay=day;Run.Dirty=true;
            if(JobManager.Instance!=null)JobManager.Instance.CheckAllJobs();
            break;
        }
    }
}
internal sealed partial class Expedition {
    public int BetDay=-1,BetResult=-1,TripUnit=-1,TripDay,TripKind,TripStock;
    public string TripRelic;
}
internal static partial class CampaignRules {
    static int Payout(int roll){return roll<65?0:roll<85?10:roll<95?15:20;}
    static bool ValidCourt(Expedition s){
        return s.BetDay>=-1&&(s.BetResult==-1||s.BetResult==0||s.BetResult==10||s.BetResult==15||s.BetResult==20)
            &&s.TripKind>=0&&s.TripKind<=2&&s.TripDay>=0&&s.TripStock>=0&&s.TripStock<=8;
    }
    internal static void Wager(Expedition state){
        RequireTown();
        if(state!=Run||state.BetDay>=CampaignDay||CampaignDay<1)return;
        SettleBet();
        Spend(5);
        state.BetDay=CampaignDay;state.BetResult=-1;state.Dirty=true;
    }
    static void SettleBet(){
        if(Run.BetDay<1||Run.BetDay>=CampaignDay||Run.BetResult!=-1)return;
        Run.BetResult=Payout(new System.Random(StableRoll(Run.Run,Run.BetDay)).Next(100));
        Run.Dirty=true;
        if(Run.BetResult>0)ResourceManager.Instance.AddResource(ResourceType.Coins,Run.BetResult);
    }
    static int StableRoll(string key,int day){
        unchecked{int hash=day;foreach(char c in key)hash=hash*31+c;return hash;}
    }
    static List<string> TripRelics(){
        var list=new List<string>();
        var m=RelicManager.Instance;
        if(m==null||AddressablesManager.Instance==null||RaceDataManager.Instance==null)return list;
        foreach(string key in m.GetUnlockedRelics()){
            var relic=AddressablesManager.Instance.GetRelic(key);
            if(relic!=null&&!relic.IsLaw()&&!relic.IsRacial()&&relic.IsGeneric()&&relic.GetRequiredKingdomLevel()<=RaceDataManager.Instance.GetKingdomLevel()&&!m.HasRelic(key)&&m.CanAddRelic(key))list.Add(key);
        }
        list.Sort(StringComparer.Ordinal);return list;
    }
    internal static bool CanHuntRelic(){return TripRelics().Count>0;}
    internal static bool Scout(UnitBase u){return u!=null&&!u.IsHero()&&!u.IsDead()&&!u.IsAway()&&u.HasRanks()&&!u.IsAttacking();}
    internal static void Depart(Expedition s,UnitBase u,int kind){
        RequireTown();
        if(s!=Run||s.TripKind!=0||!Scout(u)||Array.IndexOf(UnitManager.Instance.GetAllUnits(),u)<0||kind<1||kind>2)return;
        string key=null;
        if(kind==2){
            var choices=TripRelics();
            if(choices.Count==0)return;
            key=choices[new System.Random(StableRoll(s.Run,CampaignDay+31)).Next(choices.Count)];
        }
        Spend(0);
        u.GoAway();
        s.TripUnit=u.GetIdentifier();s.TripDay=CampaignDay+kind+1;
        s.TripRelic=key;s.TripKind=kind;s.TripStock=kind==1?8:0;s.Dirty=true;
    }
    static void CourtTick(){
        if(Run==null||!CustomRun||DaytimeManager.Instance.IsLoading()||ResourceManager.Instance==null||UnitManager.Instance==null)return;
        SettleBet();
        if(Run.TripKind==0||Run.TripUnit<0)return;
        foreach(var u in UnitManager.Instance.GetAllUnits()){
            if(u==null||u.GetIdentifier()!=Run.TripUnit||u.IsHero())continue;
            if(CampaignDay<Run.TripDay){if(!u.IsAway()&&!u.IsDead())u.GoAway();return;}
            if(u.IsAway()&&!u.IsDead())u.Return();
            break;
        }
        if(CampaignDay>=Run.TripDay){Run.TripUnit=-1;Run.Dirty=true;}
    }
    internal static void ClaimTrip(Expedition s,int day){
        RequireTown();
        if(s!=Run||s.TripKind==0||s.TripDay!=day||CampaignDay<day)return;
        CourtTick();
        Spend(0);
        if(s.TripKind==2){
            var choices=TripRelics();
            string key=choices.Contains(s.TripRelic)?s.TripRelic:choices.Count==0?null:choices[0];
            if(key!=null){
                if(RelicManager.Instance.AddRelic(key)==null)return;
                s.TripKind=0;s.TripRelic=null;s.Dirty=true;return;
            }
            s.TripKind=1;s.TripStock=8;s.Dirty=true;
        }
        var r=ResourceManager.Instance;
        while(s.TripStock>0){
            var t=s.TripStock>4?ResourceType.Wood:ResourceType.Stone;
            var host=CityManager.Instance.GetBuilding(RaceManager.Instance.GetBuildingTypeToTakeFrom(t));
            if(host==null||host.GetStorage()==null||host.GetStorage().SpaceForResource(t,true)<1||host.GetStorage().SpaceForResource(t,false)<1)
                throw new Exception(UCText.Pick("Make room in storage","Uvolni místo ve skladu"));
            int before=r.GetResourceAvailableAmount(t,false);
            r.AddResource(t,1);
            if(r.GetResourceAvailableAmount(t,false)<=before)return;
            s.TripStock--;s.Dirty=true;
        }
        s.TripKind=0;s.TripRelic=null;
    }
}
