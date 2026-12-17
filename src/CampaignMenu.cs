using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public partial class UltimateChangesCanvas
{
    GameObject workbench,ruleBody;
    Text ruleMessage;
    int tab,rulePage,trainee;
    bool training;
    string filter="",profileName="custom",target;
    readonly string[] tabs={"Modes","Heroes","Units","Equipment","Evolution","Recruitment","Enemies","Bosses","Waves","Elements","Workers","Buildings","Kingdom","Time","Profiles"};
    readonly string[] csTabs={"Režimy","Hrdinové","Jednotky","Vybavení","Evoluce","Nábor","Nepřátelé","Bossové","Vlny","Elementy","Dělníci","Budovy","Království","Čas","Profily"};
    string Caption(int n){return UCText.Czech?csTabs[n]:tabs[n];}
    static string L(string en,string cs){return UCText.Pick(en,cs);}
    internal static readonly string[] titles={"Původní hra","Říše monster","Nekonečné království","Horda","Série soubojů s bossy","Náhodné změny","Výběr bonusů","Drsný režim","Pískoviště","Evoluce","Boj o přežití"};
    internal static string ModeTitle(){
        var mode=CampaignRules.Current.Mode;
        int i=Array.IndexOf(CampaignRules.Modes,mode);
        int more=CampaignRules.Current.ExtraModes.Count;
        return (i<0?mode:L(mode,titles[i]))+(more==0?"":" +"+more);
    }
    bool builtCzech;
    void ChangeLanguage()
    {
        Mod.SetLanguage(!UCText.Czech);RebuildLanguage(true);
    }
    void RebuildLanguage(bool reopen){
        
        filter="";rulePage=0;
        CloseChoices();CloseBench();
        canvasRoot.SetActive(false);Destroy(canvasRoot);
        nav.Clear();rowObjects.Clear();rows.Clear();
        Build();if(reopen){dim.SetActive(true);OpenBench();}
    }
    void CloseBench()
    {
        if(workbench!=null){workbench.SetActive(false);Destroy(workbench);workbench=null;}
    }
    void OpenBench()
    {
        CloseBench();CloseChoices();Session.RefreshTargets();
        workbench=Obj("Campaign",framePanel.transform,0,0,1280,840);
        Box(workbench,Panel);
        var side=Obj("Rules",workbench.transform,0,0,244,840);
        Box(side,Ink);
        Label(side.transform,"ULTIMATE",24,18,200,34,26,White,FontStyle.Bold);
        Label(side.transform,"CHANGES  4.0",24,51,200,32,21,Accent,FontStyle.Bold);
        for(int i=0;i<tabs.Length;i++){
            int n=i;
            var button=Btn(side.transform,Caption(i),14,98+i*43,216,37,delegate{manage=false;districtView=false;confirmRemoval=null;kennels=false;training=false;tab=n;rulePage=0;target=null;filter="";OpenBench();},tab==n?Chosen:Ink,16);
            button.GetComponentInChildren<Text>().alignment=TextAnchor.MiddleLeft;
        }
        Btn(side.transform,L("Live editor & cheats","Editor a cheaty"),14,768,216,46,CloseBench,RowColor,16);
        Transform p=workbench.transform;
        Btn(p,L("English","Čeština")+"  ›",1010,13,112,36,ChangeLanguage,Ink,15);
        Btn(p,"Auto",1126,13,78,36,delegate{Mod.FollowGame();RebuildLanguage(true);},Mod.AutomaticLanguage?Chosen:Ink,15);
        Label(p,L("GAMEPLAY RULES","PRAVIDLA HRY")+"    /    "+ModeTitle(),274,18,730,26,14,Accent,FontStyle.Bold);
        Label(p,Caption(tab),274,53,800,46,31,White,FontStyle.Bold);
        Btn(p,"×",1220,20,40,36,Toggle,RowColor,25);
        ruleMessage=Label(p,L("Changes are saved to the active profile.","Změny se ukládají do aktivního profilu."),274,791,964,38,15,Gold);
        if(tabs[tab]=="Equipment"||tabs[tab]=="Workers"||tabs[tab]=="Time"||tabs[tab]=="Kingdom"){
            if(manage){Manager(p);return;}
            string action=tabs[tab]=="Equipment"?L("Inventory","Inventář"):tabs[tab]=="Time"?L("Weather","Počasí"):tabs[tab]=="Kingdom"?L("Army","Armáda"):L("Hire","Nábor");
            Btn(p,action,1000,57,195,40,delegate{manage=true;OpenBench();});
        }
        if(tabs[tab]=="Buildings"){
            if(districtView){DistrictPanel(p);return;}
            Btn(p,L("Districts","Čtvrti"),1000,57,195,40,delegate{districtView=true;confirmRemoval=null;OpenBench();});
        }
        if(tabs[tab]=="Recruitment"){
            if(kennels){Barracks(p);return;}
            Btn(p,L("Barracks","Kasárna"),1000,57,195,40,delegate{kennels=true;OpenBench();});
        }
        if(tabs[tab]=="Evolution"){
            if(training){Training(p);return;}
            Btn(p,L("Train units","Výcvik jednotek"),1000,57,195,40,delegate{training=true;OpenBench();});
        }
        if(tabs[tab]=="Profiles"){Profiles(p);return;}
        if(tabs[tab]=="Modes"){Modes(p);return;}
        var searchBox=Input(p,274,118,404,42,filter,L("Find a rule...","Hledat pravidlo..."));
        searchBox.onValueChanged.AddListener(delegate(string s){filter=s;rulePage=0;DrawRules();});
        Btn(p,"<",695,118,42,42,delegate{CycleTarget(-1);});
        Btn(p,target??L("All types   /   Search","Všechny typy   /   Hledat"),750,118,441,42,delegate{CycleTarget(0);},RowColor,16);
        Btn(p,">",1207,118,42,42,delegate{CycleTarget(1);});
        ruleBody=Obj("Rules",p,274,180,976,600);
        DrawRules();
    }
    void CycleTarget(int step)
    {
        var ids=new List<string>();ids.Add(null);
        string group=tabs[tab];
        var catalog=SuperFantasyKingdom.AddressablesManager.Instance;
        if(catalog!=null&&Session.InGame){
            Action<string> addId=delegate(string id){
                if(!String.IsNullOrWhiteSpace(id)&&!ids.Contains("entity/"+id))ids.Add("entity/"+id);
            };
            if(group=="Units"||group=="Evolution"){
                var units=catalog.GetAllUnits();
                if(units!=null)foreach(var entry in units.Values)if(entry!=null)addId(entry.GetEntityIdentifier());
            }
            if(group=="Heroes"||group=="Evolution"){
                var heroes=catalog.GetAllHeroIdentifiers();
                if(heroes!=null)foreach(var id in heroes)addId(id);
            }
            if(group=="Enemies"||group=="Recruitment"){
                var enemies=catalog.GetAllMonster();
                if(enemies!=null)foreach(var entry in enemies.Values)if(entry!=null)addId(entry.GetEntityIdentifier());
            }
            if(group=="Bosses"||group=="Recruitment"){
                var bosses=catalog.GetAllBosses();
                if(bosses!=null)foreach(var entry in bosses.Values)if(entry!=null)addId(entry.GetEntityIdentifier());
            }
        }
        if(group=="Buildings"){
            foreach(var type in CampaignRules.Repeatable)ids.Add("building/"+type);
            foreach(var b in Session.Buildings)if(b!=null&&!ids.Contains(CampaignRules.BuildingKey(b)))ids.Add(CampaignRules.BuildingKey(b));
        }else if(group=="Enemies"||group=="Bosses"||group=="Recruitment"){
            foreach(string id in CampaignRules.MonsterTypes)if(!ids.Contains(id))ids.Add(id);
        }else if(group=="Heroes"||group=="Units"||group=="Evolution"){
            foreach(var u in Session.Units)if(u!=null&&(group=="Evolution"||u.IsHero()==(group=="Heroes"))&&!ids.Contains(CampaignRules.TypeKey(u)))ids.Add(CampaignRules.TypeKey(u));
        }
        foreach(string id in CampaignRules.Current.Overrides.Keys)
            foreach(string key in CampaignRules.Current.Overrides[id].Keys)
                if(CampaignRules.All[key].Group==group&&!ids.Contains(id))ids.Add(id);
        if(ids.Count==1){ruleMessage.text=L("Only global rules available here.","Zde jsou dostupná pouze globální pravidla.");return;}
        ids.Sort(StringComparer.Ordinal);
        if(step==0){TypePicker(ids);return;}
        target=ids[(Math.Max(0,ids.IndexOf(target))+step+ids.Count)%ids.Count];rulePage=0;OpenBench();
    }
    void TypePicker(List<string> ids)
    {
        CloseChoices();
        choicePopup=Obj("Type picker",workbench.transform,263,104,993,676);
        Box(choicePopup,Ink);
        Transform p=choicePopup.transform;
        var query=Input(p,20,19,652,45,"",L("Search types…","Vyhledat typ…"));
        Btn(p,L("All types","Všechny typy"),690,19,220,45,delegate{target=null;rulePage=0;OpenBench();});
        Btn(p,"×",924,19,48,45,CloseChoices,RowColor,25);
        var results=Obj("Matches",p,20,84,954,565);
        int pageNumber=0;
        Action draw=null;
        draw=delegate{
            foreach(Transform old in results.transform){old.gameObject.SetActive(false);Destroy(old.gameObject);}
            var matches=ids.FindAll(delegate(string id){return id!=null&&id.IndexOf(query.text.Trim(),StringComparison.OrdinalIgnoreCase)>=0;});
            int total=Math.Max(1,(matches.Count+17)/18);
            pageNumber=Mathf.Clamp(pageNumber,0,total-1);
            for(int i=0;i<18&&pageNumber*18+i<matches.Count;i++){
                string key=matches[pageNumber*18+i];
                string name=key.Substring(key.IndexOf('/')+1);
                if(CampaignRules.Current.Overrides.ContainsKey(key))name+="  •";
                Btn(results.transform,name,(i%2)*480,(i/2)*56,470,48,delegate{
                    target=key;rulePage=0;OpenBench();
                },target==key?Chosen:RowColor,16);
            }
            Label(results.transform,L("• Custom rules","• Vlastní pravidla")+"     /     "+matches.Count,0,518,560,42,15,Muted);
            Btn(results.transform,"<",695,518,54,42,delegate{pageNumber--;draw();});
            Label(results.transform,(pageNumber+1)+" / "+total,779,518,104,42,16,White);
            Btn(results.transform,">",895,518,54,42,delegate{pageNumber++;draw();});
        };
        query.onValueChanged.AddListener(delegate(string value){pageNumber=0;draw();});
        draw();query.ActivateInputField();
    }
    void RuleAction(Action action)
    {
        try{action();}catch(Exception ex){if(ruleMessage!=null)ruleMessage.text=ex.Message;Mod.Report("Rules: "+ex.Message);}
    }
    void CommitRule(CampaignRule rule,string value)
    {
        RuleAction(delegate{
            CampaignProfile next=CampaignRules.Copy();
            if(value==null)next.Reset(rule.Key,target);
            else next.Set(rule.Key,float.Parse(value.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture),target);
            CampaignRules.Commit(next);DrawRules();
            ruleMessage.text=rule.Label+"   →   "+LiveEntry.Text(next.Read(rule.Key,target));
        });
    }
    void DrawRules()
    {
        foreach(Transform child in ruleBody.transform){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        var list=CampaignRules.Ordered.FindAll(delegate(CampaignRule r){return r.Group==tabs[tab]&&(target==null||r.Local)&&r.Label.IndexOf(filter,StringComparison.OrdinalIgnoreCase)>=0;});
        const int size=8;
        int pages=Math.Max(1,(list.Count+size-1)/size);rulePage=Mathf.Clamp(rulePage,0,pages-1);
        Transform p=ruleBody.transform;
        for(int i=0;i<size&&i+rulePage*size<list.Count;i++){
            CampaignRule r=list[rulePage*size+i];
            var row=Obj(r.Key,p,0,i*66,976,60);Box(row,RowColor);
            Transform t=row.transform;
            string description=r.Label;
            int selected=(int)CampaignRules.Current.Read(r.Key,target);
            if(r.Key=="rushStyle")description+="  ·  "+(UCText.Czech?new[]{"Klasický","Přežití","Nekonečný","Náhodný"}:new[]{"Classic","Survival","Endless","Random"})[selected];
            if(r.Key.EndsWith(".target"))description+="  ·  "+(UCText.Czech?
                new[]{"Původní","Nejbližší","Nejvzdálenější","Nejméně zdraví","Nejvíce zdraví","Nejslabší","Nejsilnější","Náhodný"}:
                new[]{"Default","Nearest","Furthest","Least health","Most health","Weakest","Strongest","Random"})[selected+1];
            if(r.Key.EndsWith(".element"))description+="  ·  "+(UCText.Czech?
                new[]{"Původní","Bez elementu","Oheň","Voda","Blesk","Led","Jed","Rostlina","Země","Světlo","Tma"}:
                new[]{"Default","None","Fire","Water","Lightning","Ice","Poison","Plant","Earth","Light","Dark"})[selected+1];
            Label(t,description,14,3,480,29,17,White);
            Label(t,L("Default ","Základ ")+r.Normal+"     /     "+r.Min+" – "+r.Max,14,32,480,22,13,Muted);
            float current=CampaignRules.Current.Read(r.Key,target);
            Label(t,LiveEntry.Text(current),500,8,90,44,17,Accent);
            bool shift=r.Group=="Workers"&&r.Key.StartsWith("shift",StringComparison.Ordinal);
            var field=Number(t,594,9,shift?80:130,42,LiveEntry.Text(current));
            field.submit=delegate{CommitRule(r,field.text);};
            if(shift)Btn(t,">",678,9,46,42,delegate{
                int value;
                if(!int.TryParse(field.text,out value)||value<0||value>2)value=selected;
                field.text=((value+1)%3).ToString();
            },Wood,16);
            Btn(t,L("Apply","Použít"),734,9,104,42,delegate{CommitRule(r,field.text);},Chosen,15);
            Btn(t,target==null?L("Reset","Obnovit"):L("Inherit","Převzít"),846,9,118,42,delegate{CommitRule(r,null);},Ink,15);
        }
        Label(p,L("Modifiers multiply the original value unless labelled otherwise.","Násobiče mění původní hodnotu, pokud není uvedeno jinak."),0,536,720,44,14,Muted);
        Btn(p,"<",765,536,44,40,delegate{rulePage--;DrawRules();});
        Label(p,(rulePage+1)+" / "+pages,835,536,76,40,16,White);
        Btn(p,">",930,536,44,40,delegate{rulePage++;DrawRules();});
    }
    void Training(Transform p)
    {
        var units=Session.Units;
        Btn(p,L("Rules","Pravidla"),1000,57,195,40,delegate{training=false;OpenBench();});
        if(units.Count==0||CampaignRules.Run==null){
            Label(p,L("Load a kingdom to train units.","Pro výcvik načti království."),274,158,940,55,18,Gold);return;
        }
        trainee=Mathf.Clamp(trainee,0,units.Count-1);
        var u=units[trainee];
        Btn(p,"<",274,139,46,48,delegate{specStart=0;trainee=(trainee+units.Count-1)%units.Count;OpenBench();});
        Btn(p,">",1200,139,46,48,delegate{specStart=0;trainee=(trainee+1)%units.Count;OpenBench();});
        Label(p,u.GetEntityIdentifier()+"   #"+u.GetIdentifier()+"    /    "+(trainee+1)+L(" of "," z ")+units.Count,342,139,835,48,21,White);
        Veteran v=CampaignRules.Record(u);
        int limit=CampaignRules.RankLimit(u);
        Label(p,L("Extra ranks   ","Další hodnosti   ")+CampaignRules.RankLabel(v==null?0:v.Ranks,limit,UCText.Czech)+"     •     "+L("Mastery   ","Mistrovství   ")+CampaignRules.Mastery(u,v)+"     •     "+(limit>=0&&(v==null?0:v.Ranks)>=limit?L("Rank limit reached","Limit hodností"):L("Next rank   ","Další hodnost   ")+CampaignRules.TrainingPrice(u)+L(" coins"," mincí")),274,209,965,46,18,Accent);
        int native=CampaignRules.Table(u).Length;
        int ceiling=(int)CampaignRules.Current.Read("levelCap",CampaignRules.TypeKey(u));
        string progress=CampaignRules.MasteryText(v==null?0:v.Experience,ceiling,native,UCText.Czech);
        Label(p,progress+"    •    "+L("After level ","Po úrovni ")+native+L(", every 100 XP adds 5% health and damage.", " přidá každých 100 XP 5 % zdraví a poškození."),274,260,795,48,16,Muted);
        string[] paths,labels,perks;Specializations(u,v,out paths,out labels,out perks);
        if(specStart>=paths.Length)specStart=0;
        if(v!=null&&v.Ranks>0)specStart=Math.Max(0,Array.IndexOf(paths,v.Path))/3*3;
        else Btn(p,L("More","Další")+" "+(1+specStart/3)+"/"+((paths.Length+2)/3),1080,265,165,42,delegate{specStart=specStart+3>=paths.Length?0:specStart+3;OpenBench();});
        for(int i=specStart;i<Math.Min(paths.Length,specStart+3);i++){
            string path=paths[i];
            var row=Obj(path,p,274,324+104*(i-specStart),970,92);Box(row,RowColor);
            var crest=Obj("Specialization",row.transform,16,6,33,33).AddComponent<Image>();
            crest.sprite=TrainingIcon(path);crest.raycastTarget=false;
            Label(row.transform,labels[i],62,8,540,36,20,White,FontStyle.Bold);
            Label(row.transform,perks[i],18,45,610,36,16,Muted);
            bool chosen=v!=null&&v.Ranks>0;
            var order=CampaignRules.TrainingOrder(u,path);
            string issue=CampaignRules.TrainingIssue(u,path,UCText.Czech);
            var buy=Btn(row.transform,issue??(chosen?L("Rank up","Povýšit"):L("Specialize","Specializovat")),700,22,248,48,delegate{RuleAction(delegate{order();OpenBench();});},Chosen);
            buy.interactable=issue==null;
        }
        bool melee=paths[0]=="Guardian",caster=paths[0]=="Pyromancer";
        string locked=v!=null&&v.Ranks>0?v.Path:null;
        if(limit!=0&&!melee&&(locked==null||locked==(caster?"Frost Mage":"Sniper"))){
            string id=CampaignRules.TypeKey(u);
            string owner=caster?CampaignRules.Current.ShatterType:CampaignRules.Current.ScoutType;
            string feature=caster?L("Frost Mage • Ice shards","Ledový mág • Střepiny"):L("Sniper • Spotter","Odstřelovač • Značka");
            Label(p,feature+"   /   "+(owner??L("Unassigned","Nepřiřazeno")),274,646,670,34,16,Accent);
            Label(p,caster?L("Hit a frozen target to scatter ice for 55% damage every 2s.","Zásah do zmrzlého cíle vyšle střepiny za 55 % poškození každé 2 s."):
                L("Mark for 3s. The next ally to hit consumes the mark for +35% damage.","Označí cíl na 3 s. Další zásah spojence spotřebuje značku a přidá 35 % poškození."),274,682,655,62,15,White);
            Btn(p,owner==id?L("Unassign","Odebrat"):owner==null?L("Assign to type","Přiřadit typu"):L("Move to this type","Přesunout na tento typ"),970,667,272,49,delegate{RuleAction(delegate{
                var next=CampaignRules.Copy();
                string newId=owner==id?null:id;
                if(caster)next.ShatterType=newId;else next.ScoutType=newId;
                CampaignRules.Commit(next);OpenBench();
            });});
        }
        Label(p,limit==0?L("Enable extra ranks in Rules or select Evolution Mode.","Povol další hodnosti v pravidlech nebo vyber režim Evoluce."):L("Your first promotion locks the path for this unit. Later ranks add the configured bonuses.","První povýšení uzamkne specializaci. Další hodnosti přidají nastavené bonusy."),274,752,970,40,15,Gold);
    }
    void Profiles(Transform p)
    {
        Label(p,L("Save slot ","Herní profil ")+CampaignRules.SlotNumber+L("  /  Export rules without sharing your run.","  /  Export pravidel bez dat výpravy."),274,110,960,38,17,Muted);
        var name=Input(p,274,175,450,46,profileName,L("Profile name","Název profilu"));
        name.onValueChanged.AddListener(delegate(string s){profileName=s;});
        Btn(p,L("Export JSON","Export JSON"),740,175,228,46,delegate{RuleAction(delegate{
            CheckName();CampaignRules.Save(profileName,CampaignRules.Current);ruleMessage.text=CampaignRules.FileFor(profileName);
        });});
        Btn(p,L("Import & apply","Načíst a použít"),980,175,248,46,delegate{RuleAction(delegate{
            CheckName();CampaignRules.Commit(CampaignRules.Load(profileName));OpenBench();
        });});
        Label(p,L("Place shared files in BepInEx/config as UltimateChanges4.NAME.json","Sdílené soubory vlož do BepInEx/config jako UltimateChanges4.NÁZEV.json"),274,248,970,46,16,White);
        Label(p,L("Use a different name to keep both profiles. Export replaces the named file.","Export přepíše soubor stejného jména. Pro nový profil zvol jiné jméno."),274,302,970,40,15,Muted);
        Btn(p,L("Reset gameplay rules","Obnovit pravidla hry"),274,397,340,48,delegate{RuleAction(delegate{CampaignRules.Commit(new CampaignProfile());target=null;OpenBench();});});
        var undo=Btn(p,L("Restore previous rules","Vrátit předchozí pravidla"),632,397,380,48,delegate{RuleAction(delegate{
            var previous=CampaignRules.ReadProfile(CampaignRules.ActivePath+".bak");
            CampaignRules.Commit(previous);target=null;OpenBench();
            ruleMessage.text=L("Previous rules restored.","Předchozí pravidla byla obnovena.");
        });});
        undo.interactable=CampaignRules.SlotNumber>0&&System.IO.File.Exists(CampaignRules.ActivePath+".bak");
        Label(p,L("This leaves live editor changes and cheat switches alone.","Změny editoru a přepínače cheatů zůstanou zachovány."),274,455,944,44,15,Muted);
    }
    int specStart;
    static void Specializations(SuperFantasyKingdom.UnitBase u,Veteran v,out string[] paths,out string[] labels,out string[] perks){
        paths=new[]{"Sniper","Ranger","Elementalist"};
        labels=new[]{L("Sniper","Odstřelovač"),L("Ranger","Hraničář"),L("Elementalist","Elementalista")};
        perks=new[]{L("Spotter (assign) · +30% range, +50% damage, +25% cooldown","Značka (přiřadit) · +30 % dosah, +50 % útok, +25 % prodleva"),L("+1 shot, −20% cooldown, −28% damage. Poison every 4th hit","+1 střela, −20 % prodleva, −28 % útok. Každý 4. zásah otráví"),L("Fire, +35% area, +25% duration, −15% damage","Oheň, +35 % plocha, +25 % trvání, −15 % poškození")};
        string locked=v!=null&&v.Ranks>0?v.Path:null;
        bool melee=locked==null?CampaignRules.TrainingGroup(u)==0:Array.IndexOf(CampaignRules.RankPaths,locked)>=0&&CampaignRules.PathGroups[Array.IndexOf(CampaignRules.RankPaths,locked)]==0;
        bool caster=locked==null?CampaignRules.TrainingGroup(u)==2:Array.IndexOf(CampaignRules.RankPaths,locked)>=0&&CampaignRules.PathGroups[Array.IndexOf(CampaignRules.RankPaths,locked)]==2;
        if(melee){
            paths=new[]{"Guardian","Berserker","Paladin"};
            labels=new[]{L("Guardian","Strážce"),L("Berserker","Berserk"),L("Paladin","Paladin")};
            perks=new[]{L("+40% HP, −20% ATK, stun every 3 hits, share 25% damage","+40 % HP, −20 % útok, omráčí po 3, kryje 25 % zranění"),L("+30% damage, −15% cooldown, −25% HP. Hits heal 8% up to half HP","+30 % útok, −15 % prodleva, −25 % HP. Zásah léčí 8 % do půlky HP"),L("Light attacks, 25% radiance, +15% cooldown","Světlo, 25 % šance na záři, +15 % prodleva")};
        }else if(caster){
            paths=new[]{"Pyromancer","Frost Mage","Storm Mage"};
            labels=new[]{L("Pyromancer","Pyromant"),L("Frost Mage","Ledový mág"),L("Storm Mage","Bouřkový mág")};
            perks=new[]{L("Fire, 45% burn, +20% area, −15% range","Oheň, 45 % zapálení, +20 % plocha, −15 % dosah"),L("Shards (assign) · 20% freeze except bosses, −20% damage","Střepiny (přiřadit) · 20 % mráz mimo bossy, −20 % útok"),L("Lightning, 30% shock, +1 hit, +20% cooldown","Blesk, 30 % šok, +1 zásah, +20 % prodleva")};
        }
        int group=melee?0:caster?2:1;
        string[] more={"Vrah","Krotitel","Inženýr","Nekromant","Krvavý mág","Druid","Vyvolávač"};
        string[] effects={L("Shadow strikes lowest HP for 150% damage every 6s","Stín udeří na cíl s nejméně HP za 150 % útoku každých 6 s"),L("Nearby recruited monsters deal +25% damage","Blízká najatá monstra +25 % útok"),L("Build a turret for 8s every 12s","Věž na 8 s každých 12 s"),L("Raise one slain regular foe as a spirit for 8s","Na 8 s vyvolá ducha jednoho zabitého běžného nepřítele"),L("Spend 5% HP for +60% damage every 2s","Za 5 % HP +60 % útok každé 2 s"),L("Healing grove: 4% HP/s for 5s","Hájek léčí 4 % HP/s po 5 s"),L("Call a spirit for 9s every 12s","Duch na 9 s každých 12 s")};
        for(int i=9;i<CampaignRules.RankPaths.Length;i++){
            if(CampaignRules.PathGroups[i]!=group)continue;
            int n=paths.Length;
            Array.Resize(ref paths,n+1);Array.Resize(ref labels,n+1);Array.Resize(ref perks,n+1);
            paths[n]=CampaignRules.RankPaths[i];labels[n]=L(paths[n],more[i-9]);perks[n]=effects[i-9];
        }
    }
    void CheckName(){if(string.Equals(profileName,"active",StringComparison.OrdinalIgnoreCase))throw new ArgumentException(L("Reserved name","Vyhrazený název"));}
    static string[] RewardLabels(){return new[]{L("+15% health","+15 % zdraví"),L("+12% damage","+12 % poškození"),L("+10% attack speed","+10 % rychlost útoku"),L("+8% range","+8 % dosah"),L("+20% worker speed","+20 % rychlost dělníků"),L("+20% production","+20 % výroba"),L("Random relic","Náhodná relikvie"),L("Random item","Náhodný předmět")};}
    static readonly string[] modeEn={"Original mode with your custom settings","Capture enemies and recruit them in Barracks","Repeat days 22–28 with tougher enemies","Triple the size of regular waves","Fight a rotating boss each day","Shuffle waves, daily attack styles and elements","Pick one bonus every day after day one","No revivals, stronger enemies","Free purchases where the game allows","Independent ranks with no default limit","Slower production and costlier upgrades"};
    static readonly string[] modeCs={"Původní režim s vlastním nastavením","Zajímej monstra a najímej je v kasárnách","Opakuj dny 22–28 se silnějšími nepřáteli","Trojnásobný počet nepřátel ve vlnách","Každý den jiný boss","Náhodné vlny, denní styly útoku a elementy","Od druhého dne vyber denně jeden bonus","Bez oživení, silnější nepřátelé","Nákupy zdarma podle pravidel hry","Samostatné hodnosti bez výchozího limitu","Pomalejší výroba a dražší vylepšení"};
        
    internal static string ModeHint(int i){return L(modeEn[i],modeCs[i]);}
    void Modes(Transform p)
    {
        Label(p,L("Click to combine modes. Vanilla clears all modes and keeps custom rules.","Kliknutím kombinuj režimy. Původní hra vypne všechny režimy a zachová vlastní pravidla."),274,101,965,36,16,Muted);
        for(int i=0;i<CampaignRules.Modes.Length;i++){
            string mode=CampaignRules.Modes[i];
            bool selected=CampaignRules.Current.HasMode(mode);
            Button b=Btn(p,"",274+(i%2)*495,151+(i/2)*85,475,76,delegate{RuleAction(delegate{
                if(Session.InGame)Session.Backup();
                var next=CampaignRules.Copy();next.ToggleMode(mode);CampaignRules.Commit(next);OpenBench();
            });},selected?Chosen:RowColor);
            Emblem(b.transform,i);Label(b.transform,(selected?"[+]  ":"")+L(mode,titles[i]),64,5,398,30,18,selected?Accent:White,FontStyle.Bold);
            Label(b.transform,ModeHint(i),64,34,398,38,14,Muted);
        }
        if(CampaignRules.Current.HasMode("Boss Rush")){
            int style=(int)CampaignRules.Current.Read("rushStyle");
            string[] styles=UCText.Czech?new[]{"Klasický","Přežití","Nekonečný","Náhodný"}:new[]{"Classic","Survival","Endless","Random"};
            Btn(p,L("Boss Rush","Bossové")+"   /   "+styles[style]+"   ›",772,578,470,40,delegate{RuleAction(delegate{
                var next=CampaignRules.Copy();next.Set("rushStyle",(style+1)%4);CampaignRules.Commit(next);OpenBench();
            });},RowColor,16);
            string[] hints=UCText.Czech?new[]{"Jeden rotující boss denně","Nejméně tři bossové za sebou","Každá výhra zvyšuje obtížnost","Bez okamžitého opakování"}:
                new[]{"Rotating daily boss","At least three bosses in sequence","Every victory increases difficulty","No immediate repeats"};
            Label(p,hints[style],772,622,470,32,15,Accent);
        }else if(Session.InGame)Label(p,L("Campaign day ","Den výpravy ")+CampaignRules.CampaignDay,772,581,463,52,19,Accent);
        if(CampaignRules.DraftReady){
            Label(p,CampaignRules.RewardReady?L("Boss rewards remaining   ","Zbývající odměny za bosse   ")+(CampaignRules.Run.BossWins-CampaignRules.Run.BossClaims):L("Choose one reward for this run","Vyber jeden bonus pro tuto výpravu"),274,664,961,35,16,Gold);
            string[] cards=RewardLabels();
            var offer=CampaignRules.Offer();int[] choice=offer.cards;
            if(offer.CanRewrite())Btn(p,L("Reroll","Přelosovat"),1040,663,190,38,delegate{RuleAction(delegate{offer.Rewrite();OpenBench();});},Chosen,16);
            for(int j=0;j<3;j++){
                int card=choice[j];
                Btn(p,cards[card],274+j*327,708,315,60,delegate{RuleAction(delegate{offer.Choose(card);OpenBench();});},Chosen,17);
            }
        }
    }
}




internal static partial class CampaignRules {
    static void AttachRunSelector(GameObject ___playButton,TMPro.TextMeshProUGUI ___playText){
        if(___playButton==null)return;
        var button=___playButton.GetComponentInChildren<Button>(true);
        var target=button==null?___playButton:button.gameObject;
        var selector=target.GetComponent<RunSelector>();
        if(selector==null)selector=target.AddComponent<RunSelector>();
        selector.Bind(___playText);
    }
    internal static void StepMode(CampaignProfile next,int direction){
        if(next.ExtraModes.Count>0)return;
        int i=Array.IndexOf(Modes,next.Mode);
        int delta=direction<0?-1:1;
        if(next.Mode=="Boss Rush"){
            int style=(int)next.Read("rushStyle")+delta;
            if(style>=0&&style<=3){next.Set("rushStyle",style);return;}
        }
        next.Mode=Modes[(i+delta+Modes.Length)%Modes.Length];
        if(next.Mode=="Boss Rush")next.Set("rushStyle",delta>0?0:3);
    }
}
public sealed class RunSelector:MonoBehaviour,UnityEngine.EventSystems.IScrollHandler,UnityEngine.EventSystems.IPointerEnterHandler,UnityEngine.EventSystems.IPointerExitHandler
{
    bool visible,hover,edited,lastCs;
    float nextScroll;
    int revision=-1;
    TMPro.TextMeshProUGUI label;
    string original,rendered;
    bool sizing,wrapping,rich;
    float minimum,maximum,size;
    internal void Bind(TMPro.TextMeshProUGUI text){
        Restore();
        label=text;
        revision=-1;
        if(isActiveAndEnabled)Refresh();
    }
    static string ShortMode(string mode,int variant,bool cs){
        int i=Array.IndexOf(CampaignRules.Modes,mode);
        if(i<0)return mode;
        if(mode=="Boss Rush"){
            string[] styles=cs?new[]{"Klasika","Série","Nekonečno","Náhoda"}:new[]{"Classic","Survival","Endless","Random"};
            return (cs?"Bossové":"Boss Rush")+" / "+styles[Math.Max(0,Math.Min(3,variant))];
        }
        return cs?UltimateChangesCanvas.titles[i]:mode;
    }
    static string Caption(string play,string mode,int variant,bool cs,bool hint){
        string title=ShortMode(mode,variant,cs);
        return play+"\n<size=68%>"+title+(hint?(cs?" (kolečko)":" (scroll)"):"")+"</size>";
    }
    void Restore(){
        if(edited&&label!=null){
            if(label.text==rendered)label.text=original;
            label.enableAutoSizing=sizing;label.enableWordWrapping=wrapping;label.richText=rich;
            label.fontSizeMin=minimum;label.fontSizeMax=maximum;label.fontSize=size;
        }
        edited=false;
    }
    void Refresh(){
        if(label==null)return;
        if(CampaignRules.SlotNumber<1){Restore();return;}
        if(!edited){
            sizing=label.enableAutoSizing;wrapping=label.enableWordWrapping;rich=label.richText;
            minimum=label.fontSizeMin;maximum=label.fontSizeMax;size=label.fontSize;
            original=label.text;
        }else if(label.text!=rendered)original=label.text;
        if(string.IsNullOrEmpty(original)){Restore();return;}
        var profile=CampaignRules.Current;
        lastCs=UCText.Czech;
        revision=CampaignRules.Revision;
        rendered=profile.ExtraModes.Count>0?original+"\n<size=68%>"+UltimateChangesCanvas.ModeTitle()+"</size>":Caption(original,profile.Mode,(int)profile.Read("rushStyle"),lastCs,!hover||!visible);
        edited=true;
        label.richText=true;label.enableWordWrapping=false;
        label.fontSizeMin=1f;label.fontSizeMax=sizing?maximum:Math.Max(1f,size);
        label.enableAutoSizing=true;
        label.text=rendered;
    }
    void LateUpdate(){
        if(label==null||(!edited&&CampaignRules.SlotNumber<1))return;
        if(!edited||label.text!=rendered||revision!=CampaignRules.Revision||lastCs!=UCText.Czech){
            Refresh();
            if(hover)DisplayMode();
        }
    }
    void DisplayMode(){
        var tips=SuperFantasyKingdom.TooltipManager.Instance;
        if(tips==null||CampaignRules.SlotNumber<1)return;
        var r=transform as RectTransform;
        if(r==null)return;
        var profile=CampaignRules.Current;
        int i=Array.IndexOf(CampaignRules.Modes,profile.Mode);
        if(i<0)return;
        int style=(int)profile.Read("rushStyle");
        string name=ShortMode(profile.Mode,style,UCText.Czech);
        string hint=UltimateChangesCanvas.ModeHint(i);
        if(profile.Mode=="Boss Rush")
            hint=(UCText.Czech?new[]{"Každý den jiný boss","Nejméně tři souboje za sebou","Každé vítězství zvyšuje obtížnost","Boss se hned neopakuje"}:new[]{"Daily rotation","At least three fights in sequence","Each victory raises difficulty","No immediate repeats"})[style];
        if(profile.ExtraModes.Count>0){
            foreach(var extra in profile.ExtraModes)name+="\n"+ShortMode(extra,style,UCText.Czech);
            hint=UCText.Pick("Change the combination with Insert","Kombinaci změníš přes Insert");
        }
        tips.SetAnchor(SuperFantasyKingdom.TooltipManager.AnchorPresets.Bottom);
        tips.Display("<color=#FFDF7A>"+name+"</color>\n"+hint+(profile.ExtraModes.Count>0?"":"\n"+UCText.Pick("Scroll to change mode","Kolečkem změníš režim")),r.TransformPoint(new Vector3(r.rect.center.x,r.rect.yMax+8,0)),true);
        visible=true;
    }
    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e){hover=true;DisplayMode();Refresh();}
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e){HideTip();if(isActiveAndEnabled)Refresh();}
    void HideTip(){
        if(visible&&SuperFantasyKingdom.TooltipManager.Instance!=null)SuperFantasyKingdom.TooltipManager.Instance.Hide();
        visible=false;hover=false;
    }
    void OnDisable(){HideTip();Restore();}
    public void OnScroll(UnityEngine.EventSystems.PointerEventData e){
        if(!hover||!Application.isFocused||e.scrollDelta.y==0||Time.unscaledTime<nextScroll)return;
        var b=GetComponent<Button>();
        if(b!=null&&!b.IsInteractable())return;
        if(CampaignRules.SyncSlot()||CampaignRules.SlotNumber<1)return;
        if(CampaignRules.Current.ExtraModes.Count>0)return;
        nextScroll=Time.unscaledTime+.16f;
        try{
            var next=CampaignRules.Copy();
            CampaignRules.StepMode(next,e.scrollDelta.y<0?1:-1);
            CampaignRules.Commit(next);
            e.Use();
            Refresh();DisplayMode();
            UltimateChangesCanvas.ClickSound();
        }catch(Exception ex){UltimateChanges.Self.Report("Mode selection: "+ex.Message);}
    }
}
