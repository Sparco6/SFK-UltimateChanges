using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using SuperFantasyKingdom;

public partial class UltimateChanges
{
    internal EditorSession Session;
    internal string StatusText { get { return status; } }
    internal void Report(string message) { Logger.LogInfo(message); }
    internal void SetupEditor()
    {
        Session=new EditorSession(this);
        
        harmony.Patch(HarmonyLib.AccessTools.Method(typeof(DaytimeManager),"Update"),prefix:new HarmonyLib.HarmonyMethod(typeof(UltimateChanges),"ClockTick"));
        harmony.Patch(HarmonyLib.AccessTools.PropertyGetter(typeof(Stat),"Value"),postfix:new HarmonyLib.HarmonyMethod(typeof(UltimateChanges),"StatValue"));
    }
    static bool ClockTick(DaytimeManager __instance)
    {return Self==null||Self.Session==null||!Self.Session.FreezeClock||__instance.IsLoading();}
    static void StatValue(Stat __instance,ref float __result)
    {float value;if(Self!=null&&Self.Session!=null&&Self.Session.TryStatValue(__instance,out value))__result=value;}
}

public class UltimateChangesCanvas : MonoBehaviour
{
    static readonly Color Ink=new Color(.025f,.042f,.065f,1),Panel=new Color(.045f,.068f,.098f,1),RowColor=new Color(.065f,.092f,.125f,1);
    static readonly Color Accent=new Color(.22f,.86f,.76f,1),Muted=new Color(.55f,.65f,.73f,1),White=new Color(.91f,.95f,.97f,1),Gold=new Color(1,.74f,.32f,1);
    GameObject canvasRoot,dim,body;
    Text context,heading,subheading,status,pageText,targetText,holdText;
    InputField search;
    Font font;
    bool built,failed;
    int category,page,sectionIndex;
    int frame=-1;
    float lastPoll,lastSearch;
    string lastContext="",lastQuery="";
    bool queryDirty;
    readonly MenuInputShield inputShield=new MenuInputShield();
    string openedScene="";
    int openedGeneration;
    GameObject framePanel,choicePopup;
    const int PageSize=9;
    readonly List<GameObject> rowObjects=new List<GameObject>();
    readonly List<DisplayRow> rows=new List<DisplayRow>();
    readonly List<Button> nav=new List<Button>();
    List<LiveEntry> entries=new List<LiveEntry>();
    readonly List<string> sections=new List<string>();
    Text sectionCaption;
    GameObject targetBar;
    UltimateChanges Mod{get{return UltimateChanges.Self;}}
    EditorSession Session{get{return Mod.Session;}}
    class DisplayRow {public LiveEntry Entry;public Text Live;public InputField Input;public Button Apply,Hold;public Text HoldLabel;}
    public void Start(){EnsureBuilt();}
    public void Update(){Tick();}
    void EnsureBuilt()
    {
        if(built||failed||Mod==null||Mod.Session==null)return;
        try{Build();built=true;Mod.Report("Ultimate Changes 2.1 dashboard built.");}
        catch(Exception ex){failed=true;Mod.Report("Dashboard build failed: "+ex);}
    }
    public void Tick()
    {
        if(frame==Time.frameCount)return;frame=Time.frameCount;
        EnsureBuilt();if(!built)return;
        Session.Tick();
        
        if(UnityEngine.Input.GetKeyDown(KeyCode.Insert))Toggle();
        if(!dim.activeSelf)return;
        if(openedScene!=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name||openedGeneration!=Session.Generation){Toggle();return;}
        inputShield.Maintain();
        if(queryDirty&&Time.unscaledTime-lastSearch>.18f){queryDirty=false;page=0;BuildRows();}
        if(Time.unscaledTime-lastPoll<.4f)return;lastPoll=Time.unscaledTime;
        string c=Session.Context;context.text=c+"  •  LIVE";
        if(lastContext!=c){bool changed=lastContext.EndsWith(UCText.Pick("PROFILE","PROFIL"))!=c.EndsWith(UCText.Pick("PROFILE","PROFIL"));lastContext=c;if(changed){Session.RefreshTargets();RefreshEntries();}}
        foreach(DisplayRow row in rows)
        {
            try
            {
                bool alive=row.Entry.Alive==null||row.Entry.Alive();
                row.Live.text=alive?LiveEntry.Text(row.Entry.Read()):UCText.Pick("unavailable","nedostupne");
                if(row.Apply!=null)row.Apply.interactable=alive;
                if(row.Hold!=null){row.Hold.interactable=alive;row.HoldLabel.text=Session.IsHeld(row.Entry)?UCText.Pick("LOCKED","DRZI"):UCText.Pick("LOCK","DRZET");row.HoldLabel.color=Session.IsHeld(row.Entry)?Accent:Muted;}
            }catch{row.Live.text=UCText.Pick("unavailable","nedostupne");}
        }
        if(holdText!=null)holdText.text=Session.HoldCount+UCText.Pick(" LOCKED"," ZAMKNUTO");
        if(status!=null)status.text=Session.Status;
    }
    GameObject Obj(string name,Transform parent,float x,float y,float w,float h)
    {
        GameObject o=new GameObject(name,typeof(RectTransform));o.transform.SetParent(parent,false);
        RectTransform r=o.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return o;
    }
    Text Label(Transform parent,string value,float x,float y,float w,float h,int size,Color color,FontStyle style=FontStyle.Normal)
    {
        GameObject o=Obj("Text",parent,x,y,w,h);Text t=o.AddComponent<Text>();t.font=font;t.fontSize=size;t.fontStyle=style;t.color=color;t.text=value;t.raycastTarget=false;t.alignment=TextAnchor.MiddleLeft;t.supportRichText=false;return t;
    }
    Image Box(GameObject o,Color color){Image i=o.AddComponent<Image>();i.color=color;return i;}
    Button Btn(Transform parent,string title,float x,float y,float w,float h,Action action,Color? color=null,int size=16)
    {
        GameObject o=Obj(title,parent,x,y,w,h);Image i=Box(o,color??RowColor);Button b=o.AddComponent<Button>();b.targetGraphic=i;
        ColorBlock colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.3f,1.3f,1.3f,1);colors.pressedColor=new Color(.7f,.9f,.9f,1);colors.disabledColor=new Color(.35f,.4f,.45f,.5f);b.colors=colors;
        float padding=Mathf.Min(12,w*.15f);
        Label(o.transform,title,padding,0,w-padding*2,h,size,White).alignment=TextAnchor.MiddleCenter;
        b.onClick.AddListener(delegate{Safe(action);});return b;
    }
    InputField Input(Transform parent,float x,float y,float w,float h,string initial,string placeholder,int size=17)
    {
        GameObject o=Obj("Input",parent,x,y,w,h);Image i=Box(o,new Color(.025f,.045f,.07f,1));
        Text t=Label(o.transform,initial,12,0,w-24,h,size,White);
        Text p=Label(o.transform,placeholder,12,0,w-24,h,size,Muted);
        InputField f=o.AddComponent<InputField>();f.targetGraphic=i;f.textComponent=t;f.placeholder=p;f.characterLimit=80;f.text=initial;
        f.selectionColor=new Color(.1f,.6f,.55f,.5f);f.caretColor=Accent;f.customCaretColor=true;return f;
    }
    void Safe(Action action)
    {
        try{action();}catch(Exception ex){Exception error=ex.InnerException??ex;Session.Status=error.Message;Mod.Report("Editor action: "+error.Message);}
        if(status!=null)status.text=Session.Status;
    }
    void Build()
    {
        font=Font.CreateDynamicFontFromOSFont("Segoe UI",18);if(font==null)font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        canvasRoot=Obj("Ultimate Changes Dashboard",transform,0,0,1920,1080);
        Canvas canvas=canvasRoot.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
        CanvasScaler scaler=canvasRoot.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;canvasRoot.AddComponent<GraphicRaycaster>();
        Btn(canvasRoot.transform,"ULTIMATE CHANGES  /  INSERT",1510,1008,380,46,Toggle,new Color(.045f,.17f,.18f,1),17);
        dim=Obj("Menu",canvasRoot.transform,0,0,1920,1080);Box(dim,new Color(0,.01f,.025f,.62f));
        GameObject panel=Obj("Panel",dim.transform,320,120,1280,840);framePanel=panel;Box(panel,Panel);
        GameObject sidebar=Obj("Sidebar",panel.transform,0,0,244,840);Box(sidebar,Ink);
        Label(sidebar.transform,"ULTIMATE",24,22,195,32,28,White,FontStyle.Bold);
        Label(sidebar.transform,"CHANGES",24,54,195,30,25,Accent,FontStyle.Bold);
        Label(sidebar.transform,"SUPER FANTASY KINGDOM",24,90,195,24,11,Muted);
        Box(Obj("Line",sidebar.transform,24,127,196,1),new Color(.14f,.22f,.27f));
        for(int i=0;i<EditorSession.Categories.Length;i++)
        {
            int index=i;
            Button b=Btn(sidebar.transform,EditorSession.Categories[i],14,145+i*46,216,39,delegate{SelectCategory(index);},i==0?new Color(.06f,.23f,.23f):Ink,17);
            b.GetComponentInChildren<Text>().alignment=TextAnchor.MiddleLeft;nav.Add(b);
        }
        holdText=Label(sidebar.transform,UCText.Pick("0 LOCKED","0 ZAMKNUTO"),24,692,195,26,13,Accent);
        Btn(sidebar.transform,UCText.Pick("Release all locks","Uvolnit vsechny zamky"),20,727,204,36,delegate{Session.ReleaseHolds();},RowColor,13);
        Label(sidebar.transform,UCText.Pick("v2.1  •  INSERT to toggle","v2.1  •  INSERT otevrit/zavrit"),24,790,200,26,12,Muted);
        context=Label(panel.transform,UCText.Pick("PROFILE  •  LIVE","PROFIL  •  LIVE"),274,21,835,26,13,Accent,FontStyle.Bold);
        heading=Label(panel.transform,UCText.Pick("Overview","Prehled"),274,52,835,45,32,White,FontStyle.Bold);
        subheading=Label(panel.transform,UCText.Pick("Edit values during play.","Zmeny behem hrani. Nastaveni mas pod kontrolou."),274,100,850,28,15,Muted);
        Btn(panel.transform,"×",1220,20,40,36,Toggle,RowColor,25);
        search=Input(panel.transform,274,145,635,42,"",UCText.Pick("Search this category...","Hledat nastaveni v kategorii..."),17);
        search.onValueChanged.AddListener(delegate(string s){lastQuery=s;lastSearch=Time.unscaledTime;queryDirty=true;});
        Btn(panel.transform,UCText.Pick("Refresh","Obnovit"),922,145,145,42,delegate{Session.RefreshTargets();RefreshEntries();},RowColor,15);
        Btn(panel.transform,UCText.Pick("Undo","Vratit zmenu"),1080,145,170,42,delegate{Session.Undo();},RowColor,15);
        targetBar=Obj("Target",panel.transform,274,200,976,42);Box(targetBar,Ink);
        Btn(targetBar.transform,"<",0,0,40,42,delegate{ChangeTarget(-1);});
        targetText=Label(targetBar.transform,UCText.Pick("Select target","Vyber objekt"),55,0,860,42,16,White);
        Btn(targetBar.transform,">",936,0,40,42,delegate{ChangeTarget(1);});
        Button section=Btn(panel.transform,UCText.Pick("All sections","Vsechny oblasti"),274,254,300,30,delegate{sectionIndex=(sectionIndex+1)%sections.Count;page=0;BuildRows();},Ink,13);
        sectionCaption=section.GetComponentInChildren<Text>();
        Label(panel.transform,UCText.Pick("CURRENT","AKTUALNE"),703,254,130,30,11,Muted,FontStyle.Bold);
        Label(panel.transform,UCText.Pick("NEW VALUE","NOVA HODNOTA"),840,254,150,30,11,Muted,FontStyle.Bold);
        Btn(panel.transform,"<",1138,254,35,30,delegate{page=Math.Max(0,page-1);BuildRows();},Ink,16);
        pageText=Label(panel.transform,"1 / 1",1180,254,60,30,12,Muted);
        Btn(panel.transform,">",1243,254,25,30,delegate{page++;BuildRows();},Ink,16);
        body=Obj("Rows",panel.transform,274,296,976,490);
        Box(Obj("Divider",panel.transform,274,795,976,1),new Color(.12f,.19f,.24f));
        status=Label(panel.transform,Session.Status,274,802,975,30,14,Gold);
        SelectCategory(0);dim.SetActive(false);
    }
    void Toggle()
    {
        dim.SetActive(!dim.activeSelf);
        if(dim.activeSelf)
        {
            openedScene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            openedGeneration=Session.Generation;
            inputShield.Acquire();Session.RefreshTargets();RefreshEntries();context.text=Session.Context+"  •  LIVE";
        }
        else {inputShield.Release();CloseChoices();}
        Mod.Report("Dashboard visible: "+dim.activeSelf);
    }
    public void OnDestroy(){inputShield.Release();}
    void SelectCategory(int index)
    {
        CloseChoices();
        category=index;page=0;sectionIndex=0;search.text="";lastQuery="";queryDirty=false;
        for(int i=0;i<nav.Count;i++)nav[i].GetComponent<Image>().color=i==index?new Color(.06f,.23f,.23f):Ink;
        heading.text=EditorSession.Categories[index];
        subheading.text=index==3?UCText.Pick("Select a unit to edit health, equipment and stats.","Vyber konkretni jednotku. Zdravi, vybaveni a zakladni statistiky."):index==4?UCText.Pick("Select a building to edit workers, production and storage.","Vyber budovu. Pracovnici, produkce a kapacita skladu."):index==5?UCText.Pick("Combat effects and multipliers. Some values are read-only.","Bojove efekty a nasobitele. Nektere stavy jsou pouze pro cteni."):UCText.Pick("Current values refresh automatically. Apply each change separately.","Aktualni hodnoty se obnovuji automaticky. Zmeny potvrzuj jednotlive.");
        Session.RefreshTargets();RefreshEntries();
    }
    void RefreshEntries()
    {
        entries=category==0?new List<LiveEntry>():Session.Entries(category);
        sections.Clear();sections.Add(UCText.Pick("All sections","Vsechny oblasti"));foreach(LiveEntry e in entries)if(!sections.Contains(e.Section))sections.Add(e.Section);
        sectionIndex=Math.Min(sectionIndex,sections.Count-1);UpdateTarget();BuildRows();
    }
    void UpdateTarget()
    {
        targetBar.SetActive(category==3||category==4);
        if(category==3)targetText.text=Session.SelectedUnit==null?UCText.Pick("No units. Load a kingdom first.","Zadne jednotky. Nejdrive nacti kralovstvi."):Session.SelectedUnit.GetEntityIdentifier()+"  /  #"+Session.SelectedUnit.GetIdentifier()+"  /  "+Session.Units.Count+UCText.Pick(" units"," jednotek");
        if(category==4)targetText.text=Session.SelectedBuilding==null?UCText.Pick("No buildings. Load a kingdom first.","Zadne budovy. Nejdrive nacti kralovstvi."):Session.SelectedBuilding.name.Replace("(Clone)","")+"  /  #"+Session.SelectedBuilding.GetIdentifier()+"  /  "+Session.Buildings.Count+UCText.Pick(" buildings"," budov");
    }
    void ChangeTarget(int direction)
    {
        if(category==3&&Session.Units.Count>0){int i=Session.Units.IndexOf(Session.SelectedUnit);Session.SelectedUnit=Session.Units[(i+direction+Session.Units.Count)%Session.Units.Count];}
        if(category==4&&Session.Buildings.Count>0){int i=Session.Buildings.IndexOf(Session.SelectedBuilding);Session.SelectedBuilding=Session.Buildings[(i+direction+Session.Buildings.Count)%Session.Buildings.Count];}
        page=0;RefreshEntries();
    }
    void ClearRows(){foreach(GameObject o in rowObjects){o.SetActive(false);Destroy(o);}rowObjects.Clear();rows.Clear();}
    void BuildRows()
    {
        ClearRows();
        if(category==0){BuildOverview();return;}
        var filtered=new List<LiveEntry>();string query=lastQuery.Trim();
        foreach(LiveEntry e in entries)if((sectionIndex==0||e.Section==sections[sectionIndex])&&(query.Length==0||(e.Label+" "+e.Section).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0))filtered.Add(e);
        int pages=Math.Max(1,(filtered.Count+PageSize-1)/PageSize);page=Math.Min(Math.Max(0,page),pages-1);pageText.text=(page+1)+" / "+pages;
        sectionCaption.text=sections[sectionIndex]+"  ("+filtered.Count+")";
        if(filtered.Count==0)
        {
            GameObject empty=Obj("Empty",body.transform,0,0,976,200);rowObjects.Add(empty);
            Label(empty.transform,Session.InGame?UCText.Pick("No matching entries.","Nic neodpovida hledani."):UCText.Pick("This category becomes available during a run.","Tato kategorie bude dostupna v rozehrane hre."),25,20,925,60,23,White);
            Label(empty.transform,UCText.Pick("Load a kingdom, press Insert and click Refresh.","Nacti kralovstvi, otevri menu klavesou Insert a klikni Obnovit."),25,85,925,60,17,Muted);return;
        }
        for(int i=0;i<PageSize&&page*PageSize+i<filtered.Count;i++)BuildEntry(filtered[page*PageSize+i],i);
    }
    void BuildEntry(LiveEntry e,int index)
    {
        GameObject root=Obj(e.Label,body.transform,0,index*54,976,49);rowObjects.Add(root);Box(root,index%2==0?RowColor:new Color(.055f,.08f,.112f,1));
        root.AddComponent<EditorRowHint>().OnHover=delegate{Session.Status=e.Detail+(e.ReadOnly?"":UCText.Pick("  Range: ","  Rozsah: ")+e.Min+"–"+e.Max);};
        Label(root.transform,e.Label,14,0,400,29,17,White);
        Label(root.transform,e.Section+(e.ReadOnly?UCText.Pick("  •  calculated","  •  vypocet"):""),14,27,410,19,10,Muted);
        DisplayRow row=new DisplayRow{Entry=e};rows.Add(row);
        string current;try{current=LiveEntry.Text(e.Read());}catch{current=UCText.Pick("unavailable","nedostupne");}
        row.Live=Label(root.transform,current,430,4,125,39,17,e.ReadOnly?Muted:Accent);
        if(e.ReadOnly){Label(root.transform,UCText.Pick("READ ONLY","POUZE NAHLED"),572,5,370,38,12,Muted);return;}
        if(e.Type==typeof(bool))
        {
            row.Apply=Btn(root.transform,UCText.Pick("Toggle","Prepnout"),572,7,210,35,delegate{Session.Apply(e,!(bool)e.Read());},new Color(.08f,.24f,.27f),14);return;
        }
        if(e.Type.IsEnum){row.Apply=Btn(root.transform,UCText.Pick("Choose a value...","Vybrat hodnotu..."),572,7,390,35,delegate{ShowChoices(e);},new Color(.08f,.24f,.27f),14);return;}
        row.Input=Input(root.transform,572,7,150,35,current,UCText.Pick("value","hodnota"),16);
        row.Apply=Btn(root.transform,UCText.Pick("Apply","Pouzit"),734,7,102,35,delegate{Session.Apply(e,e.Parse(row.Input.text));},new Color(.08f,.24f,.27f),14);
        if(e.CanHold){row.Hold=Btn(root.transform,Session.IsHeld(e)?UCText.Pick("LOCKED","DRZI"):UCText.Pick("LOCK","DRZET"),848,7,114,35,delegate{Session.Hold(e,e.Parse(row.Input.text));},Ink,12);row.HoldLabel=row.Hold.GetComponentInChildren<Text>();}
    }
    void CloseChoices(){if(choicePopup!=null){choicePopup.SetActive(false);Destroy(choicePopup);choicePopup=null;}}
    void ShowChoices(LiveEntry entry)
    {
        CloseChoices();choicePopup=Obj("Choices",framePanel.transform,274,296,976,490);Box(choicePopup,Ink);
        Label(choicePopup.transform,entry.Label,18,8,860,36,23,White,FontStyle.Bold);
        Btn(choicePopup.transform,"×",916,8,42,36,CloseChoices,RowColor,24);
        InputField filter=Input(choicePopup.transform,18,56,780,36,"",UCText.Pick("Search options...","Hledat moznost..."),16);
        Text count=Label(choicePopup.transform,"",810,56,145,36,14,Muted);
        GameObject list=Obj("Options",choicePopup.transform,18,106,940,308);
        string[] names=Enum.GetNames(entry.Type);int selectedPage=0;
        Action draw=null;
        draw=delegate{
            foreach(Transform child in list.transform){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            var matches=new List<string>();foreach(string name in names)if(name.IndexOf(filter.text,StringComparison.OrdinalIgnoreCase)>=0)matches.Add(name);
            int total=Math.Max(1,(matches.Count+6)/7);selectedPage=Math.Min(Math.Max(0,selectedPage),total-1);count.text=(selectedPage+1)+" / "+total;
            for(int i=0;i<7&&selectedPage*7+i<matches.Count;i++){string name=matches[selectedPage*7+i];Btn(list.transform,EditorSession.Nice(name),0,i*43,940,36,delegate{Session.Apply(entry,Enum.Parse(entry.Type,name));CloseChoices();},RowColor,17);}
        };
        filter.onValueChanged.AddListener(delegate(string s){selectedPage=0;draw();});
        Btn(choicePopup.transform,UCText.Pick("Previous","Predchozi"),18,433,205,36,delegate{selectedPage--;draw();},RowColor,14);
        Btn(choicePopup.transform,UCText.Pick("Next","Dalsi"),238,433,205,36,delegate{selectedPage++;draw();},RowColor,14);
        Label(choicePopup.transform,UCText.Pick("Select to apply. Undo restores the previous value.","Vyber potvrdi zmenu. Vratit zmenu ji obnovi."),468,433,485,36,14,Muted);draw();
    }
    void BuildOverview()
    {
        pageText.text="";sectionCaption.text=UCText.Pick("QUICK TOGGLES","RYCHLE PREPINACE");
        GameObject root=Obj("Overview",body.transform,0,0,976,490);rowObjects.Add(root);
        Label(root.transform,UCText.Pick("Toggles & tools","Prepinace a nastroje"),20,0,930,46,30,White,FontStyle.Bold);
        Label(root.transform,UCText.Pick("Toggles are saved. Locks last only for this scene.","Prepinace se ukladaji. Zamky konkretnich hodnot plati jen v teto scene."),20,54,930,34,16,Muted);
        for(int i=0;i<Mod.options.Length;i++)
        {
            int option=i;Button b=null;
            b=Btn(root.transform,Mod.OptionText(i),20+(i%2)*468,110+(i/2)*62,450,50,delegate{Mod.ToggleOption(option);b.GetComponentInChildren<Text>().text=Mod.OptionText(option);Session.Status=Mod.StatusText;},i==3?new Color(.08f,.2f,.21f):RowColor,17);
            b.GetComponentInChildren<Text>().alignment=TextAnchor.MiddleLeft;
        }
        Button freeze=null;
        freeze=Btn(root.transform,(Session.FreezeClock?UCText.Pick("[ON] ","[ZAP] "):UCText.Pick("[OFF] ","[VYP] "))+UCText.Pick("Freeze clock","Zastavit herni hodiny"),20,352,450,44,delegate{if(!Session.InGame)throw new Exception(UCText.Pick("Load a kingdom first.","Nejdrive nacti kralovstvi."));Session.FreezeClock=!Session.FreezeClock;freeze.GetComponentInChildren<Text>().text=(Session.FreezeClock?UCText.Pick("[ON] ","[ZAP] "):UCText.Pick("[OFF] ","[VYP] "))+UCText.Pick("Freeze clock","Zastavit herni hodiny");Session.Status=UCText.Pick("Clock ","Hodiny ")+(Session.FreezeClock?UCText.Pick("paused. Units and controls remain active.","zastaveny; jednotky a ovladani bezi."):UCText.Pick("resumed.","znovu bezi."));},RowColor,16);
        Btn(root.transform,UCText.Pick("Back up saves","Zaloha ulozenych pozic"),488,352,462,44,delegate{Session.Backup();Session.Status=UCText.Pick("Save backup is ready.","Zaloha ulozenych souboru je pripravena.");},RowColor,16);
        Label(root.transform,UCText.Pick("Edit resources, time, units and buildings live. Saves are backed up before the first edit.","Zdroje, cas, jednotky i budovy muzes menit za behu. Pred prvni zmenou vznikne zaloha."),20,416,930,58,16,Muted);
    }
}

public sealed class EditorRowHint : MonoBehaviour,IPointerEnterHandler
{
    public Action OnHover;
    public void OnPointerEnter(PointerEventData data){if(OnHover!=null)OnHover();}
}

