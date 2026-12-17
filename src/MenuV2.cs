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
        var gate=new HarmonyLib.HarmonyMethod(typeof(UltimateChangesCanvas),"AllowGameInput");
        foreach(var method in HarmonyLib.AccessTools.GetDeclaredMethods(typeof(GameInputManager))){
            var args=method.GetParameters();
            if(args.Length==1&&args[0].ParameterType==typeof(UnityEngine.InputSystem.InputAction.CallbackContext))
                harmony.Patch(method,prefix:gate);
        }
        
        harmony.Patch(HarmonyLib.AccessTools.Method(typeof(DaytimeManager),"Update"),prefix:new HarmonyLib.HarmonyMethod(typeof(UltimateChanges),"ClockTick"));
        harmony.Patch(HarmonyLib.AccessTools.PropertyGetter(typeof(Stat),"Value"),postfix:new HarmonyLib.HarmonyMethod(typeof(UltimateChanges),"StatValue"));
    }
    static bool ClockTick(DaytimeManager __instance)
    {return Self==null||Self.Session==null||!Self.Session.FreezeClock||__instance.IsLoading();}
    static void StatValue(Stat __instance,ref float __result)
    {CampaignRules.StatResult(__instance,ref __result);float value;if(Self!=null&&Self.Session!=null&&Self.Session.TryStatValue(__instance,out value))__result=value;}
}

