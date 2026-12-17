using UnityEngine;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;
using SuperFantasyKingdom.UI;
using System;
using System.Collections.Generic;

internal static partial class CampaignRules {
        // Source tile followed by steps in the game's N,E,S,W order. IDs persist in RaceData.
    internal static readonly string[] HumanBranches={
        "1100,0,-2,-12,S",
        "1150,0,-3,-22,W",
        "1250,0,8,-15,N",
        "1300,1,6,-15,SSW",
        "1400,1,7,-17,SS",
        "1500,0,5,-17,S",
        "1600,0,6,-17,S",
        "1700,1,-47,-24,W",
        "1800,0,-46,-25,N",
        "1900,0,-45,-25,N"
    };
    static bool CastlePlotOccupied(){
        var gm=GameDataManager.Instance;
        if(gm==null)return false;
        var data=HarmonyLib.AccessTools.Field(typeof(GameDataManager),"m_GameData").GetValue(gm) as GameData;
        return data!=null&&data.buildings!=null&&data.buildings.Exists(b=>b.position==new Vector2(2,-16));
    }
    static Vector2 PlotShift(Vector2 point){
        if(point==new Vector2(7,-17))return new Vector2(.125f,.4375f);
        if(point==new Vector2(7,-19))return new Vector2(.125f,-.0625f);
        if(point==new Vector2(-48,-24))return new Vector2(-.3125f,-.25f);
        return Vector2.zero;
    }
    static void ShiftSlot(GameObject slot,Vector2 point){
        Vector2 delta=PlotShift(point);
        if(delta==Vector2.zero)return;
        var body=slot.GetComponent<SpriteRenderer>();
        if(body==null||body.sprite==null)return;
        var sprite=body.sprite;
        // Preserve the atlas UVs, packing and mesh. Shift only the displayed sprite.
        var child=new GameObject("UC plot surface");
        child.transform.SetParent(slot.transform,false);
        child.transform.position+=(Vector3)delta;
        var surface=child.AddComponent<SpriteRenderer>();
        surface.sprite=sprite;surface.sharedMaterial=body.sharedMaterial;
        surface.sortingLayerID=body.sortingLayerID;surface.sortingOrder=body.sortingOrder;
        surface.color=body.color;surface.flipX=body.flipX;surface.flipY=body.flipY;
        body.enabled=false;
        var hit=slot.GetComponent<BoxCollider2D>();
        if(hit!=null)hit.offset+=delta;
    }
    static void ShiftBuiltPlot(BuildingCity __result){
        if(__result==null||RaceManager.Instance==null||RaceManager.Instance.GetRace()!=Races.Human)return;
        Vector2 point=__result.transform.position;
        Vector2 delta=PlotShift(point);
        if(delta==Vector2.zero)return;
        var body=__result.GetSpriteRenderer();
        if(body==null||body.transform==__result.transform||!body.transform.IsChildOf(__result.transform))return;
        body.transform.position+=(Vector3)delta;
        var hit=__result.GetComponent<BoxCollider2D>();
        if(hit!=null)hit.offset+=delta;
    }
    static void ExtendHumanRoads(RoadBuilder __instance,ref Road[] ___roadCollection){
        var race=RaceManager.Instance;
        if(race==null||race.GetRace()!=Races.Human||___roadCollection==null||__instance!=RoadBuilder.Instance)return;
        var added=new List<GameObject>();
        try{
            var all=new List<Road>(___roadCollection);
            if(all.Exists(r=>r!=null&&r.Id=="UC4Human1100"))return;
            var model=all.Find(r=>r!=null&&r.city&&r.requiredGlory==1000);
            if(model==null)return;
            var root=race.GetBuildingButtons();
            var big=race.GetBuildingButton(new Vector2(7,-17));
            var small=race.GetBuildingButton(new Vector2(5,-16));
            if(big==null||small==null)return;
            foreach(string line in HumanBranches){
                var data=(line.StartsWith("1250,")&&CastlePlotOccupied()?"1250,1,2,-15,S":line).Split(',');
                int glory=int.Parse(data[0]);
                var pos=new Vector2(int.Parse(data[2]),int.Parse(data[3]));
                var id="UC4Human"+data[0];
                var go=new GameObject(id);added.Add(go);
                go.SetActive(false);go.transform.SetParent(model.transform.parent,false);
                go.transform.localPosition=pos;
                var road=go.AddComponent<Road>();
                road.Id=id;road.city=true;road.requiredGlory=glory;
                road.cost=model.cost;road.distance=model.distance;
                road.parts=new List<PositionDirection>();
                road.gameObjectsToEnable=new List<GameObject>();
                road.gameObjectsToDisable=new List<GameObject>();
                foreach(char step in data[4]){
                    int dir="NESW".IndexOf(step);
                    road.parts.Add(new PositionDirection{Position=pos,Direction=dir});
                    pos+=dir==0?Vector2.up:dir==1?Vector2.right:dir==2?Vector2.down:Vector2.left;
                }
                if(race.GetBuildingButton(pos)!=null)throw new Exception("Plot occupied "+id);
                var template=data[1]=="1"?big:small;
                var slot=UnityEngine.Object.Instantiate(template.gameObject,new Vector3(pos.x,pos.y,template.position.z),template.rotation,root);
                added.Add(slot);slot.SetActive(false);slot.name=id+"Plot";ShiftSlot(slot,pos);
                all.Add(road);
                go.SetActive(true);
            }
            ___roadCollection=all.ToArray();
        }catch(Exception e){
            foreach(var go in added)if(go!=null){go.SetActive(false);UnityEngine.Object.Destroy(go);}
            UltimateChanges.Self.Report("Human roads: "+e);
        }
    }
    internal static UIOverlayBuildingSelection selection;
    internal static BuildingCity foundation;
    internal static Vector2 site;
    internal static int siteVersion;
    internal static bool bigPlot;
    internal static ResourceType FacilityIncome(int k){
        switch(k){
            case 1:case 2:case 16:case 21:case 22:return ResourceType.Happiness;
            case 4:case 7:case 8:case 15:case 17:case 19:return ResourceType.Faith;
            case 3:case 5:case 6:case 18:case 20:return ResourceType.Coins;
            default:return ResourceType.None;
        }
    }
    internal static string IncomeGlyph(int k){
        switch(FacilityIncome(k)){
            case ResourceType.Happiness:return "<sprite name=ResourceMorale>";
            case ResourceType.Faith:return "<sprite name=ResourceFaith>";
            case ResourceType.Coins:return "<sprite name=ResourceCoins>";
            default:return "";
        }
    }
    static readonly System.Reflection.FieldInfo taxField=HarmonyLib.AccessTools.Field(typeof(BuildingCity),"taxResource");
    static readonly System.Reflection.FieldInfo symbolField=HarmonyLib.AccessTools.Field(typeof(BuildingCity),"taxIcon");
    internal static void BindIncome(BuildingCity b,int k){
        ResourceType type=FacilityIncome(k);
        if(type==ResourceType.None||!(b is BuildingDecoration)||!b.gameObject.scene.IsValid()||b.ShouldRemove())return;
        var symbol=(SpriteRenderer)symbolField.GetValue(b);
        var body=b.GetSpriteRenderer();
        if(symbol==null||symbol==body||symbol.gameObject==b.gameObject){
            symbol=new GameObject("UC Tax").AddComponent<SpriteRenderer>();
            symbol.transform.SetParent(b.transform,false);
            symbol.transform.localPosition=Vector3.up*(k>=15?2.6f:1.9f);
            if(body!=null){symbol.sortingLayerID=body.sortingLayerID;symbol.sortingOrder=body.sortingOrder+1;}
            symbol.gameObject.SetActive(false);
            symbolField.SetValue(b,symbol);
        }
        var data=RaceManager.Instance.GetResourceData(type);
        if(data!=null)symbol.sprite=data.icon;
        taxField.SetValue(b,new ResourceAmount(type,1));
    }
    static void MorningIncome(){
        if(!CustomRun||Run==null||CityManager.Instance==null)return;
        ScholarMorning();
        foreach(var b in CityManager.Instance.GetBuildings())if(b!=null&&b is BuildingDecoration)BindIncome(b,District(b));
    }
    static void GrandSize(BuildingCity __instance,ref BuildingSize __result){
        if(__instance is BuildingDecoration&&__instance.gameObject.scene.IsValid()&&FitsPlot(District(__instance),true))__result=BuildingSize.Big;
    }
    static void PlotOpened(UIOverlayBuildingSelection __instance,Vector3 __0,BuildingSize __1){
        siteVersion++;selection=null;foundation=null;
        if(!CustomRun||Run==null||(__1!=BuildingSize.Small&&__1!=BuildingSize.Big)||CityManager.Instance.GetTavern()==null)return;
        bigPlot=__1==BuildingSize.Big;
        foreach(var go in RaceManager.Instance.GetBuildings(BuildingSize.Small)){
            var b=go==null?null:go.GetComponent<BuildingDecoration>();
            if(b==null||b.GetBuildingSize()!=BuildingSize.Small)continue;
            selection=__instance;foundation=b;site=__0;
            try{UltimateChanges.Self.canvasDriver.NativeRows(selection,b,siteVersion);}
            catch(Exception e){UltimateChanges.Self.Report("Building rows: "+e);}
            break;
        }
    }
    static int VisibleDistrict(Building b){
        var city=b as BuildingCity;
        if(city==null||!city.gameObject.scene.IsValid()||!city.gameObject.activeInHierarchy||!CustomRun||Run==null)return 0;
        int k=District(city);
        return k>0&&k<Costs.Length&&CityManager.Instance!=null&&CityManager.Instance.GetBuildings().Contains(city)?k:0;
    }
    static void FacilityTitle(Building __instance,ref string __result){
        int k=VisibleDistrict(__instance);if(k==0)return;
        var name=UltimateChangesCanvas.FacilityNames(UCText.Czech)[k];
        __result=__instance is BuildingDecoration?name:__result+" · "+name;
    }
    static bool DescriptionAvailable(Building __instance,ref string __result){
        if(!(__instance is BuildingCity)||!CustomRun||Run==null)return true;
        if(__instance.stringDescription!=null&&!__instance.stringDescription.IsEmpty)return true;
        __result="";
        return false;
    }
    static void FacilityDescription(Building __instance,ref string __result){
        int k=VisibleDistrict(__instance);if(k==0)return;
        var hint=UltimateChangesCanvas.FacilityHints(UCText.Czech)[k];
        __result=__instance is BuildingDecoration||string.IsNullOrEmpty(__result)?hint:__result+"\n"+hint;
    }
    static void CityOptions(Building __0,ref System.Collections.Generic.List<UIBuildingOverlayElement> __1,string __2){
        var b=__0 as BuildingCity;
        if(b==null||__1==null||Run==null||!CustomRun||CityManager.Instance==null||!CityManager.Instance.GetBuildings().Contains(b))return;
        try{
            var canvas=UltimateChanges.Self.canvasDriver;
            if(canvas!=null)__1=canvas.ExtraOptions(b,__1,__2);
        }catch(Exception e){UltimateChanges.Self.Report("City options: "+e);}
    }
    static bool DecorationStart(BuildingDecoration __instance){return District(__instance)==0;}
    static bool EnterFacility(Building __instance,ref bool __result){
        var b=__instance as BuildingDecoration;
        if(b==null||District(b)==0||!CustomRun)return true;
        UltimateChanges.Self.canvasDriver.OpenFacility(b);__result=true;return false;
    }
    internal static BuildingCategory GrandCategory(int k){
        switch(k){
            case 16:case 22:return BuildingCategory.Production;
            case 18:case 20:return BuildingCategory.Processing;
            case 15:case 19:return BuildingCategory.Special;
            case 17:case 21:return BuildingCategory.Buff;
            default:throw new ArgumentOutOfRangeException("k");
        }
    }
    internal static ResourceAmount[] GrandPrice(int k,float factor){
        if(factor==0)return new ResourceAmount[0];
        if(k==22){
            int each=Scaled(5,factor);
            return new[]{new ResourceAmount(ResourceType.Wood,each),new ResourceAmount(ResourceType.Stone,each),new ResourceAmount(ResourceType.Board,each),new ResourceAmount(ResourceType.Gold,each),new ResourceAmount(ResourceType.Ingot,each)};
        }
        ResourceType first=ResourceType.Stone,second=ResourceType.Ingot;
        int n,m;
        switch(k){
            case 15:n=8;m=2;break;
            case 16:first=ResourceType.Wood;n=8;second=ResourceType.Board;m=2;break;
            case 17:n=10;second=ResourceType.Gold;m=4;break;
            case 18:n=6;m=3;break;
            case 19:n=12;m=4;break;
            case 20:first=ResourceType.Board;n=6;second=ResourceType.Stone;m=8;break;
            case 21:n=10;second=ResourceType.Board;m=4;break;
            default:throw new ArgumentOutOfRangeException("k");
        }
        return new[]{new ResourceAmount(first,Scaled(n,factor)),new ResourceAmount(second,Scaled(m,factor))};
    }
    internal static ResourceAmount[] PlotPrice(BuildingCity b,int k){
        if(k>=15)return GrandPrice(k,BuildFactor(b));
        int coins=AnnexCost(b,k);
        return coins==0?new ResourceAmount[0]:new[]{new ResourceAmount(ResourceType.Coins,coins)};
    }
    internal static bool Affordable(ResourceAmount[] costs){
        var r=ResourceManager.Instance;
        foreach(var c in costs)if((c.type==ResourceType.Coins?r.GetCoins():Math.Min(r.GetResourceAvailableAmount(c.type,true),r.GetResourceAvailableAmount(c.type,false)))<c.amount)return false;
        return true;
    }
    internal static bool SamePrice(ResourceAmount[] a,ResourceAmount[] b){
        if(a.Length!=b.Length)return false;
        for(int i=0;i<a.Length;i++)if(a[i].type!=b[i].type||a[i].amount!=b[i].amount)return false;
        return true;
    }
    internal static BuildingCity Place(int kind,int version,ResourceAmount[] quote){
        if(!CustomRun||Run==null||version!=siteVersion||selection==null||!selection.isActiveAndEnabled||
            foundation==null||!OverlayManager.Instance.IsOpen()||DaytimeManager.Instance.IsNight()||!FitsPlot(kind,bigPlot)||Built(kind))throw new Exception("Unavailable");
        var plot=RaceManager.Instance.GetBuildingButton(site);
        if(plot==null||!plot.gameObject.activeInHierarchy)throw new Exception("Plot unavailable");
        var bill=PlotPrice(foundation,kind);
        if(!SamePrice(quote,bill)||!Affordable(bill))throw new Exception(UCText.Pick("Check stocks and reopen","Zkontroluj zásoby a otevři znovu"));
        int price=kind<15&&bill.Length>0?bill[0].amount:0;
        var manager=ResourceManager.Instance;
        int paid=0;
        Spend(price);
        BuildingCity b=null;
        try{
            if(kind>=15)foreach(var c in bill){
                var t=c.type;int n=c.amount;
                if(!PayMaterials(n,()=>manager.GetResourceAvailableAmount(t,false),()=>ConsumeIngredients(manager,t,n),count=>manager.AddResource(t,count)))
                    throw new Exception(UCText.Pick("Materials unavailable","Suroviny nejsou dostupné"));
                paid++;
            }
            var prefab=foundation;var pos=site;
            OverlayManager.Instance.CloseOverlay(false);selection=null;
            b=CityManager.Instance.Build(prefab,pos,false);
            if(b==null)throw new Exception("Build failed");
            var key=Plot(b);
            Run.Paid[key]=price;Run.Districts[key]=kind;Run.Dirty=true;
            return b;
        }catch{
            if(b==null){
                if(price>0)CampaignRules.Credit(price);
                while(paid>0){var c=bill[--paid];manager.AddResource(c.type,c.amount);}
            }
            throw;
        }
    }
}

