using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;

public partial class UltimateChangesCanvas
{
    static readonly Color Chosen=(Color)new Color32(145,48,30,255), Wood=(Color)new Color32(94,57,38,255);
    readonly Dictionary<int,Sprite> ornaments=new Dictionary<int,Sprite>();
    // Small original pixel emblems, in the same order as the mode selector.
    static readonly string[] emblems={
        "....x..../x..xxx..x/xx.x.x.xx/xxxxwxxxx/.xxxxxxx./.xxwwwxx./.xxxxxxx./........./.........",
        "x.......x/xx.....xx/.xxxxxxx./.xxxxxxx./.x.w.w.x./.xxxxxxx./..x...x../..xxxxx../...x.x...",
        "........./........./.xx...xx./x..x.x..x/x...w...x/x..x.x..x/.xx...xx./........./.........",
        "....x..../...xxx.../.x..x..x./xxx.x.xxx/.x..x..x./.x..x..x./.x..w..x./.x.....x./.........",
        "x.......x/x..xxx..x/xxxxxxxxx/.xxxxxxx./.xww.wwx./.xxx.xxx./..xxxxx../..x.x.x../.........",
        ".......x./xx....xxx/..x..x.x./...xx..../...xx..../..x..x.x./xx....xxx/.......x./.........",
        ".xxxxx.../.x...xxx./.x.w.x.x./.xwwwx.x./.x.w.x.x./.x...x.x./.xxxxx.x./...xxxxx./.........",
        "....x..../..xxxxx../.xxwwwxx./.xxxwxxx./.xxxwxxx./..xxxxx../...xxx.../....x..../.........",
        "....x..../...xxx.../..xxwxx../.xxwwwxx./.xxxxxxx./..xxxxx../...xxx.../....x..../.........",
        "....w..../...www.../..wwwww../.www.www./....x..../...xxx.../..xxxxx../.xxx.xxx./.........",
        "....xx.../...xx..x./....xxx../.xx.xx.../...xx.xx./.xxx.xx../..xxx..../..xx...../.x......."
    };
    // Barracks, Training Grounds, Smith, Alchemist, Warehouse, Lab, Academy, Tower.
    static readonly string[] annexArt={
        ".x..x..x./.xxxxxxx./..xxxxx../..x.x.x../..xxxxx../..xwwwx../..xw.wx../..xw.wx../.xxxxxxx.",
        ".xx...xx./.xxx.xxx./..xxxxx../...www.../...www.../..xx.xx../.xx...xx./x.x...x.x/.........",
        "........./....xxxxx/xxxxxxxxx/.xxxxxxx./...xxxx../....xx.../...xxxx../..xxxxxx./.........",
        "...www.../...x.x.../...x.x.../..x...x../.x..w..x./.xxxxxxx./.xxwxxxx./.xxxxxxx./..xxxxx..",
        "........./.xxxxxxx./.x.....x./.x.....x./.xxxwxxx./.x..w..x./.x.....x./.xxxxxxx./.........",
        ".....w.../..w....w./.....w.../.xxxxxxx./..x...x../..xwwwx../..xxwxx../...xxx.../..xxxxx..",
        "........./.xx...xx./xwwx.xwwx/xwwx.xwwx/xwwx.xwwx/xwwx.xwwx/xxxxwxxxx/....x..../.........",
        "....w..../...xxx.../..xxxxx../.xxxxxxx./...x.x.../...xxx.../...xwx.../..xxxxx../..x...x.."
    };
    Sprite Ornament(int key)
    {
        Sprite cached;
        if(ornaments.TryGetValue(key,out cached)&&cached!=null)return cached;
        bool badge=key>=0;
        int n=badge?11:20;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
        tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;
        string[] lines=badge?(key>=100?annexArt[key-100]:emblems[key]).Split('/'):null;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            Color c=Color.clear;
            if(badge){
                if(key>=100&&Mathf.Min(x,n-1-x)+Mathf.Min(y,n-1-y)>=2)
                    c=(x==0||x==10||y==0||y==10)?Color.black:Chosen;
                int row=9-y,col=x-1;
                if(row>=0&&row<9&&col>=0&&col<9){
                    char pixel=lines[row][col];
                    if(pixel!='.')c=pixel=='w'?White:Color.Lerp((Color)new Color32(228,116,21,255),(Color)new Color32(255,244,107,255),y/9f);
                    else if(row>0&&lines[row-1][col]!='.')c=Color.black;
                }
            }else{
                int a=Mathf.Min(x,n-1-x),b=Mathf.Min(y,n-1-y);
                int depth=Mathf.Min(Mathf.Min(a,b),a+b-4);
                if(depth>=0){
                    bool lit=a<b?x<n/2:y>=n/2;
                    c=depth<2?Color.black:depth==2?(key==-1?Gold:(Color)new Color32(184,123,71,255)):
                        depth==3?(lit?(Color)new Color32(255,226,162,255):(Color)new Color32(76,36,22,255)):
                        depth<6?(lit?(Color)new Color32(147,92,55,255):(Color)new Color32(42,22,21,255)):Color.white;
                }
            }
            tex.SetPixel(x,y,c);
        }
        tex.Apply(false,true);
        Vector4 border=badge?Vector4.zero:new Vector4(8,8,8,8);
        var sprite=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,border);
        ornaments[key]=sprite;return sprite;
    }
    void TrimFrame(GameObject root,bool ornate)
    {
        var edge=Obj("Trim",root.transform,0,0,0,0);
        var r=edge.GetComponent<RectTransform>();
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
        var image=edge.AddComponent<Image>();image.raycastTarget=false;
        image.sprite=Ornament(ornate?-1:-2);image.type=Image.Type.Sliced;image.fillCenter=false;
    }
    void Emblem(Transform parent,int key)
    {
        var image=Obj("Crest",parent,12,16,44,44).AddComponent<Image>();
        image.sprite=Ornament(key);image.raycastTarget=false;
    }
    readonly Sprite[] wingIcons=new Sprite[189];
    readonly SpriteRenderer[] wings=new SpriteRenderer[27];
    readonly BuildingCity[] hosts=new BuildingCity[27];
    Sprite Wing(int id,int phase=0){
        if(id<=8)return House(id,16);
        int key=id+27*phase;
        if(wingIcons[key]!=null)return wingIcons[key];
        string[] patterns={
            "....ww......./....wc..dd.../....ww.ddd.../.....wdcd..../..dddoddd..../.drrdwdwrd.../drrddwcwwrd../ddddwwdddddd./.dbwwcbdbbd../.dbccddbddd../.dbbcdwbdbd../.dddddddddd..",
            "........ddd../........dcd../...ddddddbd../..dccccccbd../.dcbddddcbdd./.dbdffffdbbd./dcbdfoofdbcd./dbbddyyddbbd./dddddddddddd./.dbbccccbbd../.dddddddddd..",
            "....ddd....../....dcd....../..dddbddd..../.drrrrrrrd.../drrrrrrrrrd../ddddddddddddd/.dbbbbbbbddbd/.dcdododdcdcd/.dbdododdbdbd/.dcdydydccddd/.dbbbbbbbbd../.dddddddddd..",
            "......dd...../.....dyd...../.....dyd...../..dddyd.ddd../.doooooddbbd./dyyyyyyydcbd./dooooooodbbd./dddddddddddd./.dbbdbbddcbd./.dccdccddbbd./.ddddddddddd.",
            "..dddddddd.../..dccccbbd.../..ddddddbd.../.....dcdcd.../....dddbbd.../...dgggdcd.../..dggggdbddd./.ddddddddggd./.dbccccbdggd./.ddddddddddd.",
            "...dddd....../...dgcd....../...dbgd....../..ddggdd...../..dgggbdd..../.dgccggbd..../dggddddggd.../dbdfoofdbddd./dgdoyyodgggd./dbdddddbbbgd./dddddddddddd.",
            "....ddd....../...dyyyd...../..doyyyod..../.ddddddddd.../.dyyyyyyod.../ddddddddddd../doyydddyyod../doyydddyyod../ddddddddddd../..db...db....",
            ".....dddd..../....dwiipd.../...diiipppd../....dippd..../.....dpd...../.ddddddddddd./.dcoyyyooobd./.ddddddddddd./..dbd...dbd../..ddd...ddd..",
            ".........dd../........dwd../......ddwd.../..ddddcwd..../.dwwwwddwwwd./.dwbbwdwbbwd./.dwwwddwwwdd./ddddddddddddd/dbccccccccbd./.dbd....dbd..",
            ".....w......./..i..p..i..../....pip....../...piwip...../....pip....../.dd..p..dd.../.dgdddddgd.../.dgiippigd.../..dgpppgd..../.ddddddddd..."
        };
        var tex=new Texture2D(14,20,TextureFormat.RGBA32,false);
        tex.filterMode=FilterMode.Point;tex.wrapMode=TextureWrapMode.Clamp;
        tex.SetPixels32(new Color32[280]);
        int[] colors={0x261822,0x714336,0xcb9261,0xffe6a1,0xb64932,0xfb902a,0xffdc58,0xd03116,0x75768b,0x52e6f4,0x9953ce};
        var lines=patterns[id>=23?id-17:id-9].Split('/');
        for(int j=0;j<lines.Length;j++)for(int x=0;x<lines[j].Length;x++){
            int slot="dbcwroyfgip".IndexOf(lines[j][x]);if(slot<0)continue;
            int rgb=colors[slot];
            tex.SetPixel(x,lines.Length-j-1,new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
        }
        PaintWork(tex,id,phase,lines.Length);
        tex.Apply(false,true);
        return wingIcons[key]=Sprite.Create(tex,new Rect(0,0,14,phase==0?14:20),new Vector2(.5f,0),16,0,SpriteMeshType.FullRect);
    }
    static int WorkPhase(bool active,bool night,int tick){
        return active?1+(tick&3):night?5+(tick&1):0;
    }
    static void PaintWork(Texture2D tex,int id,int phase,int height){
        if(phase==0)return;
        int x=id==10?9:id==12?6:id==13?7:5;
        bool hot=id==10||id==11||id==14;
        int lamp=id==10?6:id==11?4:id==14?4:8;
        var amber=new Color32(255,169,46,255);
        var gold=new Color32(255,236,131,255);
        tex.SetPixel(lamp,2,amber);
        tex.SetPixel(lamp,3,(phase&1)==0?gold:amber);
        if(phase>4)return;
        for(int i=0;i<3;i++){
            int t=(phase-1+2*i)%6;
            int y=height+t;
            int a=x+t/3+(i&1);
            var tint=hot?new Color32(224,211,198,(byte)(210-25*t)):new Color32(255,219,143,(byte)(245-30*t));
            tex.SetPixel(a,y,tint);
            if(hot){tex.SetPixel(a+1,y,tint);tex.SetPixel(a,y+1,tint);}
        }
    }
    void UpdateWing(BuildingCity b,SpriteRenderer host,int id){
        var wing=wings[id];
        if(wing==null)wing=wings[id]=new GameObject("UC "+FacilityNames(false)[id]).AddComponent<SpriteRenderer>();
        hosts[id]=b;wing.enabled=true;
        bool active=id>=9&&CampaignRules.WorkedAt[id]==b&&CampaignRules.WorkedUntil[id]>Time.time;
        int phase=id<9?0:WorkPhase(active,DaytimeManager.Instance!=null&&DaytimeManager.Instance.IsNight(),Mathf.FloorToInt(Time.time*4));
        wing.sprite=Wing(id,phase);
        var bounds=host.bounds;
        float px=Mathf.Abs(host.transform.lossyScale.x)/host.sprite.pixelsPerUnit;
        float step=px*(id<=8?.52f:1f);
        wing.transform.localScale=Vector3.one*step*wing.sprite.pixelsPerUnit;
        float side=bounds.center.x>=0?1:-1;
        wing.transform.position=new Vector3(bounds.center.x+side*(bounds.extents.x-px*1.5f),b.GetPosition().y-px,bounds.center.z);
        wing.sortingLayerID=host.sortingLayerID;wing.sortingOrder=Mathf.Min(32767,host.sortingOrder+1);
        wing.gameObject.layer=host.gameObject.layer;wing.color=host.color;
    }
    readonly SpriteRenderer[] crests=new SpriteRenderer[23];
    float nextCrestCheck;
    bool crestError;
    float retryCrests;
    void RefreshCrests(){
        if(Time.unscaledTime<retryCrests||Time.unscaledTime<nextCrestCheck)return;
        nextCrestCheck=Time.unscaledTime+.25f;
        try{
            Models();
            int used=0;
            var run=CampaignRules.Run;
            if(run!=null&&run.Districts.Count>0&&Session.InGame&&CityManager.Instance!=null){
                foreach(var b in CityManager.Instance.GetBuildings()){
                    if(b==null||b.ShouldRemove())continue;
                    int id=CampaignRules.District(b);
                    if(id>=15&&id<=22){
                        var body=b.GetSpriteRenderer();
                        if(body!=null&&body.enabled&&CampaignRules.GrandReady(id)){
                            used|=1<<id;
                            ShowGrandBadge(body,id);
                        }
                        continue;
                    }
                    if(id<=0||id>=wings.Length)continue;
                    var host=b.GetSpriteRenderer();
                    if(host==null||!host.enabled||!host.gameObject.activeInHierarchy||host.sprite==null)continue;
                    used|=1<<id;
                    if(!(b is BuildingDecoration)||id>8){UpdateWing(b,host,id);continue;}
                    if(CampaignRules.Current.Read("hideCrests")!=0)continue;
                    var flag=crests[id];
                    if(flag==null){
                        flag=crests[id]=new GameObject("UC Annex Crest").AddComponent<SpriteRenderer>();
                        flag.sprite=Ornament(99+id);
                    }
                    var bounds=host.bounds;
                    float pixel=Mathf.Abs(host.transform.lossyScale.x)/host.sprite.pixelsPerUnit;
                    flag.transform.localScale=Vector3.one*(pixel*flag.sprite.pixelsPerUnit);
                    flag.transform.position=new Vector3(bounds.center.x,bounds.max.y+pixel*6,bounds.center.z);
                    flag.sortingLayerID=host.sortingLayerID;
                    flag.sortingOrder=Mathf.Min(32767,host.sortingOrder+1);
                    flag.gameObject.layer=host.gameObject.layer;
                    flag.enabled=true;
                }
            }
            for(int i=15;i<=22;i++)if(crests[i]!=null&&(used&(1<<i))==0)crests[i].enabled=false;
            for(int i=1;i<wings.Length;i++){
                bool on=(used&(1<<i))!=0;
                if(wings[i]!=null&&(!on||hosts[i]==null||CampaignRules.District(hosts[i])!=i))wings[i].enabled=false;
                if(i<crests.Length&&crests[i]!=null&&(!on||CampaignRules.Current.Read("hideCrests")!=0||(wings[i]!=null&&wings[i].enabled)))crests[i].enabled=false;
            }
            crestError=false;
        }catch(System.Exception ex){
            retryCrests=Time.unscaledTime+2;
            RemoveCrests();
            if(!crestError)Mod.Report("Annex crests: "+ex);
            crestError=true;
        }
    }
    void RemoveCrests(){foreach(var w in wings)if(w!=null)Destroy(w.gameObject);foreach(var flag in crests)if(flag!=null)Destroy(flag.gameObject);}
    void ClearArt(){
        LeaveStock();stockAnchor=null;
        if(stockBar!=null)Destroy(stockBar);
        RemoveCrests();
        foreach(var sprite in ornaments.Values)if(sprite!=null){Destroy(sprite.texture);Destroy(sprite);}
        foreach(var sprite in wingIcons)if(sprite!=null){Destroy(sprite.texture);Destroy(sprite);}
        System.Array.Clear(wingIcons,0,wingIcons.Length);
        foreach(var art in grandFrames.Values)if(art!=null){Destroy(art.texture);Destroy(art);}grandFrames.Clear();
        ornaments.Clear();foreach(var m in models)if(m!=null)Destroy(m);foreach(var s in houses)if(s!=null){Destroy(s.texture);Destroy(s);}
    }
}






