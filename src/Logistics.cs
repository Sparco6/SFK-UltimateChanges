using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Jobs;
using SuperFantasyKingdom.Buildings;
using SuperFantasyKingdom.UI;
using SuperFantasyKingdom.Weather;

internal static partial class CampaignRules
{
    static readonly FieldInfo jobs=AccessTools.Field(typeof(JobManager),"m_CarryJobs"),
        destination=AccessTools.Field(typeof(JobCarry),"m_Destination"),
        packet=AccessTools.Field(typeof(JobCarry),"ResourcePacket");
    // Only batch jobs on a completed delivery. Pending packets already reserved
    // by a different worker, collectors and explicit requests stay untouched.
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<JobCarry,object> carrierJobs=new System.Runtime.CompilerServices.ConditionalWeakTable<JobCarry,object>();
    static void AssignCargo(Worker __instance,Job __0){
        var job=__0 as JobCarry;
        if(job==null)return;
        carrierJobs.Remove(job);
        if(__instance is Carrier)carrierJobs.Add(job,new object());
    }
    static float TransportSetting(bool carrier,float shared,float specific){
        return carrier&&specific>0?specific:shared;
    }
    static void CarrierSpeed(ref float __result){
        __result*=TransportSetting(true,Current.Read("workerSpeed"),Current.Read("carrierSpeed"))*RewardFactor(4)*(Law(Trade)?1.5f:1f);
    }
    static void Deliver(JobCarry __instance,bool ___m_TookResource,bool ___m_WasChasedAway,BuildingCity ___m_Destination,ResourcePacket ___ResourcePacket)
    {
        object marker;
        int limit=(int)TransportSetting(carrierJobs.TryGetValue(__instance,out marker),Current.Read("capacity"),Current.Read("carrierCapacity"));
        if(marker!=null&&Law(Trade))limit++;
        int left=RemainingCargo(limit,___ResourcePacket==null?0:___ResourcePacket.GetAmount());
        if(left<=0||!___m_TookResource||___m_WasChasedAway||___m_Destination==null||___ResourcePacket==null||
            JobManager.Instance==null||__instance.IsResourceRequest()||!CustomRun)return;
        var origin=__instance.GetWork();
        if(origin==null||origin==___m_Destination)return;
        var store=___m_Destination.GetStorage();
        var type=___ResourcePacket.GetResourceType();
        var pending=(List<JobCarry>)jobs.GetValue(JobManager.Instance);
        var source=origin.GetStorage();
        if(pending==null||store==null||source==null||origin.ShouldRemove()||___m_Destination.ShouldRemove())return;
        foreach(var job in pending.ToArray()){
            if(left==0)break;
            if(job==null||job==__instance||job.IsTaken()||job.IsResourceRequest()||job.GetWork()!=origin||
                (BuildingCity)destination.GetValue(job)!=___m_Destination)continue;
            var cargo=packet.GetValue(job) as ResourcePacket;
            if(cargo==null||cargo.IsReserved()||!cargo.Exists()||cargo.IsCollectable()||cargo.GetResourceType()!=type||
                cargo.GetAmount()>left||!job.IsResourceStillAtWork()||job.IsDone()||!pending.Contains(job))continue;
            int moved=TransferCargo(source,store,cargo,left);
            if(moved<=0)continue;
            pending.Remove(job);
            left-=moved;
        }
    }
    static int RemainingCargo(int capacity,int first){
        return first>0&&first<capacity?capacity-first:0;
    }
    static int TransferCargo(ResourceStorage source,ResourceStorage target,ResourcePacket cargo,int remaining){
        if(ReferenceEquals(source,target)||cargo==null||!cargo.Exists()||cargo.IsReserved())return 0;
        var type=cargo.GetResourceType();
        int amount=cargo.GetAmount(),id=cargo.GetIdentifier();
        if(amount<=0||amount>remaining||!ReferenceEquals(source.GetResourcePacket(id),cargo)||
           target.GetResourcePacket(id)!=null||target.SpaceForResource(type,false)<amount||
           target.SpaceForResource(type,true)<amount)return 0;
        var moved=source.TakeResourcePacket(id,false);
        if(moved==null)return 0;
        try{
            target.AddResourcePacket(moved,false);
        }finally{
            if(!ReferenceEquals(target.GetResourcePacket(id),moved))source.AddResourcePacket(moved,false);
        }
        return ReferenceEquals(target.GetResourcePacket(id),moved)?amount:0;
    }
    internal static void WorkShift(DaytimeManager __instance,ref bool __result)
    {
        if(__instance.IsLoading()||!CustomRun)return;
        int phase=(int)__instance.GetDaytimePhase();
        if(phase<0||phase>5)return;
        int choice=(int)Current.Read("shift"+phase);
        if(choice!=0)__result=choice==1;
        else if(phase>=2&&phase<=4&&Law(NightWork)&&Run.ShiftDay==CampaignDay)__result=true;
    }
    static void AllowSiege(ref bool __result){if(Current.Read("siegeItems")>0)__result=true;}
    static void AllowElementals(ref bool __result){if(Current.Read("elementItems")>0)__result=true;}
    static void WorkerRules(Action<Type,string,string,string> hook)
    {
        hook(typeof(GridManager),"ShowGrid","PrepareWings",null);
        hook(typeof(GridManager),"SetUnitGridPosition",null,"FreeWingPlaced");
        hook(typeof(GameDataManager),"LoadUnits","RestoreWings",null);
        hook(typeof(Worker),"SetJob",null,"AssignCargo");
        hook(typeof(JobCarry),"Finish",null,"Deliver");
        hook(typeof(ItemManager),"CanSiegeCarryItems",null,"AllowSiege");
        hook(typeof(ItemManager),"CanElementalsCarryItems",null,"AllowElementals");
    }
    static void AddLogistics()
    {
        string[] en={"Morning","Day","Sunset","Moonrise","Evening","Night"};
        string[] cs={"Ráno","Den","Západ","Východ měsíce","Večer","Noc"};
        for(int i=0;i<6;i++)Add("Workers","shift"+i,en[i]+" shift (0 default, 1 work, 2 rest)",cs[i]+" (0 původní, 1 práce, 2 klid)",0,0,2,false,true);
        Add("Workers","wage","Hire worker / carrier (coins)","Cena dělníka / přepravce",8,0,999,false,true);
        Add("Equipment","siegeItems","Allow siege equipment (1 on)","Vybavení obléhání (1 zap)",0,0,1,false,true);
        Add("Equipment","elementItems","Allow elemental equipment (1 on)","Vybavení elementálů (1 zap)",0,0,1,false,true);
        Add("Equipment","itemDamage","Damage per equipped item (%)","Poškození za předmět (%)",0,0,100,false,false);
        Add("Equipment","itemArmor","Defense per equipped item","Obrana za předmět",0,0,100,false,false);
        Add("Kingdom","spotPrice","Army slot price multiplier (castle and editor)","Násobič ceny místa na hradě a v editoru",1,0,10);
    }
    static void EquipmentBonus(UnitBase unit,string kind,ref float value)
    {
        if(kind!="damage"&&kind!="armor"&&kind!="resist")return;
        float rate=Current.Read(kind=="damage"?"itemDamage":"itemArmor");
        if(rate==0)return;
        var items=unit.GetItems();
        float bonus=GearTotal(items==null?0:items.Count,rate);
        if(kind=="damage")value*=1+bonus*.01f;else value+=bonus;
    }
    static float GearTotal(int count,float rate){return count*rate;}
    static string GearSummary(int count,float attack,float defense,bool cs){
        float damage=GearTotal(count,attack),armor=GearTotal(count,defense);
        if(damage==0&&armor==0)return "";
        string result=(cs?"Výbava":"Equipment")+" ("+count+")";
        if(damage>0)result+=(cs?"\nPoškození +":"\nDamage +")+damage.ToString("0.##")+"%";
        if(armor>0)result+=(cs?"\nFyzická i magická obrana +":"\nPhysical & magic defense +")+armor.ToString("0.##");
        return result;
    }
    internal static void RequireTown()
    {
        if(!CustomRun||Run==null||DaytimeManager.Instance.IsLoading()||DaytimeManager.Instance.IsNight()||CityManager.Instance==null)
            throw new Exception(UCText.Pick("Open your kingdom in daylight.","Otevři království za dne."));
    }
    internal static void Hire(bool carrier)
    {
        RequireTown();
        var castle=CityManager.Instance.GetCastle();
        if(castle==null||RaceManager.Instance==null||JobManager.Instance.GetWorker().Count>=128)
            throw new Exception(UCText.Pick("No room for another worker.","Chybí místo pro dělníka."));
        int price=Current.HasMode("Sandbox")?0:(int)Current.Read("wage");
        Spend(price);
        Worker hired=null;
        try{
            if(carrier)hired=RaceManager.Instance.SpawnCarrier(castle.GetPosition(),castle,null,false);
            else hired=RaceManager.Instance.SpawnWorker(castle.GetPosition(),castle,null,false);
            if(hired==null)throw new Exception("Worker could not be hired");
        }finally{if(hired==null)ResourceManager.Instance.AddResource(ResourceType.Coins,price);}
    }
    internal static readonly int[] WingIDs={16,26,36,17,27,37,18,28,38,19,29,39};
    static bool WingPoint(int id,float left,float right,float y,float step,out float x,out float height){
        x=height=0;
        int n=Array.IndexOf(WingIDs,id);
        if(n<0||!(step>.001f)||!(right>left))return false;
        float offset=step*(1+n%6/3);
        x=n<6?left-offset:right+offset;
        height=y+(n%3)*step;
        return true;
    }
    static bool WingSite(int id,out UIGridButton template,out Vector3 point){
        template=null;point=Vector3.zero;
        var grid=GridManager.Instance;
        if(grid==null||RaceManager.Instance==null||grid.GetGridButton(id)!=null)return false;
        var center=grid.GetGridButton(23);
        if(center==null)return false;
        Vector3 origin=center.transform.position;
        float left=origin.x,right=origin.x,step=float.MaxValue,rowStep=float.MaxValue;
        var list=RaceManager.Instance.GetGridButtons();
        foreach(var b in list){
            if(b==null||b.type!=GridButtonType.Normal||b.gridPosition<1||b.gridPosition>45||b.gridPosition%10>5)continue;
            Vector3 p=b.transform.position;
            left=Math.Min(left,p.x);right=Math.Max(right,p.x);
            float dx=Math.Abs(p.x-origin.x);
            if(dx>.001f)step=Math.Min(step,dx);
            float dy=p.y-origin.y;
            if(dy>.001f)rowStep=Math.Min(rowStep,dy);
            if(b.GetImage()!=null&&b.GetCollider2D()!=null&&(template==null||b.gridPosition==23))template=b;
        }
        float x,y;
        if(template==null||step==float.MaxValue||!WingPoint(id,left,right,origin.y,step,out x,out y))return false;
        if(rowStep==float.MaxValue)rowStep=step;
        y=origin.y+(Array.IndexOf(WingIDs,id)%3)*rowStep;
        point=new Vector3(x,y,origin.z);
        foreach(var b in list){
            if(b==null)continue;
            Vector3 p=b.transform.position;
            if(Math.Abs(p.x-x)<step*.95f&&Math.Abs(p.y-y)<rowStep*.95f)return false;
        }
        return true;
    }
    // Native CheckForLocked handles drag, confirmation, payment and capacity.
    static void PrepareWings(GridManager __instance){
        if(!CustomRun||Run==null||RaceManager.Instance==null||__instance!=GridManager.Instance)return;
        foreach(int id in WingIDs){
            try{
                var spot=__instance.GetGridButton(id);
                if(spot==null){AddWing(id);continue;}
                if(__instance.IsUnlocked(id)||__instance.GetUnitByGridPosition(id)!=null)continue;
                int price=WingPrice(id);
                if(price!=spot.GetPrice())AccessTools.Field(typeof(UIGridButton),"price").SetValue(spot,price);
                if(spot.IsUnlocked()!=(price==0))AccessTools.Field(typeof(UIGridButton),"m_IsUnlocked").SetValue(spot,price==0);
            }catch(Exception e){UltimateChanges.Self.Report("Formation "+id+": "+e.Message);}
        }
    }
    // A zero price skips CheckForLocked. Persist only after actual placement.
    static void FreeWingPlaced(GridManager __instance,int __0,UnitBase __1){
        if(__1==null||Array.IndexOf(WingIDs,__0)<0||Run==null||!CustomRun||DaytimeManager.Instance.IsLoading()||
           __instance.IsUnlocked(__0)||__instance.GetUnitByGridPosition(__0)!=__1)return;
        var spot=__instance.GetGridButton(__0);
        if(spot==null||spot.GetPrice()!=0||UnitManager.Instance==null)return;
        __instance.GetUnlockedUnitSpots().Add(__0);
        spot.Unlock();
        UnitManager.Instance.AddToMaxUnitsAmount(1);
    }
    static UIGridButton AddWing(int id){
        UIGridButton template;Vector3 point;
        if(!WingSite(id,out template,out point))return null;
        var copy=UnityEngine.Object.Instantiate(template,template.transform.parent,false);
        try{
            copy.gameObject.SetActive(false);
            copy.name=id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            copy.gridPosition=id;
            copy.transform.position=point;
            int price=WingPrice(id);
            AccessTools.Field(typeof(UIGridButton),"price").SetValue(copy,price);
            AccessTools.Field(typeof(UIGridButton),"m_IsUnlocked").SetValue(copy,price==0);
            copy.gameObject.SetActive(true);
            copy.HideItems();copy.HideSleep();
            copy.GetImage().enabled=false;
            copy.GetCollider2D().enabled=false;
            RaceManager.Instance.GetGridButtons().Add(copy);
            return copy;
        }catch{copy.gameObject.SetActive(false);UnityEngine.Object.Destroy(copy.gameObject);throw;}
    }
    // GameDataManager.Magic restores units before SetUnlockedUnitSpots increments capacity.
    static void RestoreWings(GameData __0){
        if(__0==null||__0.unlockedUnitSpots==null)return;
        foreach(int id in WingIDs){
            if(!__0.unlockedUnitSpots.Contains(id))continue;
            try{
                if(GridManager.Instance.GetGridButton(id)==null&&AddWing(id)==null)
                    UltimateChanges.Self.Report("Formation site unavailable: "+id);
            }catch(Exception e){UltimateChanges.Self.Report("Formation restore: "+e.Message);}
        }
    }
    internal static int WingPrice(int id){
        return Current.HasMode("Sandbox")?0:Scaled(10+5*(Array.IndexOf(WingIDs,id)%3),Current.Read("spotPrice"));
    }
    static void MarkDeployment(UIGridButton spot){
        try{
            var anchor=spot.GetImage();
            var sprite=AccessTools.Field(typeof(GridManager),"gridHighlight").GetValue(GridManager.Instance) as Sprite;
            if(anchor==null||sprite==null)return;
            var mark=new GameObject("Deployment",typeof(RectTransform),typeof(UnityEngine.UI.Image));
            UnityEngine.Object.Destroy(mark,5f);
            var rect=(RectTransform)mark.transform;
            rect.SetParent(anchor.transform,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=mark.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget=false;image.sprite=sprite;
        }catch(Exception e){UltimateChanges.Self.Report("Deployment marker: "+e.Message);}
    }
    internal static List<UIGridButton> LockedSpots()
    {
        var buttons=new List<UIGridButton>();
        if(RaceManager.Instance==null||GridManager.Instance==null)return buttons;
        foreach(var b in RaceManager.Instance.GetGridButtons()){
            if(b!=null&&b.gameObject.activeSelf&&b.gridPosition>10&&b.gridPosition<=45&&Array.IndexOf(WingIDs,b.gridPosition)<0&&!b.IsUnlocked()&&!GridManager.Instance.IsUnlocked(b.gridPosition)&&b.GetPrice()>0)
                buttons.Add(b);
        }
        buttons.Sort(delegate(UIGridButton a,UIGridButton b){int diff=a.GetPrice().CompareTo(b.GetPrice());return diff!=0?diff:a.gridPosition.CompareTo(b.gridPosition);});
        return buttons;
    }
    internal static int SpotPrice(UIGridButton spot){return Current.HasMode("Sandbox")?0:Scaled(spot.GetPrice(),Current.Read("spotPrice"));}
    internal static string SlotCapacity(int occupied,int maximum,bool cs){
        return (cs?"Armáda ":"Army ")+occupied+" / "+maximum+"   +1";
    }
    static bool SlotMatches(int oldPosition,int position,int quote,int price,int oldMax,int maximum,bool busy){
        return !busy&&position>10&&position<=45&&position==oldPosition&&price>=0&&price==quote&&oldMax==maximum&&maximum>=0;
    }
    internal static Action SlotOrder(UIGridButton spot,bool castle){
        var run=Run;
        var grid=GridManager.Instance;
        int position=spot.gridPosition,quote=SpotPrice(spot),max=UnitManager.Instance.GetMaxUnitsAmount();
        return delegate{
            RequireTown();
            if(run!=Run||grid==null||grid!=GridManager.Instance||UnitManager.Instance==null||spot==null||
                !SlotMatches(position,spot.gridPosition,quote,SpotPrice(spot),max,UnitManager.Instance.GetMaxUnitsAmount(),
                    grid.IsMovingUnit()||grid.IsInNewUnitMode()||grid.IsInSelectButtonMode())||!LockedSpots().Contains(spot))
                throw new Exception(UCText.Pick("Reopen army slots.","Znovu otevři místa v armádě."));
            Unlock(spot,castle,quote);
            if(castle&&spot!=null&&spot.IsUnlocked())MarkDeployment(spot);
        };
    }
    static void Unlock(UIGridButton spot,bool castle,int price)
    {
        if(castle){
            // The native callback spends coins and closes the castle overlay itself.
            // No unit is being dragged from slot 100, so leave forced pause alone.
            var callback=AccessTools.Method(typeof(GridManager),"CallbackUnlockGridButton",new[]{typeof(UIGridButton),typeof(int)});
            var cost=AccessTools.Field(typeof(UIGridButton),"price");
            if(callback==null||cost==null||!OverlayManager.Instance.IsOpen())throw new Exception(UCText.Pick("Slot unavailable","Místo není dostupné"));
            if(ResourceManager.Instance.GetCoins()<price)throw new Exception(UCText.Pick("Not enough coins","Nedostatek mincí"));
            Spend(0);
            int previous=spot.GetPrice();
            try{
                cost.SetValue(spot,price);
                callback.Invoke(GridManager.Instance,new object[]{spot,0});
            }finally{if(spot!=null)cost.SetValue(spot,previous);}
            return;
        }
        Spend(price);
        var unlocked=GridManager.Instance.GetUnlockedUnitSpots();
        unlocked.Add(spot.gridPosition);
        try{AccessTools.Method(typeof(GridManager),"UnlockGridButton").Invoke(GridManager.Instance,new object[]{spot});}
        catch{
            if(!spot.IsUnlocked()){unlocked.Remove(spot.gridPosition);ResourceManager.Instance.AddResource(ResourceType.Coins,price);}
            throw;
        }
    }
    static readonly string[] skiesEn={"Default","Clear","Rain","Snow","Wind","Thunder","Fog","Rainstorm","Snowstorm","Thunderstorm","Ash","Blood moon","Cherry blossom","Sandstorm"};
    static readonly string[] skiesCs={"Původní","Jasno","Déšť","Sníh","Vítr","Hřmění","Mlha","Průtrž mračen","Sněhová bouře","Bouřka","Popel","Krvavý měsíc","Třešňové květy","Písečná bouře"};
    internal static string SkyName(int id,bool cs){
        return id< -1||id>12?"?":(cs?skiesCs:skiesEn)[id+1];
    }
    static string SkyIssue(int day,int record,int fixedSky,int scheduled,int desired,int catalysts,bool cs){
        if(record<=6)return cs?"Dosáhni 7. dne":"Reach day 7 first";
        if(day<3)return cs?"Od 3. dne":"From day 3";
        if(day>=28)return cs?"Konec cyklu":"End of cycle";
        if(fixedSky!=-1)return cs?"Počasí už je určeno":"Forecast already set";
        if(desired<0||desired>12)return cs?"Neplatné počasí":"Invalid weather";
        if(desired==scheduled)return cs?"Už v předpovědi":"Already forecast";
        if(catalysts<1)return cs?"Chybí katalyzátor":"Need a catalyst";
        return null;
    }
    internal static string RitualIssue(int desired,bool cs){
        var weather=WeatherManager.Instance;
        if(Run==null||weather==null||RaceDataManager.Instance==null||DaytimeManager.Instance==null||DaytimeManager.Instance.IsNight())
            return cs?"Pouze ve dne":"Daylight only";
        return SkyIssue(DaytimeManager.Instance.CurrentDay(),RaceDataManager.Instance.GetMaxDay(),weather.GetWeatherTomorrow(),
            (int)weather.GetRealWeatherTomorrow(),desired,Run.Catalysts,cs);
    }
    internal static Action Ritual(BuildingCity building,int desired){
        var state=Run;
        int day=CampaignDay;
        return delegate{
            CheckPlot(building);
            if(state!=Run||CampaignDay!=day||District(building)!=Alchemist)
                throw new Exception(UCText.Pick("Reopen the alchemist.","Znovu otevři alchymistu."));
            string issue=RitualIssue(desired,UCText.Czech);
            if(issue!=null)throw new Exception(issue);
            Spend(0);
            var weather=WeatherManager.Instance;
            state.Catalysts--;state.Dirty=true;
            try{weather.SetWeatherTomorrow(desired);}
            finally{if(weather.GetWeatherTomorrow()!=desired)state.Catalysts++;}
        };
    }
    internal static void Forecast(int n)
    {
        RequireTown();
        if(n< -1||n>12||WeatherManager.Instance==null)throw new ArgumentOutOfRangeException("n");
        Spend(0);
        WeatherManager.Instance.SetWeatherTomorrow(n);
    }
    static bool GearMatches(List<string> items,int index,string expected){
        return items!=null&&index>=0&&index<items.Count&&!string.IsNullOrEmpty(expected)&&items[index]==expected;
    }
    static void CheckGearUnit(UnitBase unit){
        RequireTown();
        var manager=ItemManager.Instance;
        if(unit!=null&&UnitManager.Instance!=null&&manager!=null&&unit.CanEquipItem()&&
           !manager.IsMovingDragItem()&&manager.GetDragItem()==null){
            foreach(var current in UnitManager.Instance.GetAllUnits())if(current==unit)return;
        }
        throw new Exception(UCText.Pick("Refresh equipment.","Obnov výbavu."));
    }
    internal static void Equip(UnitBase unit,DragItem item,string expected)
    {
        CheckGearUnit(unit);
        var manager=ItemManager.Instance;
        if(item==null||item.GetItemIdentifier()!=expected||
            !manager.GetDragItems().Contains(item)||!manager.CanHoldItem(unit,AddressablesManager.Instance.GetItem(item.GetItemIdentifier())))
            throw new Exception(UCText.Pick("This unit cannot equip that item.","Jednotka nemůže předmět použít."));
        Spend(0);manager.SetDragItem(item);
        try{manager.GiveDragItem(unit);}
        finally{if(manager.GetDragItem()==item)manager.SetDragItem(null);}
    }
    internal static void Unequip(UnitBase unit,int index,string expected)
    {
        CheckGearUnit(unit);
        if(!GearMatches(unit.GetItems(),index,expected))throw new Exception(UCText.Pick("Item changed. Refresh equipment.","Předmět se změnil. Obnov výbavu."));
        Spend(0);
        string id=unit.GetItems()[index];
        ItemManager.Instance.SpawnDragItem(id,unit.transform.position,false);
        unit.RemoveItem(index);GridManager.Instance.GridChanged(unit.GetGridPosition());
    }
}


public partial class UltimateChangesCanvas
{
    bool manage;
    int gearUnit,gearItem,slot,forecast=-1;
    void Manager(Transform p)
    {
        Btn(p,L("Rules","Pravidla"),1000,57,195,40,delegate{manage=false;OpenBench();});
        if(!Session.InGame||CampaignRules.Run==null||ResourceManager.Instance==null){
            Label(p,L("Load a kingdom first.","Nejdříve načti království."),274,166,948,52,18,Gold);return;
        }
        Label(p,L("City treasury   ","Městská pokladna   ")+ResourceManager.Instance.GetCoins()+L(" coins"," mincí"),274,115,945,36,17,Accent);
        if(tabs[tab]=="Equipment"){Gear(p);return;}
        if(tabs[tab]=="Workers"){
            var manager=JobManager.Instance;if(manager==null)return;
            int price=CampaignRules.Current.HasMode("Sandbox")?0:(int)CampaignRules.Current.Read("wage");
            Label(p,L("Workers   ","Dělníci   ")+manager.GetWorkerAmount()+L("   /   Idle   ","   /   Volní   ")+manager.GetIdleWorkerAmount(),274,185,935,48,21,White);
            Btn(p,L("Hire worker","Najmout dělníka")+"   •   "+price,274,248,455,56,delegate{RuleAction(delegate{CampaignRules.Hire(false);OpenBench();});});
            Label(p,L("Carriers   ","Přepravci   ")+manager.GetCarrierAmount()+L("   /   Idle   ","   /   Volní   ")+manager.GetIdleCarrierAmount(),274,350,935,48,21,White);
            Btn(p,L("Hire carrier","Najmout přepravce")+"   •   "+price,274,412,455,56,delegate{RuleAction(delegate{CampaignRules.Hire(true);OpenBench();});});
            Label(p,L("Extra hires are temporary. Cargo batching only moves unreserved goods on the same route.","Nájem je dočasný. Přepravci vezou jen volné zásilky na stejné trase."),274,510,940,74,16,Muted);
            return;
        }
        var weather=WeatherManager.Instance;
        if(tabs[tab]=="Time"&&weather!=null){
            Label(p,L("Today   ","Dnes   ")+CampaignRules.SkyName((int)weather.GetCurrentWeather(),UCText.Czech)+L("   /   Tomorrow   ","   /   Zítra   ")+CampaignRules.SkyName((int)weather.GetRealWeatherTomorrow(),UCText.Czech),274,189,940,46,19,White);
            for(int i=0;i<14;i++){
                int n=i-1;
                Btn(p,CampaignRules.SkyName(n,UCText.Czech),274+i%3*325,263+i/3*70,310,59,delegate{forecast=n;OpenBench();},forecast==n?Chosen:RowColor);
            }
            Btn(p,L("Set tomorrow's forecast","Nastavit zítřejší počasí"),274,660,465,52,delegate{RuleAction(delegate{CampaignRules.Forecast(forecast);OpenBench();});});
            return;
        }
        if(UnitManager.Instance==null)return;
        var spots=CampaignRules.LockedSpots();
        Label(p,L("Army   ","Armáda   ")+UnitManager.Instance.GetCurrentUnitsAmount()+" / "+UnitManager.Instance.GetMaxUnitsAmount(),274,182,955,53,24,White);
        if(spots.Count==0){Label(p,L("No available formation slots.","Žádná další místa."),274,280,945,53,18,Muted);return;}
        slot=Mathf.Clamp(slot,0,spots.Count-1);var spot=spots[slot];
        Btn(p,"<",274,280,52,50,delegate{slot=(slot+spots.Count-1)%spots.Count;OpenBench();});
        Label(p,L("Formation position #","Pozice v sestavě #")+spot.gridPosition+"   •   "+(slot+1)+" / "+spots.Count,355,280,790,50,18,White);
        Btn(p,">",1180,280,52,50,delegate{slot=(slot+1)%spots.Count;OpenBench();});
        var order=CampaignRules.SlotOrder(spot,false);
        Btn(p,L("Unlock slot","Odemknout místo")+"   •   "+CampaignRules.SpotPrice(spot),274,380,475,58,delegate{RuleAction(delegate{order();OpenBench();});});
        Label(p,L("Unlocks an existing position and increases army capacity. Saved with the kingdom.","Odemkne existující pozici a zvýší kapacitu armády. Ukládá se s královstvím."),274,460,945,65,16,Muted);
    }
    static string GearName(string key){
        var item=AddressablesManager.Instance.GetItem(key);
        return item==null?key:item.GetTitle();
    }
    void Gear(Transform p)
    {
        var units=Session.Units;var manager=ItemManager.Instance;
        if(units.Count==0||manager==null)return;
        gearUnit=Mathf.Clamp(gearUnit,0,units.Count-1);var u=units[gearUnit];
        Btn(p,"<",274,179,50,46,delegate{gearUnit=(gearUnit+units.Count-1)%units.Count;OpenBench();});
        Label(p,u.GetEntityIdentifier()+" #"+u.GetIdentifier(),345,179,808,46,19,White);
        Btn(p,">",1190,179,50,46,delegate{gearUnit=(gearUnit+1)%units.Count;OpenBench();});
        var items=u.GetItems();
        for(int i=0;i<3;i++){
            int index=i;
            Label(p,(i+1)+"   /   "+(i<items.Count?GearName(items[i]):L("Empty","Prázdné")),274,268+i*67,640,52,17,White);
            string expected=i<items.Count?items[i]:null;
            if(i<items.Count)Btn(p,L("Unequip","Sundat"),954,268+i*67,286,52,delegate{RuleAction(delegate{CampaignRules.Unequip(u,index,expected);OpenBench();});});
        }
        Label(p,L("AVAILABLE ITEMS","DOSTUPNÉ PŘEDMĚTY"),274,509,900,37,15,Accent);
        var bag=manager.GetDragItems().FindAll(delegate(DragItem item){return item!=null;});
        if(bag.Count==0){Label(p,L("No loose items available.","Žádné volné předměty."),274,567,935,54,17,Muted);return;}
        gearItem=Mathf.Clamp(gearItem,0,bag.Count-1);var itemToGive=bag[gearItem];
        Btn(p,"<",274,566,50,46,delegate{gearItem=(gearItem+bag.Count-1)%bag.Count;OpenBench();});
        string bagId=itemToGive.GetItemIdentifier();
        Label(p,GearName(bagId)+"   •   "+(gearItem+1)+" / "+bag.Count,345,566,807,46,17,White);
        Btn(p,">",1190,566,50,46,delegate{gearItem=(gearItem+1)%bag.Count;OpenBench();});
        Btn(p,L("Equip selected item","Nasadit vybraný předmět"),274,659,478,54,delegate{RuleAction(delegate{CampaignRules.Equip(u,itemToGive,bagId);OpenBench();});});
    }
}