public partial class UltimateChangesCanvas : MonoBehaviour
{
    static readonly Color Ink=new Color32(32,22,22,255),Panel=new Color32(49,34,30,255),RowColor=new Color32(77,49,35,255);
    static readonly Color Accent=new Color32(255,221,94,255),Muted=new Color32(238,212,176,255),White=new Color32(255,248,227,255),Gold=new Color(1,.74f,.32f,1);
    GameObject canvasRoot,dim,body;
    static bool AllowGameInput(UnityEngine.InputSystem.InputAction.CallbackContext __0){
        var mod=UltimateChanges.Self;
        var ui=mod==null?null:mod.canvasDriver;
        return ui==null||!ui.isActiveAndEnabled||ui.dim==null||!ui.dim.activeInHierarchy||__0.canceled;
    }
    Text launcher;
    bool lastReward,reportedTick,reportedOptions;
    static int soundFrame=-1;
    static bool audioFailed;
    internal static void ClickSound(){
        if(audioFailed||!Application.isFocused||soundFrame==Time.frameCount)return;
        soundFrame=Time.frameCount;
        try{FMODUnity.RuntimeManager.PlayOneShot("event:/SFX/UI/Click",Vector3.zero);}
        catch(Exception ex){audioFailed=true;UltimateChanges.Self.Report("Menu audio: "+ex.Message);}
    }
    CanvasGroup opening;
    float openedAt;
    static float OpenOpacity(float elapsed){
        float t=Math.Max(0f,Math.Min(1f,elapsed/.14f));
        return t*t*(3f-2f*t);
    }
    int lastRest=-1,lastEncounter;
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
    class DisplayRow {public LiveEntry Entry;public Text Live;public UCNumberField Input;public Button Apply,Hold;public Text HoldLabel;}
    public void Start(){EnsureBuilt();}
    // Game callbacks can call Tick before Unity finishes updating the keyboard.
    // Sample the shortcut only here, after the editor has synced its generation.
    bool legacyUnavailable;
    internal sealed class InsertLatch{
        bool held,ignore;
        internal bool Poll(bool focused,bool down,bool pressed){
            if(!focused){ignore=true;held=false;return false;}
            if(ignore){ignore=down;held=down;return false;}
            bool edge=!held&&(down||pressed);
            held=down;
            return edge;
        }
    }
    readonly InsertLatch insertLatch=new InsertLatch(),escapeLatch=new InsertLatch();
    void ReleaseEditor(){
        try{EndNumber();}
        finally{inputShield.Release();}
    }
    public void OnDisable(){ReleaseEditor();}
    public void OnApplicationFocus(bool focused){
        if(!focused){insertLatch.Poll(false,false,false);escapeLatch.Poll(false,false,false);}
    }
    void PollInsert(){
        if(!built||dim==null)return;
        var keyboard=UnityEngine.InputSystem.Keyboard.current;
        bool down=keyboard!=null&&keyboard.insertKey.isPressed;
        bool pressed=keyboard!=null&&keyboard.insertKey.wasPressedThisFrame;
        if(!legacyUnavailable){
            try{
                down|=UnityEngine.Input.GetKey(KeyCode.Insert);
                pressed|=UnityEngine.Input.GetKeyDown(KeyCode.Insert);
            }catch(InvalidOperationException){legacyUnavailable=true;}
        }
        if(!insertLatch.Poll(Application.isFocused,down,pressed))return;
        try{Toggle();}catch(Exception ex){Mod.Report("Dashboard toggle failed: "+ex);}
    }
    public void Update(){
        try{Tick();}finally{PollInsert();}
    }
    static int EscapeTarget(bool visible,bool editing,bool picker){
        return !visible?0:editing?1:picker?2:3;
    }
    void PollEscape(){
        if(!built||dim==null)return;
        var k=UnityEngine.InputSystem.Keyboard.current;
        bool down=k!=null&&k.escapeKey.isPressed;
        bool pressed=k!=null&&k.escapeKey.wasPressedThisFrame;
        if(!legacyUnavailable){
            try{
                down|=UnityEngine.Input.GetKey(KeyCode.Escape);
                pressed|=UnityEngine.Input.GetKeyDown(KeyCode.Escape);
            }catch(InvalidOperationException){legacyUnavailable=true;}
        }
        if(!escapeLatch.Poll(Application.isFocused,down,pressed))return;
        switch(EscapeTarget(dim.activeSelf,editNumber!=null,choicePopup!=null)){
            case 1:NumberKey("cancel");break;
            case 2:CloseChoices();break;
            case 3:Toggle();break;
        }
    }
    public void LateUpdate(){
        PollEscape();
        CampaignRules.KeepAllySkins();
        if(editNumber!=null){
            var selected=numberEvents==null?null:numberEvents.currentSelectedGameObject;
            if(editNumber.label==null||!editNumber.label.gameObject.activeInHierarchy||
               (selected!=null&&selected.GetComponent<InputField>()!=null))EndNumber();
            else NumberKey(editNumber.ReadKey());
        }
        if(built&&dim!=null&&Mod!=null&&Session!=null)RefreshStock();
    }
    void EnsureBuilt()
    {
        if(built||failed||Mod==null||Mod.Session==null)return;
        try{Build();built=true;Mod.Report("Ultimate Changes 4.0 dashboard built.");}
        catch(Exception ex){failed=true;Mod.Report("Dashboard build failed: "+ex);}
    }
    public void Tick()
    {
        if(!isActiveAndEnabled||dim==null||!dim.activeInHierarchy)inputShield.Release();
        if(!isActiveAndEnabled||frame==Time.frameCount)return;frame=Time.frameCount;
        EnsureBuilt();if(!built)return;
        if(CampaignRules.SyncSlot()&&dim.activeSelf)Toggle();

        try{Mod.RefreshOptions();reportedOptions=false;}
        catch(Exception ex){if(!reportedOptions)Mod.Report("Profile options unavailable: "+ex);reportedOptions=true;}
        Session.Tick();

        try{CampaignRules.Tick(dim.activeSelf);CityTick();}catch(Exception ex){if(!reportedTick){Mod.Report("Campaign update failed: "+ex);reportedTick=true;}}
        if(!dim.activeSelf&&Mod.AutomaticLanguage&&Time.frameCount%60==0){Mod.SyncLanguage();if(builtCzech!=UCText.Czech)RebuildLanguage(false);}
        RefreshBadges();RefreshCrests();bool ready=CampaignRules.DraftReady;
        int rest=CampaignRules.RestSeconds,encounter=CampaignRules.NextEncounter;
        OfferReward(ready);
        var grid=GridManager.Instance;
        bool placing=grid!=null&&(grid.IsMovingUnit()||grid.IsInNewUnitMode()||grid.IsInSelectButtonMode());
        var launchBar=(RectTransform)launcher.transform.parent;
        var target=new Vector2(Session.InGame?-348:0,6);
        if(launchBar.anchoredPosition!=target)launchBar.anchoredPosition=target;
        bool showAction=(GameManager.Instance==null||!GameManager.Instance.IsGameOver())&&!placing&&!dim.activeSelf&&(OverlayManager.Instance==null||!OverlayManager.Instance.IsOpen())&&(ready||rest>=0||CampaignRules.Current.Read("showInsert")>0);
        if(launcher.transform.parent.gameObject.activeSelf!=showAction)launcher.transform.parent.gameObject.SetActive(showAction);
        if(lastReward!=ready||lastRest!=rest||lastEncounter!=encounter){
            bool opened=ready&&!lastReward;
            lastReward=ready;lastRest=rest;lastEncounter=encounter;
            string action=ready?L("REWARD","ODMĚNA"):"INSERT";
            launcher.text=rest>=0?"BOSS "+encounter+"/"+CampaignRules.EncounterTotal+"   "+rest+" s   /   "+action:
                ready?L("CHOOSE REWARD","VYBRAT ODMĚNU"):"ULTIMATE CHANGES  /  INSERT";
            launcher.color=ready||rest>=0?Gold:White;
            if(opened&&workbench!=null&&tab==0)OpenBench();
        }
        if(!dim.activeInHierarchy)return;
        if(openedScene!=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name||openedGeneration!=Session.Generation){Toggle();return;}
        if(opening!=null&&opening.alpha<1f)opening.alpha=OpenOpacity(Time.unscaledTime-openedAt);
        inputShield.Acquire();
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
                row.Live.text=alive?LiveEntry.Text(row.Entry.Read()):UCText.Pick("unavailable","nedostupné");
                if(row.Apply!=null)row.Apply.interactable=alive;
                if(row.Hold!=null){row.Hold.interactable=alive;row.HoldLabel.text=Session.IsHeld(row.Entry)?UCText.Pick("LOCKED","DRŽÍ"):UCText.Pick("LOCK","DRŽET");row.HoldLabel.color=Session.IsHeld(row.Entry)?Accent:Muted;}
            }catch{row.Live.text=UCText.Pick("unavailable","nedostupné");}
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
    Image Box(GameObject o,Color color){Image i=o.AddComponent<Image>();i.color=color;if(color==Panel||color==Ink)TrimFrame(o,color==Panel);return i;}
    Button Btn(Transform parent,string title,float x,float y,float w,float h,Action action,Color? color=null,int size=16)
    {
        GameObject o=Obj(title,parent,x,y,w,h);Image i=o.AddComponent<Image>();i.color=color??Wood;TrimFrame(o,i.color==Chosen||title=="ULTIMATE CHANGES  /  INSERT");Button b=o.AddComponent<Button>();b.targetGraphic=i;
        ColorBlock colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.3f,1.3f,1.3f,1);colors.pressedColor=new Color(.7f,.9f,.9f,1);colors.disabledColor=new Color(.35f,.4f,.45f,.5f);b.colors=colors;
        float padding=Mathf.Min(12,w*.15f);
        Label(o.transform,title,padding,0,w-padding*2,h,size,White).alignment=TextAnchor.MiddleCenter;
        b.onClick.AddListener(delegate{
            if(editNumber!=null)EndNumber();
            ClickSound();Safe(action);
        });return b;
    }
    InputField Input(Transform parent,float x,float y,float w,float h,string initial,string placeholder,int size=17)
    {
        GameObject o=Obj("Input",parent,x,y,w,h);Image i=Box(o,Ink);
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
        if(font==null)font=Font.CreateDynamicFontFromOSFont("Segoe UI",18);if(font==null)font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        canvasRoot=Obj("Ultimate Changes Dashboard",transform,0,0,1920,1080);
        Canvas canvas=canvasRoot.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
        CanvasScaler scaler=canvasRoot.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1360,1080);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        canvasRoot.AddComponent<GraphicRaycaster>();
        builtCzech=UCText.Czech;lastReward=false;lastRest=-1;lastEncounter=0;
        launcher=Btn(canvasRoot.transform,"ULTIMATE CHANGES  /  INSERT",455,1038,314,36,OpenLauncher,Wood,17).GetComponentInChildren<Text>();
        var launchRect=(RectTransform)launcher.transform.parent;
        launchRect.anchorMin=launchRect.anchorMax=launchRect.pivot=new Vector2(.5f,0);
        launchRect.anchoredPosition=new Vector2(0,6);
        dim=Obj("Menu",canvasRoot.transform,0,0,0,0);
        opening=dim.AddComponent<CanvasGroup>();
        var backdrop=(RectTransform)dim.transform;
        backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;
        backdrop.offsetMin=backdrop.offsetMax=Vector2.zero;
        Box(dim,new Color(0,.01f,.025f,.62f));
        GameObject panel=Obj("Panel",dim.transform,0,0,1280,840);
        var center=(RectTransform)panel.transform;
        center.anchorMin=center.anchorMax=center.pivot=new Vector2(.5f,.5f);
        center.anchoredPosition=Vector2.zero;
        framePanel=panel;Box(panel,Panel);
        GameObject sidebar=Obj("Sidebar",panel.transform,0,0,244,840);Box(sidebar,Ink);
        Label(sidebar.transform,"ULTIMATE",24,22,195,32,28,White,FontStyle.Bold);
        Label(sidebar.transform,"CHANGES",24,54,195,30,25,Accent,FontStyle.Bold);
        Label(sidebar.transform,"SUPER FANTASY KINGDOM",24,90,195,24,11,Muted);
        Box(Obj("Line",sidebar.transform,24,127,196,1),new Color(.14f,.22f,.27f));
        for(int i=0;i<EditorSession.Categories.Length;i++)
        {
            int index=i;
            Button b=Btn(sidebar.transform,EditorSession.Categories[i],14,145+i*46,216,39,delegate{SelectCategory(index);},i==0?Chosen:Ink,17);
            b.GetComponentInChildren<Text>().alignment=TextAnchor.MiddleLeft;nav.Add(b);
        }
        Btn(sidebar.transform,L("Gameplay rules","Pravidla hry"),14,651,216,38,OpenBench,Chosen,16);
        holdText=Label(sidebar.transform,UCText.Pick("0 LOCKED","0 ZAMKNUTO"),24,692,195,26,13,Accent);
        Btn(sidebar.transform,UCText.Pick("Release all locks","Uvolnit všechny zámky"),20,727,204,36,delegate{Session.ReleaseHolds();},RowColor,13);
        Label(sidebar.transform,UCText.Pick("v4.0  •  INSERT to toggle","v4.0  •  INSERT otevřít/zavrit"),24,790,200,26,12,Muted);
        context=Label(panel.transform,UCText.Pick("PROFILE  •  LIVE","PROFIL  •  LIVE"),274,21,835,26,13,Accent,FontStyle.Bold);
        heading=Label(panel.transform,UCText.Pick("Overview","Přehled"),274,52,835,45,32,White,FontStyle.Bold);
        subheading=Label(panel.transform,UCText.Pick("Edit values during play.","Změny během hraní. Nastavení máš pod kontrolou."),274,100,850,28,15,Muted);
        Btn(panel.transform,"×",1220,20,40,36,Toggle,RowColor,25);
        search=Input(panel.transform,274,145,635,42,"",UCText.Pick("Search this category...","Hledat nastavení v kategorii..."),17);
        search.onValueChanged.AddListener(delegate(string s){lastQuery=s;lastSearch=Time.unscaledTime;queryDirty=true;});
        Btn(panel.transform,UCText.Pick("Refresh","Obnovit"),922,145,145,42,delegate{Session.RefreshTargets();RefreshEntries();},RowColor,15);
        Btn(panel.transform,UCText.Pick("Undo","Vrátit změnu"),1080,145,170,42,delegate{Session.Undo();},RowColor,15);
        targetBar=Obj("Target",panel.transform,274,200,976,42);Box(targetBar,Ink);
        Btn(targetBar.transform,"<",0,0,40,42,delegate{ChangeTarget(-1);});
        targetText=Label(targetBar.transform,UCText.Pick("Select target","Výběr objekt"),55,0,860,42,16,White);
        Btn(targetBar.transform,">",936,0,40,42,delegate{ChangeTarget(1);});
        Button section=Btn(panel.transform,UCText.Pick("All sections","Všechny oblasti"),274,254,300,30,delegate{sectionIndex=(sectionIndex+1)%sections.Count;page=0;BuildRows();},Ink,13);
        sectionCaption=section.GetComponentInChildren<Text>();
        Label(panel.transform,UCText.Pick("CURRENT","AKTUÁLNĚ"),703,254,130,30,11,Muted,FontStyle.Bold);
        Label(panel.transform,UCText.Pick("NEW VALUE","NOVÁ HODNOTA"),840,254,150,30,11,Muted,FontStyle.Bold);
        Btn(panel.transform,"<",1138,254,35,30,delegate{page=Math.Max(0,page-1);BuildRows();},Ink,16);
        pageText=Label(panel.transform,"1 / 1",1180,254,60,30,12,Muted);
        Btn(panel.transform,">",1243,254,25,30,delegate{page++;BuildRows();},Ink,16);
        body=Obj("Rows",panel.transform,274,296,976,490);
        Box(Obj("Divider",panel.transform,274,795,976,1),new Color(.12f,.19f,.24f));
        status=Label(panel.transform,Session.Status,274,802,975,30,14,Gold);
        SelectCategory(0);dim.SetActive(false);
    }
    EventSystem numberEvents;
    bool previousNavigation;
    UCNumberField editNumber;


    UCNumberField Number(Transform parent,float x,float y,float w,float h,string initial){
        var field=new UCNumberField();
        var button=Btn(parent,initial,x,y,w,h,delegate{StartNumber(field);},Ink,16);
        field.label=button.GetComponentInChildren<Text>();
        field.label.alignment=TextAnchor.MiddleLeft;
        field.label.resizeTextForBestFit=true;field.label.resizeTextMinSize=10;field.label.resizeTextMaxSize=16;
        field.text=initial;
        return field;
    }
    void EndNumber(){
        if(editNumber!=null&&editNumber.label!=null){editNumber.label.color=White;editNumber.Render(false);}
        if(numberEvents!=null)numberEvents.sendNavigationEvents=previousNavigation;
        numberEvents=null;
        editNumber=null;

    }
    void NumberKey(string key){
        if(editNumber==null||key==null)return;
        var field=editNumber;
        if(key=="cancel"||key=="apply"){
            if(key=="cancel")field.text=field.original;
            EndNumber();
            if(key=="apply"&&field.submit!=null)Safe(field.submit);
            return;
        }
        field.Type(key);
        field.Render(true);
    }
    void StartNumber(UCNumberField field){
        EndNumber();editNumber=field;field.Begin();field.label.color=Gold;
        numberEvents=EventSystem.current;
        if(numberEvents!=null){previousNavigation=numberEvents.sendNavigationEvents;numberEvents.sendNavigationEvents=false;}
        field.Render(true);
    }
    void Toggle()
    {
        EndNumber();
        if(!dim.activeSelf){Mod.SyncLanguage();if(builtCzech!=UCText.Czech)RebuildLanguage(false);}
        ClickSound();
        dim.SetActive(!dim.activeSelf);
        if(dim.activeSelf)
        {
            openedAt=Time.unscaledTime;opening.alpha=0;
            openedScene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            openedGeneration=Session.Generation;
            if(CampaignRules.DraftReady){tab=0;rulePage=0;target=null;filter="";}
            try{inputShield.Acquire();Session.RefreshTargets();RefreshEntries();OpenBench();context.text=Session.Context+"  •  LIVE";}
            catch{inputShield.Release();dim.SetActive(false);CloseBench();throw;}
        }
        else {inputShield.Release();CloseChoices();CloseBench();}

    }
    public void OnDestroy(){inputShield.Release();ClearArt();}
    void SelectCategory(int index)
    {
        CloseChoices();
        category=index;page=0;sectionIndex=0;search.text="";lastQuery="";queryDirty=false;
        for(int i=0;i<nav.Count;i++)nav[i].GetComponent<Image>().color=i==index?Chosen:Ink;
        heading.text=EditorSession.Categories[index];
        subheading.text=index==3?UCText.Pick("Select a unit to edit health, equipment and stats.","Vyber konkrétní jednotku. Zdraví, vybavení a základní statistiky."):index==4?UCText.Pick("Select a building to edit workers, production and storage.","Vyber budovu. Pracovníci, produkce a kapacita skladu."):index==5?UCText.Pick("Combat effects and multipliers. Some values are read-only.","Bojové efekty a násobitele. Některé stavy jsou pouze pro čtení."):UCText.Pick("Current values refresh automatically. Apply each change separately.","Aktuální hodnoty se obnovují automaticky. Změny potvrzuj jednotlivě.");
        Session.RefreshTargets();RefreshEntries();
    }
    void RefreshEntries()
    {
        entries=category==0?new List<LiveEntry>():Session.Entries(category);
        sections.Clear();sections.Add(UCText.Pick("All sections","Všechny oblasti"));foreach(LiveEntry e in entries)if(!sections.Contains(e.Section))sections.Add(e.Section);
        sectionIndex=Math.Min(sectionIndex,sections.Count-1);UpdateTarget();BuildRows();
    }
    void UpdateTarget()
    {
        targetBar.SetActive(category==3||category==4);
        if(category==3)targetText.text=Session.SelectedUnit==null?UCText.Pick("No units. Load a kingdom first.","Žádné jednotky. Nejdříve načti království."):Session.SelectedUnit.GetEntityIdentifier()+"  /  #"+Session.SelectedUnit.GetIdentifier()+"  /  "+Session.Units.Count+UCText.Pick(" units"," jednotek");
        if(category==4)targetText.text=Session.SelectedBuilding==null?UCText.Pick("No buildings. Load a kingdom first.","Žádné budovy. Nejdříve načti království."):Session.SelectedBuilding.name.Replace("(Clone)","")+"  /  #"+Session.SelectedBuilding.GetIdentifier()+"  /  "+Session.Buildings.Count+UCText.Pick(" buildings"," budov");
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
            Label(empty.transform,Session.InGame?UCText.Pick("No matching entries.","Nic neodpovídá hledání."):UCText.Pick("This category becomes available during a run.","Tato kategorie bude dostupná v rozehrané hře."),25,20,925,60,23,White);
            Label(empty.transform,UCText.Pick("Load a kingdom, press Insert and click Refresh.","Načti království, otevři menu klávesou Insert a klikni Obnovit."),25,85,925,60,17,Muted);return;
        }
        for(int i=0;i<PageSize&&page*PageSize+i<filtered.Count;i++)BuildEntry(filtered[page*PageSize+i],i);
    }
    void BuildEntry(LiveEntry e,int index)
    {
        GameObject root=Obj(e.Label,body.transform,0,index*54,976,49);rowObjects.Add(root);Box(root,index%2==0?RowColor:(Color)new Color32(64,42,33,255));
        root.AddComponent<EditorRowHint>().OnHover=delegate{Session.Status=e.Detail+(e.ReadOnly?"":UCText.Pick("  Range: ","  Rozsah: ")+e.Min+"–"+e.Max);};
        Label(root.transform,e.Label,14,0,400,29,17,White);
        Label(root.transform,e.Section+(e.ReadOnly?UCText.Pick("  •  calculated","  •  výpočet"):""),14,27,410,19,10,Muted);
        DisplayRow row=new DisplayRow{Entry=e};rows.Add(row);
        string current;try{current=LiveEntry.Text(e.Read());}catch{current=UCText.Pick("unavailable","nedostupné");}
        row.Live=Label(root.transform,current,430,4,125,39,17,e.ReadOnly?Muted:Accent);
        if(e.ReadOnly){Label(root.transform,UCText.Pick("READ ONLY","POUZE NÁHLED"),572,5,370,38,12,Muted);return;}
        if(e.Type==typeof(bool))
        {
            row.Apply=Btn(root.transform,UCText.Pick("Toggle","Přepnout"),572,7,210,35,delegate{Session.Apply(e,!(bool)e.Read());},Chosen,14);return;
        }
        if(e.Type.IsEnum){row.Apply=Btn(root.transform,UCText.Pick("Choose a value...","Vybrat hodnotu..."),572,7,390,35,delegate{ShowChoices(e);},Chosen,14);return;}
        row.Input=Number(root.transform,572,7,150,35,current);
        row.Input.submit=delegate{Safe(delegate{Session.Apply(e,e.Parse(row.Input.text));});};
        row.Apply=Btn(root.transform,UCText.Pick("Apply","Použít"),734,7,102,35,delegate{Session.Apply(e,e.Parse(row.Input.text));},Chosen,14);
        if(e.CanHold){row.Hold=Btn(root.transform,Session.IsHeld(e)?UCText.Pick("LOCKED","DRŽÍ"):UCText.Pick("LOCK","DRŽET"),848,7,114,35,delegate{Session.Hold(e,Session.IsHeld(e)?null:e.Parse(row.Input.text));},Ink,12);row.HoldLabel=row.Hold.GetComponentInChildren<Text>();}
    }
    void CloseChoices(){if(choicePopup!=null){choicePopup.SetActive(false);Destroy(choicePopup);choicePopup=null;}}
    void ShowChoices(LiveEntry entry)
    {
        CloseChoices();choicePopup=Obj("Choices",framePanel.transform,274,296,976,490);Box(choicePopup,Ink);
        Label(choicePopup.transform,entry.Label,18,8,860,36,23,White,FontStyle.Bold);
        Btn(choicePopup.transform,"×",916,8,42,36,CloseChoices,RowColor,24);
        InputField filter=Input(choicePopup.transform,18,56,780,36,"",UCText.Pick("Search options...","Hledat možnost..."),16);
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
        Btn(choicePopup.transform,UCText.Pick("Previous","Předchozí"),18,433,205,36,delegate{selectedPage--;draw();},RowColor,14);
        Btn(choicePopup.transform,UCText.Pick("Next","Další"),238,433,205,36,delegate{selectedPage++;draw();},RowColor,14);
        Label(choicePopup.transform,UCText.Pick("Select to apply. Undo restores the previous value.","Výběr potvrdí změnu. Vrátit změnu ji obnoví."),468,433,485,36,14,Muted);draw();
    }
    System.Collections.IEnumerator RestoreUnlockText(Button b,string caption){
        yield return new WaitForSecondsRealtime(5.05f);
        if(b!=null)b.GetComponentInChildren<Text>().text=caption;
    }
    void BuildOverview()
    {
        pageText.text="";sectionCaption.text=UCText.Pick("QUICK TOGGLES","RYCHLÉ PŘEPÍNAČE");
        GameObject root=Obj("Overview",body.transform,0,0,976,490);rowObjects.Add(root);
        Label(root.transform,UCText.Pick("Toggles & tools","Přepínače a nástroje"),20,0,930,46,30,White,FontStyle.Bold);
        Label(root.transform,UCText.Pick("Gameplay toggles apply to this slot. Skip intro applies to all slots.","Herní přepínače platí pro tento profil. Přeskočení úvodu platí pro všechny profily."),20,54,930,34,16,Muted);
        for(int i=0;i<Mod.options.Length;i++)
        {
            int option=i;Button b=null;
            b=Btn(root.transform,Mod.OptionText(i),20+(i%2)*468,110+(i/2)*62,450,50,delegate{Mod.ToggleOption(option);b.GetComponentInChildren<Text>().text=Mod.OptionText(option);Session.Status=Mod.StatusText;},i==3?Wood:RowColor,17);
            b.GetComponentInChildren<Text>().alignment=TextAnchor.MiddleLeft;
        }
        Button unlock=null;float until=-1;var owner=CampaignRules.Run;
        string caption=UCText.Pick("Unlock all quest units","Odemknout všechny jednotky z úkolů");
        unlock=Btn(root.transform,caption,488,234,462,50,delegate{
            if(!Session.InGame||owner==null||owner!=CampaignRules.Run||PermanentDataManager.Instance==null||UnlockedUnitsManager.Instance==null||MainManager.Instance.IsChallenge())
                throw new Exception(UCText.Pick("Open your kingdom first.","Nejdřív otevři království."));
            if(Time.unscaledTime>until){
                until=Time.unscaledTime+5;
                unlock.GetComponentInChildren<Text>().text=UCText.Pick("Confirm permanent unlock (5 s)","Potvrdit trvalé odemčení (5 s)");
                Session.Status=UCText.Pick("Applies to this profile. No achievement rewards.","Platí pro tento profil. Bez odměn za úspěchy.");
                StartCoroutine(RestoreUnlockText(unlock,caption));
                return;
            }
            until=-1;unlock.GetComponentInChildren<Text>().text=caption;
            var ids=new Dictionary<string,string>();
            var catalog=AddressablesManager.Instance;
            foreach(var a in catalog.GetAchievements()){
                if(a==null||string.IsNullOrEmpty(a.unlock)||string.IsNullOrEmpty(a.name))continue;
                Unit unit;
                if(catalog.GetAllUnits().TryGetValue(a.unlock,out unit)&&unit!=null&&!unit.IsHero()&&unit.GetEntityIdentifier()==a.unlock)
                    ids[a.unlock]=a.name;
            }
            foreach(var q in Resources.FindObjectsOfTypeAll<SuperFantasyKingdom.Clickable.UnitQuest>()){
                if(q==null||!q.gameObject.scene.IsValid()||!q.gameObject.scene.isLoaded)continue;
                string unit=EditorSession.Get(q,"entityIdentifier") as string;
                string task=EditorSession.Get(q,"requiredAchievement") as string;
                if(!string.IsNullOrEmpty(unit)&&!string.IsNullOrEmpty(task)&&AddressablesManager.Instance.GetAllUnits().ContainsKey(unit))ids[unit]=task;
            }
            if(ids.Count==0)throw new Exception(UCText.Pick("No unit quests found here.","Zde nejsou úkoly pro jednotky."));
            Session.Backup();int count=0;
            foreach(var pair in ids){
                var data=PermanentDataManager.Instance;
                data.AddSolvedUnitQuests(pair.Value);
                if(data.AddUnlockedUnit(pair.Key))count++;
                UnlockedUnitsManager.Instance.UnlockUnit(pair.Key);
            }
            Session.Status=UCText.Pick("New units unlocked: ","Nově odemčené jednotky: ")+count+" / "+ids.Count;
        },RowColor,16);
        Button freeze=null;
        freeze=Btn(root.transform,(Session.FreezeClock?UCText.Pick("[ON] ","[ZAP] "):UCText.Pick("[OFF] ","[VYP] "))+UCText.Pick("Freeze clock","Zastavit herní hodiny"),20,352,450,44,delegate{if(!Session.InGame)throw new Exception(UCText.Pick("Load a kingdom first.","Nejdříve načti království."));Session.FreezeClock=!Session.FreezeClock;freeze.GetComponentInChildren<Text>().text=(Session.FreezeClock?UCText.Pick("[ON] ","[ZAP] "):UCText.Pick("[OFF] ","[VYP] "))+UCText.Pick("Freeze clock","Zastavit herní hodiny");Session.Status=UCText.Pick("Clock ","Hodiny ")+(Session.FreezeClock?UCText.Pick("paused. Units and controls remain active.","zastaveny; jednotky a ovládání běží."):UCText.Pick("resumed.","znovu běží."));},RowColor,16);
        Btn(root.transform,UCText.Pick("Back up saves","Záloha uložených pozic"),488,352,462,44,delegate{Session.Backup();Session.Status=UCText.Pick("Save backup is ready.","Záloha uložených souborů je připravena.");},RowColor,16);
        Label(root.transform,UCText.Pick("Edit resources, time, units and buildings live. Saves are backed up before the first edit.","Zdroje, čas, jednotky i budovy můžeš měnit za běhu. Před první změnou vznikne záloha."),20,416,930,58,16,Muted);
    }
}

public sealed class EditorRowHint : MonoBehaviour,IPointerEnterHandler
{
    public Action OnHover;
    public void OnPointerEnter(PointerEventData data){if(OnHover!=null)OnHover();}
}