public partial class UltimateChangesCanvas
{
    GameObject stockBar;
    float stockAt;
    int stockHover=-1;
    RectTransform stockAnchor;
    readonly Vector3[] stockCorners=new Vector3[4];
    void LeaveStock(){
        if(stockHover<0)return;
        stockHover=-1;
        if(TooltipManager.Instance!=null)TooltipManager.Instance.Hide();
    }
    void ShowStockTip(int i){
        var tips=TooltipManager.Instance;
        if(tips==null)return;
        var rect=(RectTransform)stockSlots[i].transform;
        var pos=rect.TransformPoint(new Vector3(rect.rect.center.x,rect.rect.yMin-7,0));
        tips.SetAnchor(TooltipManager.AnchorPresets.Top);
        tips.Display(stockTips[i],pos,true);
        stockHover=i;
    }
    static float BelowStock(float top,float width,float height,float left,float right,float upper,float lower,float gap){
        return right>0&&left<width&&upper<top+height&&lower>top?lower+gap:top;
    }
    bool stockWarned;
    readonly GameObject[] stockSlots=new GameObject[7];
    readonly TMPro.TextMeshProUGUI[] stockNumbers=new TMPro.TextMeshProUGUI[7];
    readonly string[] stockTips=new string[7];
    readonly int[] stockAmounts=new int[7];
    static readonly ResourceType[] extras={ResourceType.Flour,ResourceType.Bread,ResourceType.Raw,ResourceType.Cooked};
    static readonly string[] stockCs={"Mouka","Chléb","Syrové maso","Jídlo","Ostatky","Katalyzátory","Zajatá monstra"};
    static readonly string[] stockEn={"Flour","Bread","Raw meat","Cooked food","Remains","Catalysts","Captured monsters"};
    // The native food panel can activate one frame after inspection starts.
    static bool NativeStock(int index,bool inspecting,bool active){
        return active || (inspecting && index>=1 && index<=3);
    }
    static bool ShowStock(int index,int mode,int amount,bool source,bool native){
        return mode!=2&&!native&&(mode==1||source||(index>=4&&amount>0));
    }
    // Draw the same stepped frame and inset wells as the resource HUD at its own pixel scale.
    static readonly string[] stockArt={
        "...#####.../..#wwwww#../.#wwwwwws#./.#wwwwwws#./.#w##w##s#./.#s##w##s#./..#ss#ss#../...#www#.../.#.#sws#.#./#ww#####ww#/.##.....##.",
        "....###..../...#ggg#.../....#w#..../...#wsw#.../....#s#..../...#wcs#.../..#wcccb#../.#wcccccb#./.#cccccbb#./..#bbbbb#../...#####...",
        "...#####.../..#ggggg#../.#########./.#g#g#g#g#./.#g#rrr#g#./.#g#wrw#g#./.#g#rrr#g#./.#g#bbb#g#./.#########./.#ggggggg#./.#########."
    };
    static readonly string[] rewardArt={
        ".........../.###...###./#rrr###rrr#/#rwwrrrrrr#/#rwrrrrrrr#/#rrrrrrrrr#/.#rrrrrrr#./..#rrrrr#../...#rrr#.../....#r#..../.....#.....",
        ".......####/......#www#/.....#wwws#/....#wwws#./..##wwws#../..#gwws#.../...#gs#..../..#sgg#..../.#s#.#g#.../#g#...##.../.#.........",
        ".....#####./....#www#../...#wwg#.../..#wwg#..../.#wwgg####./#ggggggg#../####ggg#.../...#gg#..../..#gg#...../.#gg#....../#g##.......",
        "...#####.../..#rrrrr#../.#rwwwwwr#./#rwwrrrwwr#/#rwrwwwrwr#/#rwrwrwrwr#/#rwrwwwrwr#/#rwwrrrwwr#/.#rwwwwwr#./..#rrrrr#../...#####...",
        "......####./.....#www#./....#wws#../...#wws#.../.##wws#..../#ggss#####./#ggggggggg#/.#gggggggg#/..###gggg#./....#####../...........",
        "....###..../.##.#g#.##./.#g#gwg#g#./..#ggggg#../##gg###gg##/#gwg#.#ggg#/##gg###gg##/..#ggggg#../.#g#ggg#g#./.##.#g#.##./....###....",
        "....###..../...#gwg#.../..#ggggg#../.#gg###gg#./#gg#ccc#gg#/#g#cwwwc#g#/#gg#cbc#gg#/.#gg#b#gg#./..#ggggg#../...#ggg#.../....###....",
        ".........../..#######../.#ggggggg#./#grrrrrrrg#/#grrrrrrrg#/####ggg####/#grr#w#rrg#/#grr###rrg#/#grrrrrrrg#/.#########./..........."
    };
    static readonly string[] trainingArt={
        "....###..../..##gwg##../##gggwggg##/#gbbcbbbgg#/#gbbcbbbg#./#gbbcbbbg#./.#gbcbbg#../.#gbcbgg#../..#gcgg#.../...#gg#..../....##.....",
        ".##.....##./#rs#.##.#s#/#rr##gg#rr#/#rrr#gg#rr#/.##r#gg#r#./...#ggg##../....#g#..../....#g#..../....#s#..../....#s#..../....###....",
        "....###..../...#gwg#.../...#gwg#.../.###gwg###./#gwwwwwwwg#/.###gwg###./...#gwg#.../...#gwg#.../...#gwg#.../...#ggg#.../....###....",
        "......####./.....#gcg#./....#gcgg#./...#gcg##../..#gcg#..../.#gcg#...../#gcg#....../#gg#......./.#s#......./#s#......../##.........",
        "....###..../..##grg##../.#rwwrwwr#./.#w..r..w#./#gw.#g#.wg#/#rrrgwgrrr#/#gw.#g#.wg#/.#w..r..w#./.#rwwrwwr#./..##grg##../....###....",
        ".....#...../....#w#..../...#gcg#.../..#ggcgg#../.#rrgcgbb#./#rrrgwcbbb#/.#rrgcgbb#./..#ggcgg#../...#gcg#.../....#g#..../.....#.....",
        ".....#...../....#r#..../...#rr#..../...#rgr#.#./.#.#rgg#r#./.#rrgggrr#./#rrggwgrrr#/#rggwwwggr#/.#rggwggg#./..#rrggr#../...#####...",
        "....#c#..../..#.#w#.#../.#c##w##c#./..#cwwwc#../##ccwwwcc##/cwwwwwwwwwc/##ccwwwcc##/..#cwwwc#../.#c##w##c#./..#.#w#.#../....#c#....",
        "...#####.../..#ccccc#../.#cwwwc#.../#ccwwc#..../###wc#####./..#wwwwwc#./..####wc#../....#wc#.../...#wc#..../..#cc#...../..###......",
        "........#../.......#s#./......#sss#/.....#ssw#./..#.#ssw#../.#s#ssw#.../..#ssw#..../..#ss#...../.#s##s#..../#s#..#...../.#.........",
        "..#.....#../.#g#.###g#./#gwg#gggwg#/.#g#gwg#g#./..#.#g#.#../.#g#ggg#g#./..#gwwwg#../.#gwwwwwg#./.#gwg#gwg#./..#g#.#g#../...#...#...",
        ".#.#.#.#.#./#g#g#g#g#g#/#ggggggggg#/.#ggwwwgg#./..#ggggg#../..#gw#wg#../..#ggggg#../.#ggggggg#./.#gg###gg#./#ggggggggg#/.#########.",
        "...#####.../..#rrrrr#../.#rrwwwrr#./#rrwwwwwrr#/#rw##w##wr#/#rw##w##wr#/.#rrw#wrr#./..#rrrrr#../..#r#r#r#../..#r#r#r#../...#.#.#...",
        ".....#...../....#r#..../...#rrr#.../...#rwr#.../..#rwwrr#../.#rrwrrrr#./#rrwrrrrrr#/#rrwrrrrrr#/.#rrrrrrr#./..#rrrrr#../...#####...",
        ".......###./.....##bbb#/...##bbbwb#/..#bbbbwbb#/.#bbbbwbbb#/.#bbbwbbb#./.#bbwbbbb#./..#bbbb##../.#b####..../#b#......../.#.........",
        ".#...#...#./#c#.#c#.#c#/.#c#ccc#c#./..#cwwwc#../.#cwwwwwc#./#ccw#w#wcc#/.#cwwwwwc#./..#cwwwc#../.#c#ccc#c#./#c#.#c#.#c#/.#...#...#."
    };
    Sprite TrainingIcon(string path){
        int i=System.Array.IndexOf(CampaignRules.RankPaths,path);
        return i<0?null:PixelIcon(240+i,trainingArt[i]);
    }
    Sprite RewardIcon(int id){return PixelIcon(220+id,rewardArt[id]);}
    Sprite StockIcon(int id){return PixelIcon(200+id,stockArt[id]);}
    Sprite PixelIcon(int key,string art){
        Sprite cached;
        if(ornaments.TryGetValue(key,out cached)&&cached!=null)return cached;
        string[] rows=art.Split('/');
        var t=new Texture2D(11,11,TextureFormat.RGBA32,false);
        t.filterMode=FilterMode.Point;t.wrapMode=TextureWrapMode.Clamp;
        Color32[] palette={new Color32(0,0,0,0),new Color32(24,12,22,255),new Color32(255,244,218,255),new Color32(181,149,123,255),new Color32(235,163,61,255),new Color32(73,245,222,255),new Color32(17,100,146,255),new Color32(202,48,57,255)};
        for(int y=0;y<11;y++)for(int x=0;x<11;x++)t.SetPixel(x,10-y,palette[".#wsgcbr".IndexOf(rows[y][x])]);
        t.Apply(false,true);
        return ornaments[key]=Sprite.Create(t,new Rect(0,0,11,11),new Vector2(.5f,.5f),100);
    }
    static int StockColumns(int count){return count>6?4:count;}
    void StockFrame(int inset,int corner,Color color){
        for(int j=0;j<2;j++){
            var rect=(RectTransform)Obj("Frame",stockBar.transform,0,0,0,0).transform;
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=new Vector2(inset+(j==0?corner:0),inset+(j==1?corner:0));
            rect.offsetMax=-rect.offsetMin;
            Box(rect.gameObject,color).raycastTarget=false;
        }
    }
    bool inspectStock;
    static readonly System.Reflection.FieldInfo inspectionFlag=HarmonyLib.AccessTools.Field(typeof(CityManager),"m_WorkerToggle");
    static int StockMode(int setting,bool inspecting){
        return setting==0&&inspecting?1:setting;
    }
    static bool IsInspecting(){
        var city=CityManager.Instance;
        if(city!=null&&inspectionFlag!=null)return (bool)inspectionFlag.GetValue(city);
        var keyboard=UnityEngine.InputSystem.Keyboard.current;
        return keyboard!=null&&(keyboard.leftAltKey.isPressed||keyboard.rightAltKey.isPressed);
    }
    void BuildStock(RectTransform anchor){
        var sample=anchor.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        stockAnchor=anchor;
        stockBar=Obj("UC stock",anchor.parent,0,0,540,62);
        stockBar.AddComponent<LayoutElement>().ignoreLayout=true;
        StockFrame(0,5,Color.black);
        StockFrame(3,3,new Color32(251,214,155,255));
        StockFrame(6,0,new Color32(184,115,66,255));
        for(int i=0;i<7;i++){
            int index=i;
            var slot=stockSlots[i]=Obj(stockEn[i],stockBar.transform,0,10,90,42);
            Box(Obj("Inset",slot.transform,8,3,80,36),new Color32(49,31,20,255)).raycastTarget=false;
            Box(Obj("Inset",slot.transform,11,0,74,42),new Color32(49,31,20,255)).raycastTarget=false;
            var img=Obj("Icon",slot.transform,0,0,42,42).AddComponent<Image>();
            img.sprite=i<4?RaceManager.Instance.GetResourceData(extras[i]).icon:StockIcon(i-4);
            img.preserveAspect=true;img.raycastTarget=false;
            var num=stockNumbers[i]=Obj("Amount",slot.transform,40,-2,43,46).AddComponent<TMPro.TextMeshProUGUI>();
            if(sample!=null&&sample.font!=null){num.font=sample.font;num.fontSharedMaterial=sample.fontSharedMaterial;}
            num.alignment=TMPro.TextAlignmentOptions.MidlineRight;
            num.enableAutoSizing=true;num.fontSizeMin=12;num.fontSizeMax=48;num.enableWordWrapping=false;
            num.raycastTarget=false;
            Box(slot,Color.clear);
            var trigger=slot.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var enter=new UnityEngine.EventSystems.EventTrigger.Entry{eventID=UnityEngine.EventSystems.EventTriggerType.PointerEnter};
            enter.callback.AddListener(delegate{
                ShowStockTip(index);
            });
            trigger.triggers.Add(enter);
            var leave=new UnityEngine.EventSystems.EventTrigger.Entry{eventID=UnityEngine.EventSystems.EventTriggerType.PointerExit};
            leave.callback.AddListener(delegate{if(stockHover==index)LeaveStock();});
            trigger.triggers.Add(leave);
        }
    }
    int stockVisibility=-1;
    float stockRetryAt;
    static int VisibleCounters(UIManager ui){
        if(ui==null)return -1;
        int mask=0;
        for(int i=0;i<extras.Length;i++){
            var native=ui.GetResourceAmount(extras[i]);
            if(native!=null&&native.activeInHierarchy)mask|=1<<i;
        }
        return mask;
    }
    void RefreshStock(){
        if(Time.unscaledTime<stockRetryAt)return;
        bool alt=IsInspecting();
        try{
            var ui=UIManager.Instance;
            int mask=Session.InGame&&RaceManager.Instance!=null?VisibleCounters(ui):-1;
            bool bossVisible=bossAnchor!=null&&bossAnchor.gameObject.activeInHierarchy&&trackedBoss!=null;
            if(bossVisible)mask|=1<<20;
            if(alt==inspectStock&&mask==stockVisibility&&Time.unscaledTime<stockAt&&!(dim.activeSelf&&stockBar!=null&&stockBar.activeSelf))return;
            stockVisibility=mask;
            if(alt!=inspectStock)LeaveStock();
            inspectStock=alt;
            stockAt=Time.unscaledTime+.25f;
            var run=CampaignRules.Run;
            var res=ResourceManager.Instance;
            int mode=(int)CampaignRules.Current.Read("stockRow");
            var wheat=mode==2||dim.activeSelf||ui==null||res==null||run==null||!Session.InGame||RaceManager.Instance==null?null:ui.GetResourceAmount(ResourceType.Wheat);
            if(wheat==null||!wheat.activeInHierarchy){
                LeaveStock();if(stockBar!=null)stockBar.SetActive(false);
                return;
            }
            var anchor=(RectTransform)wheat.transform;
            if(stockBar!=null&&stockAnchor!=anchor){LeaveStock();Destroy(stockBar);stockBar=null;}
            var ids=run.Districts;
            int captives=0;
            foreach(var c in run.Pens.Values)captives+=c.Count;
            stockAmounts[4]=run.Remains;stockAmounts[5]=run.Catalysts;stockAmounts[6]=captives;
            int shown=0;
            for(int i=0;i<7;i++){
                bool native=false,excess=false;
                if(i<4){

                    native=NativeStock(i,alt,(mask&(1<<i))!=0);
                    int capped=res.GetResourceAvailableAmount(extras[i],true);
                    stockAmounts[i]=alt?res.GetResourceAvailableAmount(extras[i],false):capped;
                    excess=stockAmounts[i]>capped;
                }
                bool source=i==0?ids.ContainsValue(9)||ids.ContainsValue(10):i==1?ids.ContainsValue(10):i<=3?ids.ContainsValue(11):
                    i==4?ids.ContainsValue(8):i==5?ids.ContainsValue(6):ids.ContainsValue(1)||CampaignRules.Current.HasMode("Monster Kingdom");
                bool visible=ShowStock(i,StockMode(mode,alt),stockAmounts[i],source,native);
                if(stockBar==null){
                    if(!visible)continue;
                    BuildStock(anchor);
                    for(int j=0;j<i;j++)stockSlots[j].SetActive(false);
                }
                if(!visible&&stockHover==i)LeaveStock();
                var slot=stockSlots[i];slot.SetActive(visible);
                if(!visible)continue;
                shown++;
                int n=stockAmounts[i];
                stockNumbers[i].text=n>9999?"9999+":n.ToString();
                stockNumbers[i].color=excess?Color.yellow:n==0?(Color)new Color32(255,0,0,255):Color.white;
                string hint=(UCText.Czech?stockCs:stockEn)[i]+"  "+n;
                if(stockTips[i]!=hint){stockTips[i]=hint;if(stockHover==i)ShowStockTip(i);}
            }
            if(stockBar==null)return;
            stockBar.SetActive(shown>0);
            if(shown==0)return;
            var rt=(RectTransform)stockBar.transform;
            var last=ui.GetResourceAmount(ResourceType.Ingot);
            float pitch=last==null?anchor.rect.width:anchor.InverseTransformPoint(last.transform.position).x/5f;
            if(pitch<=0)pitch=anchor.rect.width;
            rt.localScale=Vector3.one*(pitch/90f);
            int columns=StockColumns(shown),position=0;
            rt.sizeDelta=new Vector2(14+90*columns,shown>columns?110:62);
            for(int i=0;i<stockSlots.Length;i++){
                var cell=stockSlots[i];
                if(cell==null||!cell.activeSelf)continue;
                ((RectTransform)cell.transform).anchoredPosition=new Vector2(7+90*(position%columns),-10-48*(position/columns));
                position++;
            }
            float top=anchor.rect.height*.5f+pitch*.41f;
            if(bossVisible){
                bossAnchor.GetWorldCorners(stockCorners);
                top=Mathf.Max(top,anchor.rect.yMax-anchor.InverseTransformPoint(stockCorners[0]).y+pitch*.2f);
                if(badges!=null&&badges.activeInHierarchy){
                    ((RectTransform)badges.transform).GetWorldCorners(stockCorners);
                    top=Mathf.Max(top,anchor.rect.yMax-anchor.InverseTransformPoint(stockCorners[0]).y+pitch*.2f);
                }
            }
            // Keep the extension below expanded native counters within the same columns.
            for(int pass=0;pass<extras.Length;pass++){
            float priorTop=top;
            foreach(var type in extras){
                var original=ui.GetResourceAmount(type);
                if(original==null||!original.activeInHierarchy)continue;
                ((RectTransform)original.transform).GetWorldCorners(stockCorners);
                Vector3 lo=anchor.InverseTransformPoint(stockCorners[0]);
                Vector3 hi=anchor.InverseTransformPoint(stockCorners[2]);
                top=BelowStock(top,rt.sizeDelta.x*pitch/90f,rt.sizeDelta.y*pitch/90f,lo.x-anchor.rect.xMin,hi.x-anchor.rect.xMin,
                    anchor.rect.yMax-hi.y,anchor.rect.yMax-lo.y,pitch*.2f);
            }
            if(top==priorTop)break;
            }
            rt.position=anchor.TransformPoint(new Vector3(anchor.rect.xMin-pitch*.15f,anchor.rect.yMax-top,0));
        }catch(System.Exception e){
            LeaveStock();if(stockBar!=null){Destroy(stockBar);stockBar=null;}
            stockRetryAt=Time.unscaledTime+5;
            if(!stockWarned){stockWarned=true;Mod.Report("Stock bar: "+e);}
        }
    }
}