public partial class UltimateChangesCanvas {


    readonly Sprite[] models=new Sprite[23],houses=new Sprite[23],originals=new Sprite[23];
    readonly SpriteRenderer[] plots=new SpriteRenderer[23];
    // One 24 x 28 design per plot. Shared texture for world and build list.
    const string houseKeys="kdbwhsmlprRoyauUvVtTcgGW";
    static readonly int[] houseColors={0x211724,0x402937,0x764132,0xb47141,0xe5a060,0x61566b,0x908494,0xc7b9a5,0xf5dbad,0x932439,0xe44639,0xff842b,0xffdf54,0x363056,0x385489,0x5b8bc7,0x723a87,0xb964ad,0x156266,0x30baa6,0x89fff0,0x87ee65,0x388443,0xfff2d6};
    static readonly string[] housePixels={
        // Monster Barracks
        "......................../"+
        "......................../"+
        "......................../"+
        "..........kkkkkkk......./"+
        "..........kwRRrrk......./"+
        "..........kwrrrkk......./"+
        "..........kbkkkk......../"+
        "..........kk............/"+
        ".kk...kk.kkkkkk.kk...kk./"+
        ".klkkklkkRkkRRdkklkkklk./"+
        ".klmlmskRrrrrdddklmlmsk./"+
        ".kssssskddddddddksssssk./"+
        ".kkkkkkkRRRRRRRRkkkkkkk./"+
        ".kmmmsskrrrrrrrrkmmmssk./"+
        ".kmmmsskddddddddkmmmssk./"+
        ".kmkkkskkkkkkkkkkmkkksk./"+
        ".kmkykskkwbbbbwkkmkyksk./"+
        ".kmkykskkkkyykkkkmkyksk./"+
        ".klkrkskkpkddkpkklkrksk./"+
        ".kmkkkskkkpwwpkkkmkkksk./"+
        ".kmmmsskkkwbbwkkkmmmssk./"+
        ".kmmllskkkwbbwkkkmmllsk./"+
        ".kmmmsskkkwbbwkkkmmmssk./"+
        ".kmmmsskkkwbbwkkkmmmssk./"+
        ".kllmsskkkwbbwkkkllmssk./"+
        ".kkkkkkkkkkkkkkkkkkkkkk./"+
        "......................../"+
        "........................",
        // Training Grounds
        "......................../"+
        "......................../"+
        "......................../"+
        "......................../"+
        "......................../"+
        ".................kkkkkkk/"+
        ".................kwRRrrk/"+
        "........kkkkkk...kwrrrkk/"+
        "......kkwwwwwwkk.kbkkkk./"+
        "......kwppppppwk.kk...../"+
        ".....kwpRRRRRRpwkkb...../"+
        ".....kwpRppppRpwkkb...../"+
        ".....kwpRpRRpRpwkkb...../"+
        ".kkkkkwpRpRRpRpwkkbkkkk./"+
        ".khbkkwpRppppRpwkkbkhbk./"+
        ".khbkkwpRRRRRRpwkkbkhbk./"+
        ".khbk.kwppppppwk.kbkhbk./"+
        ".khbkkkkwwwwwwkkkkbkhbk./"+
        ".khbkbbbkkkkwkbbbbbkhbk./"+
        ".khbkbbbbkkkwbbbbbbkhbk./"+
        ".kkbkwkkwkkkwwwkkwwkkkk./"+
        "khwkkkhwkwkkwwkhwkwkhwk./"+
        "dddddddddwwwwwddddddddd./"+
        "kwbkhkwbkhhhhhkwbkhkwbk./"+
        "kwbkhkwbkhhhhhkwbkhkwbk./"+
        "kkkkkkkkkkkkkkkkkkkkkkk./"+
        "......................../"+
        "........................",
        // Advanced Blacksmith
        "......................../"+
        "......................../"+
        "......................../"+
        "......................../"+
        ".............kkkkkkkkk../"+
        ".............kmmmmmmsk../"+
        ".............ksssssssk../"+
        ".............kkkkkkkkk../"+
        "..............kmmmssk.../"+
        "..............kmmmssk.../"+
        "......kkkkkk..kmmllsk.../"+
        ".....kmsssaak.kmmmssk.../"+
        "....kmssssaaakkmmmssk.../"+
        "..kmaaaaaaaaaaaklmssk.../"+
        ".kmssssssssakkkkkkkkkkk./"+
        "kmsssssssssskmmmmmmmssk./"+
        "kkkkkkkkkkkkkllmmmllssk./"+
        "..kbkkkkkkkkkmmkkkkkssk./"+
        "..kbkwkkkkkwkmkrrrrrksk./"+
        ".kkkkkkkkkkwkkrrrorrrkk./"+
        ".klmmmmmskkwkkrrorrorkk./"+
        "..ksssskkkkwkkooyooorkk./"+
        "..kkmmkkkkkwkkoyyyoyokk./"+
        "..ksssskkkkwkkyyyyyyykk./"+
        ".kbbwwbbkkkkkkkkkkkkkkk./"+
        ".kkkkkkkkkkkkkkkkkkkkkk./"+
        "......................../"+
        "........................",
        // Alchemist
        "......................../"+
        "......................../"+
        "......................../"+
        "...........kkkkk......../"+
        "..........kvVvkk......../"+
        ".........kvVkk........../"+
        "........kvVvk.........../"+
        "........kVvvk.........../"+
        ".......kvVvvvk........../"+
        "......kvVvvvavk........./"+
        ".....kvVvvvaaavk......../"+
        "...kkVVvvakkkkkvkk....../"+
        "..kvvvvaavkybykaaak...../"+
        ".kaaaavVVvkybykaaaak..../"+
        ".kkvvvaaaakybykaaakk..../"+
        "...kkkkkkkkdddkkkkk...../"+
        ".....kppppkkkkkwwwkkk.../"+
        ".....kpbbppppppwwwkcck../"+
        "...kckpkcppppppwwwkkk.../"+
        "....kkpbkppkkkkwwwkTTk../"+
        "..kkkkkkkkkbbbdkwkTccTk./"+
        "..ktTTTTtkkbwbwkwkTtttk./"+
        "...kttttkpkbwbwkwwkkkk../"+
        "...kkkkkkwkbwbkkwwk...../"+
        "....kookwwkbwbdkwwk...../"+
        "...kkkkkkkkkkkkkkkk...../"+
        "......................../"+
        "........................",
        // Warehouse
        "......................../"+
        "......................../"+
        "......................../"+
        "......................../"+
        "......................../"+
        "......................../"+
        "......................../"+
        "......................../"+
        "......................../"+
        "....kkkkkkkkkkkkkkkk..../"+
        "....khhwwhwwwwhwbbbk..../"+
        "...khhwwhwwwwhwwwbbbk.../"+
        "...khhbbwbbbbwbbbbbbk.../"+
        "..khhwwhwwwwhwwwwhbbbk../"+
        "..khhwwkkkkkkkkkkhbbbk../"+
        ".khhbbwkwwwwwwwwkkkkkkk./"+
        ".kkkkkkkkkkkkkkkkkhhhwk./"+
        "..dddddkkbkkkkbkkkwbhwk./"+
        "..kwbbwkkbkkkkbkkkbhbbk./"+
        "..kwbbwkkbkkkkbkkkhbbbk./"+
        ".kkkkkkkkbkkkkkkkkkkkkk./"+
        ".khhhwkkkbkkkhhhwkhhhwk./"+
        ".kwbhwkkkbkkkwbhwkwbhwk./"+
        ".kbhbbkkkbkkkbhbbkbhbbk./"+
        ".khbbbkkkbkkkhbbbkhbbbk./"+
        ".kkkkkkkkkkkkkkkkkkkkkk./"+
        "......................../"+
        "........................",
        // Monster Laboratory
        "......................../"+
        "......................../"+
        "......................../"+
        ".........kkkkkk........./"+
        "...c....kmmmmssk..c...../"+
        "...k....kkkkkkkk..k...../"+
        "...k....kWccTTtk..k...../"+
        ".kkkkkkkWcccTTttkkkkkkk./"+
        ".ktTTTtkWcTTTtttktTTTtk./"+
        ".kttttkWcTTttttttkttttk./"+
        ".kkkkkkcTttkkktttkkkkkk./"+
        "..klsskcTtkGGGkttklssk../"+
        "..klsskcTkGgGgGktklssk../"+
        "..klsskcTkGGGGGktklssk../"+
        "..klsskcTtkGGGkttklssk../"+
        "..klsskcTttkkktttklssk../"+
        "..klsskkTTTtttttkklssk../"+
        ".kkssskkkkkkkkkkkkssskk./"+
        ".kkssskmmmmmmsssskssskk./"+
        ".kkssskkkkkkkkkkkkssskk./"+
        ".kkkkkkkkkkkkkkkkkkkkkk./"+
        ".kmkkkmmkkkkkkkkmmkkksk./"+
        ".kmkTkmmkdccccdkmmkTksk./"+
        ".kmkTkmmkddddddkmmkTksk./"+
        ".kmkkkmmkddddddkmmkkksk./"+
        ".kkkkkkkkkkkkkkkkkkkkkk./"+
        "......................../"+
        "........................",
        // Academy
        "......................../"+
        "......................../"+
        "......................../"+
        "..........kkkk........../"+
        ".........kUuuak........./"+
        "........kUuuuaak......../"+
        ".......kUaaaaaaak......./"+
        "......kUuuuuuuaaak....../"+
        ".....kUuuuuuuuaaaak...../"+
        ".....kUaaaakkaaaaak...../"+
        ".....kkkkkkyykkkkkk...../"+
        ".......kpkywwykpk......./"+
        ".....kUkpkywwykpkak...../"+
        "...kUaakppkyykppkaaak.../"+
        ".kUuuuukpppkkpppkaaaaak./"+
        "kUUUUUUkkkkkkkkkkUUUUUak/"+
        "kkwwwwwwwwwwwwwwwwwwwwkk/"+
        "..kplssplkkkkkkplssplk../"+
        "..kplssplkbkkbkplssplk../"+
        "..kplssplkbkkbkplssplk../"+
        "..kplssplkbkkbkplssplk../"+
        "..kplssplkbkkbkplssplk../"+
        "..kplssplkbkkbkplssplk../"+
        "..mmmmmmmkbkkbkmmmmmmm../"+
        "..mmmmllllllllllllmmmm../"+
        "..kkkkkkkkkkkkkkkkkkkk../"+
        "......................../"+
        "........................",
        // Necromancer Tower
        "......................../"+
        "......................../"+
        "..........kkkk........../"+
        ".........kvaadk........./"+
        ".........kvaadk........./"+
        "........kvdddddk......../"+
        ".......kvaaaadddk......./"+
        ".......kvaaaadddk......./"+
        "......kvdddddddddk....../"+
        ".....kvaaaaaaaddddk...../"+
        ".....kvaaaaaaaddddk...../"+
        "....kvdddkkkkkkddddk..../"+
        "....kvaaklpppplkdddk..../"+
        "...kgkkkkppppplkkkkgk.../"+
        "...kgGkmkpkppkpkskkgGk../"+
        "..kgWgkmkpkppkpkskgWgk../"+
        "...kGkkmaklpplkaskkGk.../"+
        "..kkkkkmaapkpkaaskkkkk../"+
        "..kkkkklaaaaaaaaskkkkk../"+
        "..kmsskmaakkkkaaskmssk../"+
        "..kllskmakGggGkaskllsk../"+
        "..kmsskmakgkkgkaskmssk../"+
        "..kmsskmakGkkGkaskmssk../"+
        "..kmsskmaktkktkaskmssk../"+
        "..kmsskllktkktksskmssk../"+
        "..kkkkkkkkkkkkkkkkkkkk../"+
        "......................../"+
        "........................",
    };
    Sprite House(int k,float ppu){
        if(houses[k]!=null)return houses[k];
        var t=new Texture2D(24,28,TextureFormat.RGBA32,false);
        t.filterMode=FilterMode.Point;t.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[24*28];
        string[] lines=housePixels[k-1].Split('/');
        for(int y=0;y<28;y++)for(int x=0;x<24;x++){
            int index=houseKeys.IndexOf(lines[y][x]);
            if(index<0)continue;
            int c=houseColors[index];
            pixels[(27-y)*24+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        }
        t.SetPixels32(pixels);

        t.Apply(false,true);
        var s=Sprite.Create(t,new Rect(0,0,24,28),new Vector2(.5f,3f/28),ppu,0,SpriteMeshType.FullRect);
        s.name="District "+k;return houses[k]=s;
    }
    void Models(){
        for(int i=1;i<plots.Length;i++){
            var r=plots[i];
            if(r!=null&&CampaignRules.District(r.GetComponentInParent<BuildingCity>())!=i){
                if(i>=15||r.sprite==models[i])r.sprite=originals[i];plots[i]=null;
            }
        }
        if(CampaignRules.Run==null||CampaignRules.Run.Districts.Count==0||!Session.InGame||CityManager.Instance==null)return;
        foreach(var b in CityManager.Instance.GetBuildings()){
            if(!(b is BuildingDecoration)||b==null||b.ShouldRemove())continue;
            int k=CampaignRules.District(b);if(!CampaignRules.Standalone(true,k))continue;
            var r=b.GetSpriteRenderer();if(r==null||r.sprite==null)continue;
            if(plots[k]!=r){plots[k]=r;originals[k]=r.sprite;CampaignRules.BindIncome(b,k);}
            if(k>=15){
                r.sprite=Monument(k,CampaignRules.LevelOf(k),Mathf.FloorToInt(Time.time*4)%4,originals[k].pixelsPerUnit);
                continue;
            }
            if(models[k]==null){var icon=House(k,16);models[k]=Sprite.Create(icon.texture,icon.rect,new Vector2(.5f,3f/28),originals[k].pixelsPerUnit,0,SpriteMeshType.FullRect);models[k].name=icon.name;}
            r.sprite=models[k];
        }
    }
    internal static string[] FacilityHints(bool cs){
        return cs?new[]{"","Zajetí +10 %. Vyrábí návnady.","Každé ráno +2 zkušenosti.","Údery omračují nepřátele.","Přidá útokům element.","Vyrábí prkna ze dřeva.","Vyrábí katalyzátory evoluce.","Zásahy léčí zraněné.","Oživuje poražená monstra.","2 pšenice = 1 mouka","1 mouka = 1 chléb","1 maso = 1 jídlo","3 pšenice = 1 pivo","4 kameny = 1 zlato","2 zlata = 1 ingot","Výzkum a sesílání kouzel.","Denní nákup a prodej surovin.","Léčení, požehnání a oživení.","Vklady, úroky a půjčky.","Silnější vlna za odměnu.","Ekonomika, vojsko a magie.","Jeden souboj za den.","+3 dělníci za úroveň.","Med ráno +1 jídlo a nálada","3 cihly za náhodný předmět","Nové bonusy jednou denně","Element na vybavení"}:
            new[]{"","+10% capture chance. Craft bait.","Train units for 2 XP each dawn.","Stun enemies on hit.","Infuse attacks with an element.","Turn wood into boards.","Make evolution catalysts.","Heal allies on hit.","Raise fallen monsters.","2 wheat = 1 flour","1 flour = 1 bread","1 meat = 1 meal","3 wheat = 1 beer","4 stone = 1 gold ore","2 gold ore = 1 ingot","Research and cast spells.","Trade goods at daily prices.","Heal, bless and revive.","Deposits, interest and loans.","Challenge a stronger wave.","Economy, army and magic.","One duel per day.","+3 workers per level.","Honey at dawn +1 food and mood","3 ingots for random gear","Reroll bonuses once a day","Enchant equipped gear"};
    }
    readonly Sprite[] grandListIcons=new Sprite[23];
    Sprite GrandListIcon(int k){
        if(grandListIcons[k]!=null)return grandListIcons[k];
        var source=Monument(k,1,4,16);
        string[] rows=(k==22?lodgePixels[0]:grandPixels[k-15]).Split('/');
        int left=40,right=0,top=40,bottom=0;
        for(int y=0;y<40;y++)for(int x=0;x<40;x++){
            if(rows[y][x]=='.')continue;
            left=Math.Min(x,left);right=Math.Max(x,right);top=Math.Min(y,top);bottom=Math.Max(y,bottom);
        }
        var rect=new Rect(left,39-bottom,right-left+1,bottom-top+1);
        return grandListIcons[k]=Sprite.Create(source.texture,rect,new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
    }
    internal void NativeRows(UIOverlayBuildingSelection s,BuildingCity basePlot,int version){
        var type=typeof(UIOverlayBuildingSelection);
        var prefab=(GameObject)HarmonyLib.AccessTools.Field(type,"buttonTemplate").GetValue(s);
        // Small plots hide the tab selector. Use the tab the game opens.
        int tab=(int)HarmonyLib.AccessTools.Field(type,"m_FirstTabWithContent").GetValue(s);
        var parent=tab>0?s.transform.Find("Tab"+tab+"/ScrollArea/Viewport/Content"):null;
        if(parent==null)parent=(Transform)HarmonyLib.AccessTools.Method(type,"GetParent").Invoke(s,new object[]{basePlot.GetBuildingCategory(),s.transform});
        bool night=DaytimeManager.Instance.IsNight();
        var costs=HarmonyLib.AccessTools.Method(type,"DisplayCosts");
        Mod.SyncLanguage();
        bool cs=UCText.Czech;
        var names=FacilityNames(cs);
        var hints=FacilityHints(cs);
        bool big=CampaignRules.bigPlot;
        for(int i=big?15:1;i<=(big?22:8);i++){
            int k=i;
            if(CampaignRules.Built(k))continue;
            if(big)parent=(Transform)HarmonyLib.AccessTools.Method(type,"GetParent").Invoke(s,new object[]{CampaignRules.GrandCategory(k),s.transform});
            var bill=CampaignRules.PlotPrice(basePlot,k);
            var row=Instantiate(prefab,parent);
            try{
                row.name="UC "+FacilityNames(false)[k];
                row.transform.Find("TextName").GetComponent<TMPro.TextMeshProUGUI>().text=names[k]+CampaignRules.IncomeGlyph(k);
                var desc=row.transform.Find("TextDescription").GetComponent<TMPro.TextMeshProUGUI>();
                desc.text=night?(cs?"Pouze ve dne":"Daylight only"):hints[k];
                var icon=row.transform.Find("Image").GetComponent<UnityEngine.UI.Image>();
                icon.sprite=big?GrandListIcon(k):House(k,16);icon.preserveAspect=true;
                icon.rectTransform.sizeDelta=big?new Vector2(48,48):new Vector2(32,37);
                row.SetActive(true);
                if(k==22&&bill.Length>0)DrawLodgeBill(desc,bill);else if(bill.Length>0)costs.Invoke(s,new object[]{bill,row,false});
                var btn=row.GetComponent<UnityEngine.UI.Button>();
                btn.interactable=!night&&CampaignRules.Affordable(bill);
                if(!btn.interactable)row.GetComponent<CanvasGroup>().alpha=.7f;
                btn.onClick.AddListener(delegate{
                    try{CampaignRules.Place(k,version,bill);Models();}
                    catch(Exception ex){if(desc!=null)desc.text=ex.Message;Mod.Report("City: "+ex);}
                });
            }catch{row.SetActive(false);Destroy(row);throw;}
        }
    }
    static void DrawLodgeBill(TMPro.TextMeshProUGUI label,ResourceAmount[] bill){
        var group=label.transform.parent.Find("Cost");
        var template=group.GetChild(0);
        // Keep the five prices together in the description area.
        var strip=new GameObject("Materials",typeof(RectTransform),typeof(UnityEngine.UI.HorizontalLayoutGroup));
        var rect=(RectTransform)strip.transform;
        rect.SetParent(label.transform,false);
        rect.anchorMin=new Vector2(0,0);rect.anchorMax=new Vector2(1,0);rect.pivot=Vector2.zero;
        rect.sizeDelta=new Vector2(0,22);rect.anchoredPosition=Vector2.zero;
        var layout=strip.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        layout.childControlWidth=layout.childControlHeight=true;
        layout.childForceExpandWidth=layout.childForceExpandHeight=true;
        foreach(var entry in bill)UnityEngine.Object.Instantiate(template,rect);
        UIManager.DrawCosts(rect,bill);
        group.gameObject.SetActive(false);
        label.alignment=TMPro.TextAlignmentOptions.TopLeft;
        label.text=label.text.TrimEnd()+"\n\u00a0";
    }
    sealed class FacilityAction:UIBuildingOverlayElement {
        internal string title,description;
        internal bool info,storage;
        GameObject StoragePanel(Building building){
            var row=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("UI/OverlayElementUpgrade"),GetOverlaySelection());
            var panel=row.transform.Find("Upgrade");
            row.transform.Find("DidUpgrade").gameObject.SetActive(false);
            panel.gameObject.SetActive(true);
            panel.Find("Message").gameObject.SetActive(false);
            panel.Find("Title").GetComponent<TMPro.TMP_Text>().text=title;
            panel.Find("Description").GetComponent<TMPro.TMP_Text>().text=description;
            var price=panel.Find("Costs");
            price.gameObject.SetActive(costs.Length!=0);
            if(costs.Length!=0)UIManager.DrawCosts(price,costs);
            button=panel.Find("Container/Button").GetComponent<UnityEngine.UI.Button>();
            button.interactable=action!=null;
            button.onClick.AddListener(delegate{Select(building);});
            row.SetActive(true);
            return null;
        }
        internal Action action;
        internal ResourceAmount[] costs;
        internal Sprite icon;
        TMPro.TextMeshProUGUI label;
        UnityEngine.UI.Button button;
        public override bool IsButton(){return !storage;}
        public override GameObject Draw(Building b){
            if(storage)return StoragePanel(b);
            var row=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("UI/SelectionButton"),GetOverlaySelection());
            row.transform.Find("TextName").GetComponent<TMPro.TextMeshProUGUI>().text=title;
            label=row.transform.Find("TextDescription").GetComponent<TMPro.TextMeshProUGUI>();
            label.text=description;
            var image=row.transform.Find("Image").GetComponent<UnityEngine.UI.Image>();
            image.sprite=icon;image.preserveAspect=true;
            row.SetActive(true);
            if(costs.Length==5)DrawLodgeBill(label,costs);else if(costs.Length>0)UIManager.DrawCosts(row.transform.Find("Cost"),costs);
            button=row.GetComponent<UnityEngine.UI.Button>();
            button.interactable=action!=null;
            if(info){
                var colors=button.colors;colors.disabledColor=colors.normalColor;button.colors=colors;
                row.GetComponent<CanvasGroup>().alpha=1f;
            }else if(action==null)row.GetComponent<CanvasGroup>().alpha=.6f;
            return row;
        }
        public override void Select(Building b){
            if(b==null||button==null||!button.interactable||!OverlayManager.Instance.IsOpen())return;
            button.interactable=false;
            try{action();}
            catch(Exception e){if(label!=null)label.text=e.Message;if(button!=null)button.interactable=true;UltimateChanges.Self.Report("Facility action: "+e.Message);}
        }
    }
    internal List<UIBuildingOverlayElement> ExtraOptions(BuildingCity b,List<UIBuildingOverlayElement> original,string caption){
        if(original.Exists(x=>x is FacilityAction)||b.ShouldRemove())return original;
        int k=CampaignRules.District(b);
        if(k>0&&b is BuildingDecoration)return original;
        Mod.SyncLanguage();
        var w=new FacilityWindow{rewardIcon=RewardIcon,trainingIcon=TrainingIcon,building=b,cs=UCText.Czech,icon=k>=9?Wing(k):k>0?House(k,16):Ornament(0),hostTitle=caption,host=original};
        return w.Extend();
    }
    internal static void BossTraits(string key,bool cs,List<string> names,List<string> details,List<int> icons){
            Func<string,string,string> T=(en,cz)=>cs?cz:en;
            var rules=CampaignRules.Current;

            Action<int,string,string> push=delegate(int icon,string name,string hint){icons.Add(icon);names.Add(name);details.Add(hint);};
            int element=(int)rules.Read("Bosses.element",key);
            if(element>=0)push(105,T("Element","Živel"),(cs?new[]{"Žádný","Oheň","Voda","Blesk","Led","Jed","Rostlina","Země","Světlo","Tma"}:new[]{"None","Fire","Water","Lightning","Ice","Poison","Plant","Earth","Light","Dark"})[element]);
            float heal=rules.Read("Bosses.rushHeal",key),armor=rules.Read("Bosses.rushArmor",key),summon=rules.Read("Bosses.rushSummon",key),rage=rules.Read("enrage");
            if(heal>0)push(103,T("Regeneration","Regenerace"),"+"+heal+" % HP / s");
            if(armor>0)push(100,T("Physical defense","Fyzická obrana"),"+"+armor);
            if(summon>0)push(101,T("Summons","Posily"),T("Every ","Každých ")+summon+" s");
            if(rules.Read("Bosses.rushPhase",key)>0)push(107,T("Ambush","Přepadení"),T("2 allies below 50% HP","2 posily pod 50 % HP"));
            if(rage>0)push(102,T("Enraged","Zuřivost"),T("Damage up to +","Útok až +")+rage+" %");
    }
    sealed partial class FacilityWindow {
        internal Func<int,Sprite> rewardIcon;
        internal Func<string,Sprite> trainingIcon;
        internal List<UIBuildingOverlayElement> host;
        internal string hostTitle;
        internal List<UIBuildingOverlayElement> Extend(){
            var result=new List<UIBuildingOverlayElement>(host);
            int k=CampaignRules.District(building);
            var castle=building as BuildingCastle;
            if(castle!=null){
                var state=CampaignRules.Run;
                if(state!=null&&castle.GetUpgradeAmount()==3&&state.CastleStorageTier<2){
                    int tier=state.CastleStorageTier;
                    bool free=CampaignRules.Current.HasMode("Sandbox");
                    int cost=free?0:CampaignRules.CastlePrice(tier);
                    Action order=delegate{Done(delegate{CampaignRules.UpgradeCastleStorage(castle,state,tier,free);});};
                    bool night=DaytimeManager.Instance.IsNight();
                    Add(T("Castle storage","Hradní sklad"),(tier==0?"32 → 64":"64 → 128")+(night?T(" · Daylight only"," · Pouze ve dne"):""),night?null:order,ResourceType.Ingot,cost);
                    var panel=(FacilityAction)rows[rows.Count-1];panel.storage=true;
                    rows.Clear();
                    int index=result.FindIndex(x=>x is UIBuildingOverlayElementUpgrade);
                    if(index<0)result.Add(panel);else result[index]=panel;
                }
                Add(T("Kingdom","Království"),T("Manage the city","Správa města"),Town);
            }
            if(k>0)Add(FacilityNames(cs)[k],T("Open annex","Otevřít přístavbu"),delegate{Main(false);});
            else {
                bool night=DaytimeManager.Instance.IsNight();
                Add(T("Annexes","Přístavby"),night?T("Daylight only","Pouze ve dne"):T("Construction","Stavba"),night?null:(Action)delegate{Annex(9);});
            }
            result.AddRange(rows);rows.Clear();return result;
        }
        void Host(){
            rows.AddRange(Extend());title=hostTitle;Show();
        }
        void ReturnTo(Action go){Add(T("Back","Zpět"),building.GetTitle(),go);}
        void Done(Action perform){perform();OverlayManager.Instance.Confirm();}
        void Annex(int start){
            title=T("Annexes","Přístavby");
            for(int i=start;i<Math.Min(start+3,19);i++){
                int k=i>=15?i+8:i;
                bool taken=CampaignRules.Built(k);
                Add(FacilityNames(cs)[k],taken?T("Already built","Už stojí"):FacilityHints(cs)[k],taken?null:(Action)delegate{
                    Done(delegate{CampaignRules.Construct(building,k);});
                },ResourceType.Coins,CampaignRules.AnnexCost(building,k),UltimateChanges.Self.canvasDriver.Wing(k));
            }
            Add(T("More","Další"),((start-9)/3+1)+" / 4",delegate{Annex(start==18?9:start+3);});
            if(CampaignRules.Removable(building))Add(T("Demolish","Zbourat"),building.GetTitle(),delegate{
                Add(T("Confirm","Potvrdit"),building.GetTitle(),delegate{OverlayManager.Instance.Confirm();CampaignRules.Demolish(building);});
                ReturnTo(Host);Show();
            });
            ReturnTo(Host);Show();
        }
        void Town(){
            title=T("Kingdom","Království");
            if(CampaignRules.Rush&&CampaignRules.Run!=null)Add("Boss Rush",T("Victories ","Vítězství ")+CampaignRules.Run.BossWins,ScoutBoss);
            else if(CampaignRules.DraftReady)Add(T("Reward","Odměna"),T("Choose a bonus","Vybrat bonus"),delegate{Rewards(false);});
            else if(ActiveCards().Count>0)Add(T("Run bonuses","Bonusy výpravy"),T("View totals","Zobrazit součty"),delegate{Totals(0,Town);});
            bool day=!DaytimeManager.Instance.IsNight();
            Add(T("Recruitment","Nábor"),T("Workers and carriers","Dělníci a přepravci"),day?(Action)Workers:null);
            var state=CampaignRules.Run;
            Add(T("Royal court","Královský dvůr"),T("Decrees, trips, treasury","Výnosy, výpravy, pokladnice"),day?(Action)Court:null);
            Add(T("Equipment","Výbava"),T("Manage items","Správa předmětů"),day?(Action)delegate{Equipment(0,0);}:null);
            ReturnTo(Host);Show();
        }
        void ScoutBoss(){
            title="Boss Rush";
            int day,slot;
            var boss=CampaignRules.Forecast(out day,out slot);
            var state=CampaignRules.Run;
            if(boss!=null){
                string key=CampaignRules.TypeKey(boss);
                Add(boss.GetName(false),T("Day ","Den ")+day+T(" · Fight "," · Boj ")+(slot+1),delegate{Traits(key,0);},ResourceType.None,0,boss.GetIcon());
            }
            if(CampaignRules.DraftReady)Add(T("Rewards","Odměny"),CampaignRules.RewardReady?T("Waiting ","Čeká ")+(state.BossWins-state.BossClaims):T("Daily bonus","Denní bonus"),delegate{Rewards(false);});
            Add(T("Victories ","Vítězství ")+state.BossWins,T("Claimed ","Vybráno ")+state.BossClaims,ActiveCards().Count==0?null:(Action)delegate{Totals(0,ScoutBoss);});
            ReturnTo(Town);Show();
        }
        void Traits(string key,int start){
            title=T("Boss traits","Vlastnosti bosse");
            var names=new List<string>();var details=new List<string>();var icons=new List<int>();
            BossTraits(key,cs,names,details,icons);
            Action<string,string> push=delegate(string name,string hint){names.Add(name);details.Add(hint);};
            if(names.Count==0)push(T("Standard","Běžný"),T("No extra traits","Bez úprav"));
            for(int j=start;j<Math.Min(start+3,names.Count);j++)Add(names[j],details[j],null);
            if(names.Count>3)Add(T("More","Další"),start==0?"1 / 2":"2 / 2",delegate{Traits(key,start==0?3:0);});
            ReturnTo(ScoutBoss);Show();
        }
        void Workers(){
            title=T("Recruitment","Nábor");
            int price=CampaignRules.Current.HasMode("Sandbox")?0:(int)CampaignRules.Current.Read("wage");
            var jobs=JobManager.Instance;
            for(int i=0;i<2;i++){
                bool carrier=i==1;
                Add(carrier?T("Carrier","Přepravce"):T("Worker","Dělník"),T("Temporary hire","Dočasná výpomoc")+" · "+(carrier?jobs.GetCarrierAmount():jobs.GetWorkerAmount()),delegate{Done(delegate{CampaignRules.Hire(carrier);});},ResourceType.Coins,price);
            }
            ReturnTo(Town);Show();
        }
        string LawName(int id){
            return (cs?new[]{"Volné místo","Průmyslová revoluce","Obchodní cesty","Vojenský výcvik","Královská stráž","Velká sklizeň","Královská daň","Tajemný výzkum","Nadvláda monster","Mistři stavitelé","Noční směna"}:
                new[]{"Empty slot","Industrial Revolution","Trade Routes","Military Training","Royal Guard","Great Harvest","Royal Tax","Arcane Research","Monster Dominion","Master Builders","Night Shift"})[id];
        }
        string LawHint(int id){
            return (cs?new[]{"Vybrat výnos","Výroba o 25 % rychlejší","Přeprava +50 %, náklad +1","Jednotky +25 % XP","Armáda +15 % života","+1 za 4 stejná jídla","Ráno +5 mincí, nálada −2","Živelný zásah +20 %","Zajetí +10 bodů před vzácností","Stavby o 20 % levněji","Práce do večera za 1 jídlo"}:
                new[]{"Choose a decree","Production speed +25%","Hauling +50%, cargo +1","Unit XP +25%","Army HP +15%","+1 per 4 of each food","Dawn +5 coins, mood −2","Elemental hits +20%","Capture +10 pts before rarity","Construction costs −20%","Work until night for 1 food"})[id];
        }
        Sprite Seal(int id){return id==0?icon:rewardIcon(new[]{0,5,4,0,1,5,4,2,3,5,4}[id]);}
        void Court(){
            var s=CampaignRules.Run;
            title=T("Royal court","Královský dvůr");
            bool ready=building.GetUpgradeAmount()>0;
            Add(T("Royal decrees","Královské výnosy"),ready?T("Active ","Aktivní ")+Array.FindAll(s.Decrees,x=>x>0).Length+"/"+(1+s.ExtraDecrees):T("Upgrade the castle","Vylepši hrad"),ready?(Action)Laws:null);
            Add(T("Expeditions","Výpravy"),s.TripKind==0?T("Send a unit","Vyslat jednotku"):CampaignRules.CampaignDay>=s.TripDay?T("Collect reward","Vyzvednout odměnu"):T("Return on day ","Návrat v den ")+s.TripDay,delegate{Trips(0);});
            Add(T("Royal treasury","Královská pokladnice"),s.BetDay<1?T("Wager 5 coins","Vsadit 5 mincí"):s.BetResult<0?T("Draw at dawn","Losování ráno"):T("Last payout ","Vyplaceno ")+s.BetResult,Treasury);
            Add(T("Back","Zpět"),T("Kingdom","Království"),Town);Show();
        }
        void Laws(){
            title=T("Royal decrees","Královské výnosy");
            var s=CampaignRules.Run;
            for(int i=0;i<=s.ExtraDecrees;i++){
                int slot=i,id=s.Decrees[i];
                Add(LawName(id),LawHint(id),delegate{PickLaw(slot,1);},ResourceType.None,0,Seal(id));
            }
            if(s.ExtraDecrees<2){
                int slot=s.ExtraDecrees+1;
                var order=CampaignRules.LawOrder(slot,0);
                Add(T("Unlock slot ","Odemknout místo ")+(slot+1),T("For this run","Pro tuto výpravu"),delegate{Done(order);},ResourceType.Ingot,10*slot);
            }
            Add(T("Back","Zpět"),T("Royal court","Královský dvůr"),Court);Show();
        }
        void PickLaw(int slot,int start){
            title=T("Decree ","Výnos ")+(slot+1);
            var s=CampaignRules.Run;
            for(int i=start;i<=Math.Min(10,start+2);i++){
                int id=i,price=CampaignRules.LawCost(s,slot,id);
                var order=CampaignRules.LawOrder(slot,id);
                Add(LawName(id),price<0?T("Active","Aktivní"):LawHint(id),order==null?null:(Action)delegate{
                    title=LawName(id);
                    Add(LawName(id),LawHint(id),null,ResourceType.None,0,Seal(id));
                    Add(T("Enact","Vyhlásit"),LawName(s.Decrees[slot]),delegate{Done(order);},ResourceType.Coins,price);
                    Add(T("Back","Zpět"),T("Decrees","Výnosy"),delegate{PickLaw(slot,start);});Show();
                },ResourceType.None,0,Seal(id));
            }
            Add(T("More","Další"),(start/3+1)+" / 4",delegate{PickLaw(slot,start==10?1:start+3);});
            Add(T("Back","Zpět"),T("Decrees","Výnosy"),Laws);Show();
        }
        void Treasury(){
            var s=CampaignRules.Run;
            title=T("Royal treasury","Královská pokladnice");
            Add(T("Payout at dawn","Výplata ráno"),"0× 65 %  /  2× 20 %",null);
            Add(T("Higher payouts","Vyšší výplaty"),"3× 10 %  /  4× 5 %",null);
            if(s.BetDay>=1)Add(T("Day ","Den ")+s.BetDay,s.BetResult<0?T("Pending","Čeká na ráno"):T("Paid ","Vyplaceno ")+s.BetResult,null);
            if(s.BetDay<CampaignRules.CampaignDay)Add(T("Place wager","Vsadit"),T("Once a day","Jednou denně"),delegate{Done(delegate{CampaignRules.Wager(s);});},ResourceType.Coins,5);
            Add(T("Back","Zpět"),T("Royal court","Královský dvůr"),Court);Show();
        }
        void Trips(int n){
            var s=CampaignRules.Run;title=T("Expeditions","Výpravy");
            if(s.TripKind!=0){
                int day=s.TripDay;
                bool ready=CampaignRules.CampaignDay>=day;
                string loot=s.TripKind==1?T("Wood and stone ","Dřevo a kámen ")+s.TripStock:T("Relic","Relikvie");
                if(s.TripKind==2&&ready&&!CampaignRules.CanHuntRelic())loot=T("Wood and stone","Dřevo a kámen");
                Add(loot,T("Return on day ","Návrat v den ")+day,null);
                foreach(var unit in UnitManager.Instance.GetAllUnits())if(unit!=null&&unit.GetIdentifier()==s.TripUnit)Add(unit.GetName(false),T("Away","Na výpravě"),null,ResourceType.None,0,unit.GetIcon());
                if(ready)Add(T("Collect reward","Vyzvednout"),loot,delegate{Done(delegate{CampaignRules.ClaimTrip(s,day);});});
            }else{
                var units=Array.FindAll(UnitManager.Instance.GetAllUnits(),CampaignRules.Scout);
                if(units.Length==0)Add(T("No scouts","Nikdo není volný"),T("Recruit a unit","Najmi jednotku"),null);
                else{
                    n%=units.Length;
                    var u=units[n];
                    Add(u.GetName(false),units.Length>1?T("Next unit","Další jednotka"):T("Selected unit","Vybraná jednotka"),units.Length>1?(Action)delegate{Trips(n+1);}:null,ResourceType.None,0,u.GetIcon());
                    Add(T("Supplies · 2 days","Zásoby · 2 dny"),T("4 wood + 4 stone","4 dřeva + 4 kameny"),delegate{Done(delegate{CampaignRules.Depart(s,u,1);});});
                    bool eligible=CampaignRules.CanHuntRelic();
                    Add(T("Relic · 3 days","Relikvie · 3 dny"),eligible?T("Random relic","Náhodná relikvie"):T("None available","Žádná dostupná"),eligible?(Action)delegate{Done(delegate{CampaignRules.Depart(s,u,2);});}:null);
                }
            }
            Add(T("Back","Zpět"),T("Royal court","Královský dvůr"),Court);Show();
        }