internal static partial class CampaignRules {
    static void BossPanelReady(SuperFantasyKingdom.UI.UIBossPanel __instance,Boss __0){
        if(__0==null||UltimateChanges.Self==null||UltimateChanges.Self.canvasDriver==null)return;
        UltimateChanges.Self.canvasDriver.BindBoss(__instance.transform.Find("HealthBar") as RectTransform,__0);
    }
}
public partial class UltimateChangesCanvas {
    Boss trackedBoss;
    RectTransform bossAnchor;
    GameObject badges;
    int badgeRevision=-1;
    bool badgeLanguage;
    internal void BindBoss(RectTransform anchor,Boss boss){
        bossAnchor=anchor;trackedBoss=boss;badgeRevision=-1;stockAt=0;
        RefreshBadges();
    }
    void RefreshBadges(){
        bool active=bossAnchor!=null&&bossAnchor.gameObject.activeInHierarchy&&trackedBoss!=null&&CampaignRules.Rush;
        if(active&&badgeRevision==CampaignRules.Revision&&badgeLanguage==UCText.Czech)return;
        if(badges!=null){badges.SetActive(false);Destroy(badges);badges=null;}
        badgeRevision=-1;
        if(!active)return;
        badgeRevision=CampaignRules.Revision;badgeLanguage=UCText.Czech;
        try{
            var names=new List<string>();var hints=new List<string>();var icons=new List<int>();
            BossTraits(CampaignRules.TypeKey(trackedBoss),badgeLanguage,names,hints,icons);
            if(icons.Count==0)return;
            float size=Mathf.Clamp(bossAnchor.rect.height,12,30);
            badges=Obj("Boss traits",bossAnchor,0,0,size*icons.Count,size);
            badges.AddComponent<LayoutElement>().ignoreLayout=true;
            var strip=(RectTransform)badges.transform;
            strip.anchorMin=strip.anchorMax=new Vector2(.5f,0);
            strip.pivot=new Vector2(.5f,1);
            strip.anchoredPosition=new Vector2(0,-2);
            for(int i=0;i<icons.Count;i++){
                var badge=Obj(names[i],strip,i*size,0,size,size);
                badge.AddComponent<Image>().sprite=Ornament(icons[i]);
                badge.AddComponent<ExpeditionTip>().report=names[i]+"\n"+hints[i];
            }
        }catch(System.Exception ex){Mod.Report("Boss traits: "+ex.Message);}
    }
}