        void Equipment(int n,int page){
            var army=new List<UnitBase>();
            foreach(var unit in UnitManager.Instance.GetAllUnits())if(unit!=null&&unit.CanEquipItem()&&!army.Contains(unit))army.Add(unit);
            title=T("Equipment","Výbava");
            if(army.Count>0){
                n%=army.Count;
                var u=army[n];title=u.GetName(false);
                var items=u.GetItems();
                var bag=ItemManager.Instance.GetDragItems().FindAll(x=>x!=null);
                int count=items.Count+bag.Count;
                for(int i=page;i<Math.Min(count,page+3);i++){
                    int index=i;
                    bool equipped=i<items.Count;
                    var loose=equipped?null:bag[i-items.Count];
                    string id=loose==null?items[i]:loose.GetItemIdentifier();
                    var item=AddressablesManager.Instance.GetItem(id);
                    if(item==null)continue;
                    Action change=delegate{Done(delegate{if(equipped)CampaignRules.Unequip(u,index,id);else CampaignRules.Equip(u,loose,id);});};
                    Add(item.GetTitle(),loose==null?T("Unequip","Sundat"):T("Equip","Nasadit"),loose==null||ItemManager.Instance.CanHoldItem(u,item)?change:null,ResourceType.None,0,item.GetIcon());
                }
                if(count==0)Add(T("Empty","Prázdné"),T("No items","Žádné předměty"),null);
                if(count>3)Add(T("More items","Další předměty"),(page/3+1)+" / "+((count+2)/3),delegate{Equipment(n,page+3>=count?0:page+3);});
                if(army.Count>1)Add(T("Next unit","Další jednotka"),(n+1)+" / "+army.Count,delegate{Equipment(n+1,0);});
            }else Add(T("No units","Žádné jednotky"),T("Cannot equip","Bez možnosti výbavy"),null);
            ReturnTo(Town);Show();
        }
        internal BuildingCity building;
        internal Sprite icon;
        internal bool cs;
        int kind;
        string title;
        readonly System.Collections.Generic.List<UIBuildingOverlayElement> rows=new System.Collections.Generic.List<UIBuildingOverlayElement>();
        string T(string en,string cz){return cs?cz:en;}
        void Add(string name,string hint,Action run,ResourceType type=ResourceType.None,int amount=0,Sprite picture=null,bool preview=false){
            var cost=type==ResourceType.None||amount==0?new ResourceAmount[0]:new[]{new ResourceAmount(type,amount)};
            if(!preview&&cost.Length>0&&(type==ResourceType.Coins?ResourceManager.Instance.GetCoins():ResourceManager.Instance.GetResourceAvailableAmount(type,true))<amount)run=null;
            rows.Add(new FacilityAction{title=name,description=hint,icon=picture==null?icon:picture,action=run,costs=cost,info=preview});
        }
        void Show(bool first=false){
            var m=OverlayManager.Instance;
            var list=new System.Collections.Generic.List<UIBuildingOverlayElement>(rows);
            if(first)m.OverlayVariable(building,list,title);
            else{m.GetOverlaySelection().GetComponent<UIOverlayVariable>().Generate(building,list,title);ClickSound();}
            rows.Clear();
        }
        List<int> ActiveCards(){
            var ids=new List<int>();
            for(int i=0;i<8;i++)if(CampaignRules.Cards(i)>0)ids.Add(i);
            return ids;
        }
        void Totals(int start,Action back){
            title=T("Run bonuses","Bonusy výpravy");
            var ids=ActiveCards();
            var labels=RewardLabels();
            for(int i=start;i<Math.Min(start+3,ids.Count);i++){
                int id=ids[i],count=CampaignRules.Cards(id);
                Add(labels[id],T("Picks ","Karty ")+count+(id>=6?T(" · Claimed"," · Získáno"):" / +"+CampaignRules.RewardPercent(id,count)+" %"),null,ResourceType.None,0,rewardIcon(id));
            }
            if(ids.Count>3)Add(T("More","Další"),(1+start/3)+" / "+((ids.Count+2)/3),delegate{Totals(start+3<ids.Count?start+3:0,back);});
            Add(T("Back","Zpět"),T("Return","Vrátit se"),back);
            Show();
        }
        internal void Rewards(bool first=true){
            bool boss=CampaignRules.RewardReady;
            var offer=CampaignRules.Offer();
            title=boss?T("Boss reward","Odměna za bosse"):T("Daily bonus","Denní bonus");
            var labels=RewardLabels();
            foreach(int id in offer.cards){
                int card=id;
                Add(labels[id],card==6?T("Gain an unlocked relic","Získáš odemčenou relikvii"):card==7?T("Appears by the castle","Objeví se u hradu"):T("New total +","Nově celkem +")+CampaignRules.RewardPercent(card,1L+CampaignRules.Cards(card))+" %",delegate{
                    offer.Choose(card);
                    OverlayManager.Instance.Confirm();
                },ResourceType.None,0,rewardIcon(card));
            }
            if(offer.CanRewrite())Add(T("Reroll","Přelosovat"),T("Once a day","Jednou denně"),delegate{offer.Rewrite();Rewards(false);});
            if(ActiveCards().Count>0)Add(T("Run bonuses","Bonusy výpravy"),T("View totals","Zobrazit součty"),delegate{Totals(0,delegate{Rewards(false);});});
            if(!first&&host!=null)ReturnTo(Town);Show(first);
        }
        internal static string SkillName(string path,bool cz){
            switch(path){
                case "Sniper":return cz?"Značka":"Spotter";
                case "Frost Mage":return cz?"Střepiny":"Shards";
                case "Paladin":return cz?"Záře":"Radiance";
                case "Guardian":return cz?"Krytí":"Guard";
                case "Berserker":return cz?"Vzpruha":"Rally";
                case "Ranger":return cz?"Jed":"Venom";
                case "Elementalist":return cz?"Žár":"Embers";
                case "Pyromancer":return cz?"Zapálení":"Ignite";
                case "Storm Mage":return cz?"Výboj":"Shock";
                case "Assassin":return cz?"Stín":"Shadow";
                case "Beastmaster":return cz?"Smečka":"Pack";
                case "Engineer":return cz?"Věž":"Turret";
                case "Necromancer":return cz?"Oživení":"Raise spirit";
                case "Blood Mage":return cz?"Oběť":"Blood pact";
                case "Druid":return cz?"Hájek":"Grove";
                case "Summoner":return cz?"Duch":"Spirit";
                default:return path;
            }
        }
        internal static string SkillPreview(string path,bool cz){
            switch(path){
                case "Sniper":return cz?"Značka na 3 s. Další zásah jiného spojence má +35 % poškození.":"Marks for 3s. Another ally's next hit deals +35% damage.";
                case "Frost Mage":return cz?"Mráz 20 % mimo bossy. Zásah do zmrzlého cíle vyšle střepy za 55 % jednou za 2 s.":"20% freeze except bosses. Frozen hits splash 55% damage once per target every 2s.";
                case "Paladin":return cz?"Světelný útok má 25% šanci způsobit záři.":"Light attacks have a 25% chance to inflict Radiance.";
                case "Guardian":return cz?"Kryje až 25 % přímé rány spojenci poblíž. Každý 3. zásah mimo bossy omráčí.":"Takes up to 25% of nearby allies' direct hits. Stuns on every third non-boss hit.";
                case "Berserker":return cz?"Zásah léčí 8 % max. HP, nejvýš do poloviny zdraví.":"Hits heal 8% of max HP, up to half health.";
                case "Ranger":return cz?"Střela navíc. Každý 4. zásah otráví cíl.":"One extra shot. Every fourth hit poisons the target.";
                case "Elementalist":return cz?"Oheň. Plocha +35 %, trvání efektů +25 %.":"Fire attacks. +35% area and +25% effect duration.";
                case "Pyromancer":return cz?"Oheň. 45% šance zapálit cíl. Plocha +20 %.":"Fire attacks have a 45% burn chance. +20% area.";
                case "Storm Mage":return cz?"Blesk. Zásah navíc a 30% šance na šok.":"Lightning. One extra hit and a 30% shock chance.";
                case "Assassin":return cz?"Každých 6 s stín zasáhne cíl s nejméně HP za 150 % útoku.":"Every 6s a shadow hits the foe with the least HP for 150% damage.";
                case "Beastmaster":return cz?"Blízká najatá monstra dávají o 25 % vyšší poškození.":"Nearby recruited monsters deal 25% more damage.";
                case "Engineer":return cz?"Každých 12 s postaví věž. Po dobu 8 s střílí za 50 % útoku každou sekundu.":"Every 12s builds a turret for 8s. It fires once per second for 50% damage.";
                case "Necromancer":return cz?"Zabitím běžného nepřítele získá na 8 s jeho ducha. Nejvýš jeden najednou.":"Raises one slain regular foe as a spirit for 8s. Only one at a time.";
                case "Blood Mage":return cz?"Za 5 % max. HP posílí zásah o 60 %. Nejvýš jednou za 2 s.":"Spends 5% max HP for a 60% stronger hit, at most once every 2s.";
                case "Druid":return cz?"Každých 10 s vytvoří hájek. Léčí 4 % max. HP za sekundu po dobu 5 s.":"Every 10s a grove heals nearby allies for 4% max HP per second for 5s.";
                case "Summoner":return cz?"Každých 12 s vyvolá na 9 s ducha se 40 % útoku.":"Every 12s calls a spirit for 9s. It deals 40% damage per hit.";
                default:return "";
            }
        }
        void PreviewTraining(List<UnitBase> units,int n,int choice){
            var u=units[n];
            var v=CampaignRules.Record(u);
            int rank=v==null?0:v.Ranks;
            int price=CampaignRules.TrainingPrice(u);
            string[] paths,labels,perks;
            Specializations(u,v,out paths,out labels,out perks);
            string path=paths[choice],key=CampaignRules.TypeKey(u);
            Func<string,string> change=stat=>CampaignRules.RankChange(path,rank,key,stat).ToString("+0.#;-0.#;0")+"%";
            title=labels[choice];
            string unitName=u.GetName(false);
            if(title.Length+unitName.Length<=19)title+=" · "+unitName;
            string effect=SkillPreview(path,cs);
            string caption=SkillName(path,cs);
            if(path=="Sniper"||path=="Frost Mage"){
                bool frost=path=="Frost Mage";
                string owner=frost?CampaignRules.Current.ShatterType:CampaignRules.Current.ScoutType;
                caption+=" · "+(owner==key?T("Assigned","Přiřazeno"):T("Off","Vypnuto"));
                if(owner!=key)effect+=rank==0?T(" Assign after training."," Přiřaď po výcviku."):T(" Assign in Training."," Přiřaď ve výcviku.");
            }
            Add(caption,effect==""?perks[choice]:effect,null,ResourceType.None,0,trainingIcon(path));
            Add(T("Health / damage","Životy / útok"),change("hp")+" / "+change("damage"),null,ResourceType.None,0,rewardIcon(0));
            Add(T("Range / cooldown","Dosah / prodleva"),change("range")+" / "+change("cooldown"),null,ResourceType.None,0,rewardIcon(3));
            foreach(var row in rows)if(row is FacilityAction)((FacilityAction)row).info=true;
            var order=CampaignRules.TrainingOrder(u,path);
            bool affordable=ResourceManager.Instance.GetCoins()>=price;
            Add(T("Confirm rank ","Potvrdit hodnost ")+(rank+1),!affordable?T("Not enough coins","Chybí mince"):rank==0?T("Locks this path","Trvalá volba"):unitName,delegate{
                order();
                OverlayManager.Instance.Confirm();
            },ResourceType.Coins,price,u.GetIcon());
            Add(T("Back","Zpět"),unitName,delegate{Train(units,n,choice/2*2);});
            Show();
        }
        void Train(System.Collections.Generic.List<UnitBase> units,int n,int start=0){
            var u=units[n];
            var v=CampaignRules.Record(u);
            int cap=CampaignRules.RankLimit(u),rank=v==null?0:v.Ranks;
            string[] paths,labels,perks;
            Specializations(u,v,out paths,out labels,out perks);
            int active=CampaignRules.ActiveRank(rank,cap);
            string hint=T("Rank ","Hodnost ")+CampaignRules.RankLabel(rank,cap,cs);
            Add(u.GetName(false),hint,null,ResourceType.None,0,u.GetIcon());
            if(rank>0)start=Math.Max(0,Array.IndexOf(paths,v.Path));
            for(int i=start;i<Math.Min(paths.Length,start+2);i++){
                string path=paths[i];
                if(rank>0&&path!=v.Path)continue;
                string issue=CampaignRules.TrainingIssue(u,path,cs);
                int choice=i;
                Add(labels[i],issue??(SkillName(path,cs)+" · "+T("Rank ","Hodnost ")+(rank+1)),issue==null?(Action)delegate{PreviewTraining(units,n,choice);}:null,ResourceType.None,0,trainingIcon(path));
            }
            if(rank==0)Add(T("More paths","Další směry"),(1+start/2)+" / "+((paths.Length+1)/2),delegate{Train(units,n,start+2>=paths.Length?0:start+2);});
            if(active>0&&CampaignRules.BeatLength(v.Path)>0){
                int remaining=CampaignRules.BeatLength(v.Path)-v.Rhythm;
                Add(v.Path=="Guardian"?T("Shield bash","Úder štítem"):T("Venom","Jed"),T("Hits left ","Zbývá zásahů ")+remaining,null);
            }else if(active>0&&v.Path=="Berserker")Add(T("Rally","Vzpruha"),T("+8% up to half HP","+8 % do půlky HP"),null);
            if(active>0&&(v.Path=="Sniper"||v.Path=="Frost Mage")){
                bool frost=v.Path=="Frost Mage";
                string id=CampaignRules.TypeKey(u);
                var current=CampaignRules.Current;
                string owner=frost?current.ShatterType:current.ScoutType;
                Add(frost?T("Ice shards","Střepiny"):T("Spotter","Značka"),owner==id?T("Remove from type","Odebrat typu"):T("Assign to type","Přiřadit typu"),delegate{
                    var next=CampaignRules.Copy();
                    if(frost)next.ShatterType=owner==id?null:id;else next.ScoutType=owner==id?null:id;
                    CampaignRules.Commit(next);Train(units,n);
                });
            }
            if(units.Count>1)Add(T("Next unit","Další jednotka"),(n+1)+" / "+units.Count,delegate{Train(units,(n+1)%units.Count);});
            Back();Show();
        }
        void Skies(int start){
            title=T("Tomorrow","Zítra");
            for(int i=start;i<Math.Min(13,start+3);i++){
                int desired=i;
                string issue=CampaignRules.RitualIssue(desired,cs);
                var data=Helper.Instance.GetWeatherData((SuperFantasyKingdom.Weather.WeatherTypes)desired);
                var apply=CampaignRules.Ritual(building,desired);
                Add(CampaignRules.SkyName(desired,cs),issue??T("1 catalyst","1 katalyzátor"),issue==null?(Action)delegate{
                    title=CampaignRules.SkyName(desired,cs);
                    Add(T("Set forecast","Změnit počasí"),T("Spend 1 catalyst","Spotřebuje 1 katalyzátor"),delegate{Done(apply);},ResourceType.None,0,data==null?null:data.icon);
                    Add(T("Back","Zpět"),T("Weather","Počasí"),delegate{Skies(start);});
                    Show();
                }:null,ResourceType.None,0,data==null?null:data.icon);
            }
            Add(T("More","Další"),(start/3+1)+" / 5",delegate{Skies(start+3>=13?0:start+3);});
            Back();Show();
        }
        void Jewels(int page,bool night){
            bool free=CampaignRules.Current.HasMode("Sandbox");
            bool ready=!night&&(free||ResourceManager.Instance.GetResourceAvailableAmount(ResourceType.Ingot,true)>=(kind==24?3:2));
            if(kind==24){
                Add(T("Craft item","Vyrobit předmět"),T("At the castle","U hradu"),!ready?null:(Action)delegate{Done(delegate{CampaignRules.Jewel(building,null,0,null);});},ResourceType.Ingot,free?0:3);
                return;
            }
            Add(T("One rune per unit","Jedna runa na jednotku"),T("Every third hit","Každý třetí zásah"),null,ResourceType.None,0,null,true);
            int count=0;
            foreach(var unit in UnitManager.Instance.GetAllUnits()){
                if(unit==null||unit.IsDead()||unit.IsAway()||!unit.CanEquipItem())continue;
                var u=unit;var gear=u.GetItems();
                for(int j=0;j<gear.Count;j++){
                    int slot=j;string id=gear[j];if(string.IsNullOrEmpty(id))continue;
                    var item=AddressablesManager.Instance.GetItem(id);
                    if(item==null)continue;
                    int pos=count++;if(pos<page||pos>=page+3)continue;
                    var v=CampaignRules.Record(u);
                    string effect=v!=null&&v.Rune>0&&v.RuneSlot==slot&&v.RuneItem==id?(cs?new[]{"","Oheň","Led","Blesk","Jed"}:new[]{"","Fire","Ice","Shock","Poison"})[v.Rune]:T("Random","Náhodný");
                    Add(item.GetTitle(),u.GetName(false)+" · "+effect,!ready?null:(Action)delegate{CampaignRules.Jewel(building,u,slot,id);Main(false);},ResourceType.Ingot,free?0:2,item.GetIcon());
                }
            }
            if(count==0)Add(title,T("Equip an item first","Nejdřív nasaď předmět"),null);
            if(count>3)Add(T("More","Další"),(page/3+1)+" / "+((count+2)/3),delegate{Jewels(page+3<count?page+3:0,DaytimeManager.Instance.IsNight());Back();Show();});
        }
        void Back(){Add(T("Back","Zpět"),title,delegate{Main(false);});}
        internal void Main(bool first){
            kind=CampaignRules.District(building);if(kind<=0)return;
            title=FacilityNames(cs)[kind];
            var r=CampaignRules.Run;
            if(CampaignRules.FitsPlot(kind,true)){GrandMenu(first);return;}
            bool night=DaytimeManager.Instance.IsNight();
            string[] actions=cs?new[]{"","Vyrobit návnadu","Výcvik vojska","Drtivé údery","","Vyrobit prkno","Vyrobit katalyzátor","Polní medicína","Oživit monstrum"}:
                new[]{"","Craft bait","Drill army","Concussive hits","","Make a board","Make catalyst","Field medicine","Raise monster"};
            string[] hints=cs?new[]{"","Dnes +15 % k zajetí","+4 zkušenosti pro vojsko",CampaignRules.WorkHint(r.Forge,true,true),"Dnes 25 % šance na efekt","+1 prkno","Zásoba "+r.Catalysts,CampaignRules.WorkHint(r.Research,false,true),"Ostatky "+r.Remains+"/3"}:
                new[]{"","+15% capture today","+4 XP for the army",CampaignRules.WorkHint(r.Forge,true,false),"25% status chance today","+1 board","In stock "+r.Catalysts,CampaignRules.WorkHint(r.Research,false,false),"Remains "+r.Remains+"/3"};
            if(kind==23||kind==25)Add(title,FacilityHints(cs)[kind],null);
            if(kind==24||kind==26)Jewels(0,night);
            if(kind<15)for(int i=1;i<=(kind==4?3:1);i++){
                int option=i;
                string name=kind>=9?(cs?new[]{"Umlít mouku","Upéct chléb","Vyudit maso","Uvařit pivo","Rozdrtit kámen","Vytavit ingot"}:new[]{"Mill flour","Bake bread","Smoke meat","Brew beer","Crush stone","Smelt ingot"})[kind-9]:kind==4?(cs?new[]{"","Oheň","Led","Jed"}:new[]{"","Fire","Ice","Poison"})[i]:actions[kind];
                string reason=null;
                if(kind==1&&CampaignRules.BaitActive)reason=T("Bait active today","Návnada je aktivní");
                if(kind==3&&r.Forge>=10||kind==7&&r.Research>=10)reason=T("Maximum tier","Nejvyšší stupeň");
                if(kind==6&&r.Allies.Count==0)reason=T("Hire a monster at the barracks","Najmi monstrum v kasárnách");
                if(kind==8)reason=CampaignRules.RaiseIssue(r,CampaignRules.Current,CampaignRules.Model(r.Fallen)!=null,cs);
                if(night)reason=T("Daylight only","Pouze ve dne");
                if(reason==null&&!CampaignRules.OutputFits(kind))reason=T("Storage full or unavailable","Sklad je plný nebo chybí");
                if(reason==null)reason=CampaignRules.MaterialIssue(kind,cs);
                var offered=r.Fallen;
                if(kind==8&&offered!=null)name=T("Raise ","Oživit ")+offered.Species;
                Action craft=delegate{
                    if(kind==8&&(CampaignRules.Run!=r||offered!=r.Fallen))throw new Exception(T("Refresh the offer","Obnov nabídku"));
                    CampaignRules.Craft(building,option);OverlayManager.Instance.Confirm();
                };
                Add(name,reason??(kind>=9?FacilityHints(cs)[kind]:hints[kind]),reason==null?craft:null,CampaignRules.Materials[kind],CampaignRules.Current.HasMode("Sandbox")?0:CampaignRules.Quantities[kind],kind==8&&offered!=null?CampaignRules.Portrait(offered,0):null);
            }
            if(kind==4&&Helper.Instance!=null&&SuperFantasyKingdom.Weather.WeatherManager.Instance!=null){
                int tomorrow=(int)SuperFantasyKingdom.Weather.WeatherManager.Instance.GetRealWeatherTomorrow();
                Add(T("Weather ritual","Rituál počasí"),T("Tomorrow: ","Zítra: ")+CampaignRules.SkyName(tomorrow,cs),night?null:(Action)delegate{Skies(0);});
            }
            if(kind==2){
                var army=new System.Collections.Generic.List<UnitBase>();
                foreach(var u in UnitManager.Instance.GetAllUnits())if(u!=null&&CampaignRules.RankLimit(u)!=0&&!army.Contains(u))army.Add(u);
                if(army.Count>0)Add(T("Specializations","Specializace"),T("Train a unit","Trénovat jednotku"),night?null:(Action)delegate{Train(army,0);});
            }
            if(kind==1||kind==6){
                bool barracks=kind==1||CampaignRules.Built(1);
                var keys=new System.Collections.Generic.List<string>();
                foreach(var p in r.Pens)if(p.Value.Count>0&&CampaignRules.Model(p.Value)!=null)keys.Add(p.Key);
                keys.Sort(StringComparer.Ordinal);
                string why=!barracks?T("Build Monster Barracks","Postav kasárna monster"):night?T("Daylight only","Pouze ve dne"):keys.Count==0?T("No captives","Žádná zajatá monstra"):null;
                Add(kind==6?T("Recruit via Barracks","Nábor z kasáren"):T("Recruit","Nábor"),why??(T("Species: ","Druhy: ")+keys.Count),why!=null?null:(Action)delegate{Hire(keys,0,0);});
            }
            if(kind==1||kind==6){
                var allies=new System.Collections.Generic.List<UnitBase>();
                foreach(var u in UnitManager.Instance.GetAllUnits())if(u!=null&&CampaignRules.Companion(u)!=null)allies.Add(u);
                if(kind==1&&allies.Count>0)Add(T("Tactics","Taktika"),T("Choose targets","Výběr cílů"),delegate{Tactics(allies,0);});
                if(allies.Count>0)Add(T("Evolution","Evoluce"),T("Catalysts: ","Katalyzátory: ")+r.Catalysts,delegate{Evolution(allies,0);});
            }
            var remove=CampaignRules.RemovalOrder(building);
            Add(T("Dismantle","Rozebrat"),T("Refund: ","Vrátí se mincí: ")+CampaignRules.Refund(building),night?null:(Action)delegate{
                Add(T("Confirm removal","Potvrdit odstranění"),CampaignRules.Standalone(building is BuildingDecoration,kind)?T("Free the plot","Uvolnit parcelu"):T("Keep building","Zachovat budovu"),delegate{remove();OverlayManager.Instance.Confirm();});
                Back();Show();
            });
            if(host!=null)ReturnTo(Host);
            Show(first);
        }
        void Evolution(System.Collections.Generic.List<UnitBase> allies,int n){
            var u=allies[n];var c=CampaignRules.Companion(u);int level=CampaignRules.Mutation(u);
            if(c==null){Main(false);return;}
            var catalyst=CampaignRules.EvolutionOrder(u,true);
            var duplicate=CampaignRules.EvolutionOrder(u,false);
            int stock=CampaignRules.Run.Catalysts;
            string hint=u.IsDead()?T("Revive first","Nejdřív oživ"):CampaignRules.AllyVitals(u,cs);
            Add(c.Species+" "+level+"/10 +"+(level*CampaignRules.EvolutionPercent)+"%",hint,null,ResourceType.None,0,CampaignRules.Portrait(c,level));
            if(level<10){
                Add(T("Use catalyst","Použít katalyzátor"),T("Available: ","Zásoba: ")+stock,catalyst!=null?(Action)delegate{Done(catalyst);}:null);
                Add(T("Use duplicate","Použít duplikát"),c.Species+" x "+c.Count,duplicate!=null?(Action)delegate{Done(duplicate);}:null,ResourceType.None,0,CampaignRules.Portrait(c,0));
            }
            if(allies.Count>1)Add(T("Next ally","Další spojenec"),(n+1)+" / "+allies.Count,delegate{Evolution(allies,(n+1)%allies.Count);});
            Back();Show();
        }
        void Tactics(List<UnitBase> allies,int n){
            var ally=allies[n];
            var run=CampaignRules.Run;
            var captive=CampaignRules.Companion(ally);
            if(captive==null){Main(false);return;}
            title=captive.Species+" #"+ally.GetIdentifier();
            int selected=CampaignRules.Tactic(ally);
            string[] names=cs?new[]{"Podle jednotky","Obránce","Lovec","Přizpůsobivý"}:new[]{"Unit default","Defender","Hunter","Adaptive"};
            string[] hints=cs?new[]{"Původní cílení","Nejbližší cíl","Nejméně zdraví","Podle zdraví"}:new[]{"Original targeting","Nearest target","Lowest health","Based on health"};
            Add(names[selected],allies.Count>1?T("Next ally","Další spojenec"):T("Active","Aktivní"),allies.Count>1?(Action)delegate{Tactics(allies,(n+1)%allies.Count);}:null,ResourceType.None,0,CampaignRules.Portrait(captive,CampaignRules.Mutation(ally)));
            for(int i=0;i<4;i++){
                if(i==selected)continue;
                int order=i;
                Add(names[i],hints[i],delegate{
                    if(run!=CampaignRules.Run||ally==null||CampaignRules.Companion(ally)!=captive)throw new Exception(T("Ally unavailable","Spojenec chybí"));
                    CampaignRules.Spend(0);
                    if(order==0)run.Tactics.Remove(ally.GetIdentifier());
                    else run.Tactics[ally.GetIdentifier()]=order;
                    run.Dirty=true;
                    Tactics(allies,n);
                },ResourceType.None,0,CampaignRules.Portrait(captive,CampaignRules.Mutation(ally)));
            }

            Back();Show();
        }
        void HireOffer(List<string> keys,int n,int page,Unit template){
            var run=CampaignRules.Run;
            string key=keys[n];
            var c=run.Pens[key];
            int price=CampaignRules.HirePrice(key);
            string element=
                (cs?new[]{"","Oheň","Voda","Blesk","Led","Jed","Rostlina","Země","Světlo","Tma"}:new[]{"","Fire","Water","Lightning","Ice","Poison","Plant","Earth","Light","Dark"})[(int)CampaignRules.CompanionElement(c.Element)];
            Func<string,string> extra=stat=>"+"+CampaignRules.CompanionValue(c,stat,0,0).ToString("0.##");
            title=c.Species;
            Add(element,T("Armor ","Brnění ")+extra("armor"),null,ResourceType.None,0,CampaignRules.Portrait(c,0));
            Add(T("Health / damage","Životy / útok"),extra("hp")+" / "+extra("damage"),null);
            Add(template.GetName(false),T("Fighting style","Bojový styl"),null,ResourceType.None,0,CampaignRules.Portrait(c,0));
            var hire=CampaignRules.HireOrder(key,template);
            Action accept=hire==null?null:(Action)delegate{Done(hire);};
            string issue=DaytimeManager.Instance.IsNight()?T("Daylight only","Pouze ve dne"):
                !UnitManager.Instance.CanAddUnit(template,false,false)?T("Check army slots","Zkontroluj vojsko"):
                ResourceManager.Instance.GetCoins()<price?T("Not enough coins","Chybí mince"):null;
            Add(T("Recruit","Najmout"),issue??(price==0?T("Free","Zdarma"):T("Join the army","Zařadit do vojska")),issue==null?accept:null,ResourceType.Coins,price,CampaignRules.Portrait(c,0));
            Add(T("Back","Zpět"),T("Fighting styles","Bojové styly"),delegate{Hire(keys,n,page);});
            Show();
        }
        void Hire(System.Collections.Generic.List<string> keys,int n,int page){
            string key=keys[n];var c=CampaignRules.Run.Pens[key];
            var units=new System.Collections.Generic.List<Unit>();
            foreach(var pair in AddressablesManager.Instance.GetAllUnits()){
                var u=pair.Value;
                if(u!=null&&!u.IsHero()&&u.GetEntityIdentifier()==pair.Key&&UnitManager.Instance.CanAddUnit(u,false,false))units.Add(u);
            }
            units.Sort((a,b)=>String.CompareOrdinal(a.GetEntityIdentifier(),b.GetEntityIdentifier()));
            Add(c.Species+" × "+c.Count,keys.Count>1?T("Next species","Další druh"):T("Choose fighting style","Výběr stylu boje"),keys.Count>1?(Action)delegate{Hire(keys,(n+1)%keys.Count,0);}:null,ResourceType.None,0,CampaignRules.Portrait(c,0));
            if(units.Count==0){
                bool full=UnitManager.Instance.GetCurrentHungryUnitsAmount()>=16&&!ResourceManager.Instance.IsEverythingFree();
                Add(T("No available style","Žádný volný styl"),full?T("Army limit reached (16)","Limit armády (16)"):T("Styles already in use","Styly už jsou obsazené"),null);
            }
            if(page>=units.Count)page=0;
            for(int i=page;i<Math.Min(page+3,units.Count);i++){
                var template=units[i];
                Add(template.GetName(false),T("Fighting style","Bojový styl"),delegate{HireOffer(keys,n,page,template);},ResourceType.None,0,CampaignRules.Portrait(c,0));
            }
            if(units.Count>3)Add(T("More styles","Další styly"),(page/3+1)+" / "+((units.Count+2)/3),delegate{Hire(keys,n,page+3);});
            Back();Show();
        }
    }
    object offeredRun;
    int offeredIndex;
    bool offeredBoss;
    float rewardIdle;
    static bool SameOffer(object previous, bool wasBoss, int previousIndex, object run, bool boss, int index){
        return ReferenceEquals(previous,run)&&wasBoss==boss&&previousIndex==index;
    }
    void OfferReward(bool ready){
        var run=CampaignRules.Run;
        if(!ready||run==null||dim.activeSelf||!Session.InGame||CampaignRules.Current.Read("manualRewards")>0){
            rewardIdle=0;return;
        }
        bool boss=CampaignRules.RewardReady;
        int index=boss?run.BossClaims:CampaignRules.CampaignDay;
        if(SameOffer(offeredRun,offeredBoss,offeredIndex,run,boss,index))return;
        if(!Application.isFocused||UnityEngine.Input.anyKey||Time.deltaTime<=0||
           OverlayManager.Instance==null||OverlayManager.Instance.IsOpen()||
           UIManager.Instance==null||!UIManager.Instance.IsWorldInteractable()||
           CityManager.Instance==null||CityManager.Instance.GetCastle()==null||
           (PauseMenuManger.Instance!=null&&PauseMenuManger.Instance.InMenu())){
            rewardIdle=0;return;
        }
        rewardIdle+=Time.unscaledDeltaTime;
        if(rewardIdle<.45f)return;
        rewardIdle=0;
        offeredRun=run;offeredBoss=boss;offeredIndex=index;
        try{ OpenLauncher(); }catch(Exception e){Mod.Report("Reward window: "+e.Message);}
    }
    void OpenLauncher(){
        if(!CampaignRules.DraftReady||!Session.InGame){Toggle();return;}
        if(OverlayManager.Instance.IsOpen()||!UIManager.Instance.IsWorldInteractable())return;
        var castle=CityManager.Instance.GetCastle();
        if(castle==null){Toggle();return;}
        Mod.SyncLanguage();
        var w=new FacilityWindow{rewardIcon=RewardIcon,trainingIcon=TrainingIcon,building=castle,icon=Ornament(CampaignRules.RewardReady?4:6),cs=UCText.Czech};
        offeredRun=CampaignRules.Run;offeredBoss=CampaignRules.RewardReady;offeredIndex=offeredBoss?CampaignRules.Run.BossClaims:CampaignRules.CampaignDay;
        w.Rewards();
    }
    BuildingCity pressedPlot;
    BuildingCity PickFacility(){
        var mouse=UnityEngine.InputSystem.Mouse.current;
        var cam=Camera.main;
        if(mouse==null||cam==null||!UIManager.Instance.IsWorldInteractable())return null;
        var ray=cam.ScreenPointToRay(mouse.position.ReadValue());
        for(int i=1;i<wings.Length;i++){
            var w=wings[i];var host=hosts[i];
            if(w==null||!w.enabled||host==null||host.ShouldRemove()||CampaignRules.District(host)!=i)continue;
            var box=w.bounds;
            if(i>=9&&w.sprite!=null&&w.sprite.rect.height>14){
                var top=box.max;top.y=box.min.y+box.size.y*14f/w.sprite.rect.height;
                box.SetMinMax(box.min,top);
            }
            box.Expand(new Vector3(0,0,.1f));
            if(box.IntersectRay(ray))return host;
        }
        for(int i=1;i<plots.Length;i++){
            var r=plots[i];
            if(r==null||!r.enabled||!r.gameObject.activeInHierarchy)continue;
            var bounds=r.bounds;
            bounds.Expand(new Vector3(0,0,.1f));
            var flag=crests[i];
            if(!bounds.IntersectRay(ray)&&(flag==null||!flag.enabled||!flag.bounds.IntersectRay(ray)))continue;
            var b=r.GetComponentInParent<BuildingDecoration>();
            if(b!=null&&!b.ShouldRemove()&&CampaignRules.District(b)==i)return b;
        }
        return null;
    }
    void CityTick(){
        var mouse=UnityEngine.InputSystem.Mouse.current;
        if(mouse==null||dim.activeSelf||CampaignRules.Run==null||CampaignRules.Run.Districts.Count==0||!Session.InGame||OverlayManager.Instance.IsOpen()){pressedPlot=null;return;}
        if(mouse.leftButton.wasPressedThisFrame)pressedPlot=PickFacility();
        if(mouse.leftButton.wasReleasedThisFrame&&pressedPlot!=null){
            var b=pressedPlot;pressedPlot=null;
            if(PickFacility()==b)OpenFacility(b);
        }
    }
    internal void OpenFacility(BuildingCity b){
        pressedPlot=null;
        if(b==null||dim.activeSelf||CampaignRules.District(b)==0||OverlayManager.Instance.IsOpen())return;
        try{
        Mod.SyncLanguage();
        var window=new FacilityWindow{rewardIcon=RewardIcon,trainingIcon=TrainingIcon,building=b,icon=CampaignRules.FitsPlot(CampaignRules.District(b),true)?Monument(CampaignRules.District(b),CampaignRules.LevelOf(CampaignRules.District(b)),4,16):CampaignRules.District(b)>=9?Wing(CampaignRules.District(b)):House(CampaignRules.District(b),16),cs=UCText.Czech};
        window.Main(true);}catch(Exception e){Mod.Report("Opening building failed: "+e);}
    }
}
