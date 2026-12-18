using System;
using UnityEngine;
using System.Collections.Generic;
using View=PaperIsland.View;

public partial class AppleGame:MonoBehaviour
{
    [Header("The island and chapter catalogue")]
    public PaperIsland island;
    public Chapter[] chapters={
        new Chapter("Яблочная площадь","Clues",45,34.55f),
        new Chapter("Маяк в тумане","Harbor"),
        new Chapter("Лавандовые холмы","Lavender",0,24f),new Chapter("Снежный перевал","Snow",0,26.5f),
        new Chapter("Башни заката","Towers",0,26.5f),new Chapter("Янтарный лес","Amber",0,26.5f)
    };
    static readonly string[][] labels={
        new[]{"","Кошки","Голуби","Картины","Бочки","Мешки","Мыши","Ключи","Бабочки"},
        new[]{"","Чайки","Крабы","Ракушки","Бутылки","Якоря","Штурвал","Колокол","Рыбы","Бухты каната","Фонари","Мухоморы","Улитки","Ящерицы","Кристаллы","Свитки","Компасы","Сундучки","Морские звёзды"},
        new[]{"", "Кролики", "Ежи", "Малиновки", "Шмели", "Шляпы", "Подковы", "Лейки", "Корзинки", "Букеты", "Банки мёда", "Божьи коровки", "Чашки", "Груши", "Катушки", "Свечи", "Жёлуди"},
        new[]{"","Лисы","Совы","Белки","Шишки","Варежки","Шарфы","Коньки","Ботинки","Шапки","Снеговики","Снежинки","Чайники","Крендели","Снегоступы","Вёдра","Подарки"},
        new[]{"","Сони","Ласточки","Черепахи","Улитки","Ключи","Шестерёнки","Песочные часы","Свитки","Письма","Чернильницы","Книги","Короны","Компасы","Свечи","Колокольчики","Жёлуди"},
        new[]{"","Ежи","Дятлы","Лягушки","Оленята","Мухоморы","Каштаны","Уточки","Стрекозы","Янтарь","Светлячки","Мёд","Заварники","Пироги","Шляпы","Корзинки","Лютни"}
    };
    string[] Names=>labels[index];
    enum Page {Home,Atlas,Play,Pause,Options,Guide,Confirm,Won,Gallery,Choose}
    Page screen=Page.Home,back;
    Clue[] clues;
    Journal journal;
    Clue[][] books;
    int index;
    Chapter chapter=>chapters[index];
    int total=>clues.Length;
    Bookmark progress=>journal.pages[index];
    int count=>progress.ids.Count;
    bool[] found=new bool[101],ticked=new bool[4];
    int chosen=-1,highlight,vacant=-1,offset;
    int[] tally,needed;
    int[] slots=>progress.slots;
    List<int> options=new List<int>();
    float sceneTime,ending=-1,marked=-1,glowUntil,messageUntil,born;
    const int HintDelay=30;
    double hintRemaining,lastHintTick;
    int HintSeconds=>(int)Math.Ceiling(hintRemaining);
    float[] painted=new float[101];
    float clock=>Time.unscaledTime;
    string message;
    bool QA,drag,held,pan,flying,resetView=true,unlocked;
    Vector2 press,last,mouse,pop;
    View from,to;
    float flight,length;
    Clue indicated;
    float S,W,H;
    int sw,sh;
    AudioSource tune,fx;
    AudioClip bell;
    bool Cover=>screen==Page.Home||screen==Page.Atlas||((screen==Page.Guide||screen==Page.Options)&&back==Page.Home);
    bool Ready=>ending<0 && screen==Page.Play;
    bool Open(int id)=>chapters[id].Available;
    void Start(){
        QA=Array.IndexOf(Environment.GetCommandLineArgs(),"-albumTest")>=0;
        Application.targetFrameRate=60;
        QualitySettings.vSyncCount=0;
        ConfigureTestRun();
        journal=QA&&testPhase<2?new Journal(chapters.Length):Journal.Read(chapters.Length);
        ConfigurePortable();
        if(!Open(journal.last))journal.last=0;
        books=new Clue[chapters.Length][];
        for(int i=0;i<chapters.Length;i++)if(Open(i)){
            books[i]=JsonUtility.FromJson<ClueBook>(Resources.Load<TextAsset>(chapters[i].resource).text).targets;
            journal.pages[i].Validate(books[i]);
        }
        if(!portable&&!QA&&Array.IndexOf(Environment.GetCommandLineArgs(),"-islandBench")<0&&!Application.isEditor && (Screen.fullScreen!=journal.fullscreen ||
            (!journal.fullscreen && Screen.height>Display.main.systemHeight-55)))SetFullscreen(journal.fullscreen);
        InitArt();InitSound();island.Init();
        Resize();Home();
        InitBench();StartTestIfRequested();
    }
    void InitSound(){
        tune=gameObject.AddComponent<AudioSource>();fx=gameObject.AddComponent<AudioSource>();
        tune.clip=Resources.Load<AudioClip>("Orchard");
        tune.loop=true;tune.volume=journal.music; tune.Play();
        int n=24000;
        float[] data=new float[n];
        for(int k=0;k<n;k++){
            double t=k/24000.0,x=2*Math.PI*523.25*t;
            data[k]=(float)((Math.Sin(x)+.26*Math.Sin(x*2)+.18*Math.Sin(x*3.93)*Math.Exp(-9*t))*Math.Min(1,t*110)*Math.Exp(-6*t)*.49);
        }
        bell=AudioClip.Create("Ceramic",n,1,24000,false);bell.SetData(data,0);
    }
    void Chime(float pitch=1,float volume=.35f){
        if(!fx)return;
        fx.pitch=pitch;fx.PlayOneShot(bell,journal.sounds*volume);
    }
    void Save(){if(!autoBench&&(!QA||testPhase>0))journal.Save();}
    void SetFullscreen(bool b){
        journal.fullscreen=b;
        if(!Application.isEditor){
            if(b)Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(Mathf.Min(1440,Mathf.RoundToInt(Display.main.systemWidth*.9f)),Mathf.Min(900,Mathf.RoundToInt(Display.main.systemHeight*.85f)),FullScreenMode.Windowed);
        }
        Save();
    }
    void Resize(){
        sw=OutputWidth;sh=OutputHeight;
        S=Mathf.Max(.1f,Mathf.Min(sw/1340f,sh/900f));W=sw/S;H=sh/S;
        island.dirty=true;
        if(resetView && !Cover)FocusAll(true);
    }
    void Go(Page p){
        if(p==Page.Play)lastHintTick=Time.unscaledTimeAsDouble;
        invalidate=true;sliding=0;screen=p;sceneTime=clock;held=false;drag=false;messageUntil=0;
        if(p==Page.Home || p==Page.Atlas){island.wave=40;island.sunset=0;island.dirty=true;flying=false;highlight=0;}
    }
    void Home(){
        Go(Page.Home);island.Free();
        island.view=new View(45,34.55f,new Vector3(0,1.35f,0),24.8f);
    }
    void Book(){
        Home();Go(Page.Atlas);
    }
    void Dialog(Page p){back=screen;Go(p);}
    void Return(){
        Go(back);Save();
    }
    void NewRun(){
        progress.Restart();
        Enter(index);
    }
    void Enter(int i){
        if(!Open(i))return;
        journal.last=index=i;
        clues=books[i];island.Show(i);
        Array.Clear(found,0,found.Length);Array.Clear(island.filled,0,island.filled.Length);
        needed=new int[Names.Length];tally=new int[Names.Length];
        foreach(var c in clues)needed[c.group]++;
        foreach(int id in progress.ids){found[id]=true;island.filled[id]=1;tally[clues[id-1].group]++;}
        if(slots==null||slots.Length!=4||slots[0]==0)progress.slots=i==0?new[]{1,2,4,5}:i>=2?new[]{1,3,5,9}:new[]{1,2,11,15};
        island.sunset=0;island.wave=count==total?40:-5;
        ending=-1;marked=-1;highlight=0;indicated=null;chosen=-1;unlocked=false;
        hintRemaining=HintDelay;
        Go(count==total?Page.Gallery:Page.Play);
        Prepare();FocusAll(true);Save();
    }
    int Slot(int group)=>Array.IndexOf(slots,group);
    void Prepare(){
        born=clock;options.Clear();vacant=-1;offset=0;
        for(int g=1;g<needed.Length;g++)if(tally[g]<needed[g]&&Slot(g)<0)options.Add(g);
        for(int i=0;i<4;i++){
            int g=slots[i];ticked[i]=tally[g]==needed[g];
            if(ticked[i]&&vacant<0)vacant=i;
        }
        if(vacant>=0&&options.Count>0){
            // Picking the last item runs in Update, before the choice cards handle input in LateUpdate.
            // Only a new press on the choice screen may activate a card or a page arrow.
            pressed=released=false;
            uiStart=Vector2.negativeInfinity;
            Go(Page.Choose);
        }
    }
    void ReplaceType(int group){
        if(screen!=Page.Choose||!options.Contains(group))return;
        slots[vacant]=group;SelectSlot(vacant);Go(Page.Play);Prepare();Save();
    }
    void SelectSlot(int slot){
        if(highlight!=0)Manual();
        indicated=null;
        chosen=slot;
        invalidate=true;
    }

    View Wide()=>WideFor(index,screen==Page.Gallery);
    View WideFor(int index,bool gallery){
        var chapter=chapters[index];
        float span=index>=4?24.48f:index==0?24.2f:index>=2?23.37f:22.35f;
        float height=Mathf.Max(span*H/(H-242),(index>=4?30.6f:30.25f)*H/W);
        var v=new View(chapter.angle,chapter.elevation,new Vector3(0,index==0?1.45f:index==5?2.15f:index==4?2.52f:index==3?1.93f:index==2?1.56f:.948f,0),height);
        if(!gallery)v.focus-=v.Up*height*77/H;
        return v;
    }
    void FocusAll(bool instant=false){
        Fly(Wide(),instant?0:.68f);
        resetView=true;highlight=0;invalidate=true;
    }
    void Fly(View v,float duration){
        from=island.view;to=v;length=duration;flight=clock;resetView=false;
        flying=duration>0 && journal.motion;
        if(!flying){island.view=v;island.dirty=true;}
    }
    View HintView(Clue t){
        float span=Mathf.Clamp(Mathf.Max(t.size)*6.8f,2.88f,6.6f)*H/(H-180);
        var v=new View(t.hint[0],t.hint[1],t.Position,span);
        v.focus-=v.Up*span*35/H;
        return v;
    }
    void TickHint(){
        if(!Ready || hintRemaining<=0)return;
        double now=Time.unscaledTimeAsDouble;
        int previous=HintSeconds;
        hintRemaining=Math.Max(0,hintRemaining-(now-lastHintTick));
        lastHintTick=now;
        if(previous!=HintSeconds)invalidate=true;
    }
    void Hint(){
        if(!Ready || hintRemaining>0)return;
        invalidate=true;
        indicated=null;
        if(chosen<0||ticked[chosen])chosen=Array.FindIndex(ticked,x=>!x);
        if(chosen<0)return;
        int g=slots[chosen];
        float best=1e6f;
        foreach(var c in clues){
            if(c.group!=g || found[c.id])continue;
            float cost=Vector3.Distance(island.view.focus,c.Position)+.036f*Mathf.Abs(Mathf.DeltaAngle(island.view.az,c.hint[0]));
            if(cost<best){best=cost;indicated=c;}
        }
        if(indicated==null)return;
        Fly(HintView(indicated),.79f);highlight=indicated.id;
        glowUntil=clock+4.3f;
        hintRemaining=HintDelay;
        lastHintTick=Time.unscaledTimeAsDouble;
        progress.hints++;Save();Chime(1.33f);
    }
    void Say(string s){invalidate=true;message=s;messageUntil=clock+1.65f;}
    void Take(int id,Vector2 pixel){
        if(!Ready||id<1||id>total||found[id]||screen!=Page.Play)return;
        int g=clues[id-1].group,slot=Slot(g);
        if(slot<0){Say("Этот вид можно будет выбрать позже");return;}
        invalidate=true;tally[g]++;ticked[slot]=tally[g]==needed[g];
        if(ticked[slot]&&chosen==slot)chosen=-1;
        found[id]=true;progress.ids.Add(id);
        painted[id]=marked=clock;pop=pixel/S;highlight=0;messageUntil=0;
        island.dirty=true;
        Chime(new[]{1f,1.26f,1.5f,2f}[(count-1)%4],.78f);
        if(count==total){
            progress.complete=true;
            island.source=clues[id-1].Hotspot;ending=clock;
            FocusAll();
        }else if(ticked[slot])Prepare();
        Save();
    }
    void Click(Vector2 pixel){Take(island.Pick(pixel,portable?Mathf.Max(8,13*S):Mathf.Max(2,3*S)),pixel);}
    void BackKey(){
        switch(screen){
            case Page.Choose:Book();break;
            case Page.Atlas:Home();break;
            case Page.Options: case Page.Guide:case Page.Confirm:Return();break;
            case Page.Pause: Go(Page.Play);break;
            case Page.Play: if(ending<0)Go(Page.Pause);break;
            case Page.Won:case Page.Gallery: Book();break;
        }
    }
    float ClampZoom(float height)=>Mathf.Clamp(height,1.25f,Mathf.Max(40f,Wide().height));
    void Zoom(float steps,Vector2 pivot){
        Manual();
        var v=island.view;
        float h=ClampZoom(v.height*Mathf.Exp(-steps*.175f*journal.sensitivity));
        v.focus+=((pivot.x-W*.5f)*v.Right-(pivot.y-H*.5f)*v.Up)*((v.height-h)/H);
        v.height=h;SetView(v);
    }
    void SetView(View v){
        v.focus.x=Mathf.Clamp(v.focus.x,-12,12);
        v.focus.y=Mathf.Clamp(v.focus.y,-7,11);
        v.focus.z=Mathf.Clamp(v.focus.z,-12,12);
        v.el=Mathf.Clamp(v.el,-78,86);
        island.view=v;island.dirty=true;
    }
    void Manual(){if(highlight!=0)invalidate=true;flying=false;resetView=false;highlight=0;}
    bool OverUI(Vector2 p){
        if(p.y<109 && (p.x<430||p.x>W-273))return true;
        if(screen==Page.Gallery)return p.y>H-115;
        return (p.y>H-163 && Mathf.Abs(p.x-W/2)<360)||(p.y>H-213&&Mathf.Abs(p.x-W/2)<144)||(p.y>H-163&&Mathf.Abs(p.x-HintX)<78);
    }
    void Controls(){
        if(Input.GetKeyDown(KeyCode.Escape)){BackKey();return;}
        if(!portable&&Input.GetKeyDown(KeyCode.F11))SetFullscreen(!Screen.fullScreen);
        if(screen==Page.Choose){
            if(Input.GetKeyDown(KeyCode.LeftArrow))offset=Mathf.Max(0,offset-3);
            if(Input.GetKeyDown(KeyCode.RightArrow)&&offset+3<options.Count)offset+=3;
            for(int i=0;i<3;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))&&offset+i<options.Count){ReplaceType(options[offset+i]);return;}
            return;
        }
        if((screen!=Page.Play&&screen!=Page.Gallery)||ending>=0)return;
        if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.R))FocusAll();
        if(screen==Page.Play){
            for(int i=0;i<4;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))&&!ticked[i])SelectSlot(chosen==i?-1:i);
            if(Input.GetKeyDown(KeyCode.H))Hint();
        }
        Vector2 p=mouse;
        bool free=!OverUI(p);
        if(free&&Input.mouseScrollDelta.y!=0)Zoom(Input.mouseScrollDelta.y,p);
        if(free && (Input.GetMouseButtonDown(0)||Input.GetMouseButtonDown(1)||Input.GetMouseButtonDown(2))){
            pan=Input.GetMouseButton(1)||Input.GetMouseButton(2)||Input.GetKey(KeyCode.LeftShift);
            press=last=p;drag=false;held=true;
        }
        if(held){
            if((press-p).sqrMagnitude>20)drag=true;
            if(drag){
                Manual();var v=island.view;Vector2 d=p-last;
                if(pan)v.focus+=(-v.Right*d.x+v.Up*d.y)*(v.height/H);
                else{v.az-=d.x*.29f*journal.sensitivity;v.el+=d.y*.24f*journal.sensitivity;}
                SetView(v);
            }
            last=p;
            if(!Input.GetMouseButton(0)&&!Input.GetMouseButton(1)&&!Input.GetMouseButton(2)){
                if(drag||pan)released=false;
                if(free&&!drag&&!pan&&screen==Page.Play&&!flying)Click(p*S);
                held=false;drag=false;
            }
        }
        float x=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0);
        float y=(Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0);
        if(x!=0||y!=0){Manual();var v=island.view;v.az+=x*Time.unscaledDeltaTime*75;v.el+=y*Time.unscaledDeltaTime*55;SetView(v);}
    }
    void Update(){
        if(Screen.width<1||Screen.height<1)return;
        if(sw!=OutputWidth||sh!=OutputHeight)Resize();
        if(fetching!=null){CheckLoad();return;}
        TickHint();
        mouse=Point(Input.mousePosition);
        pressed=!QA&&Input.GetMouseButtonDown(0);
        released=!QA&&Input.GetMouseButtonUp(0);
        bool touching=TouchControls();
        if(pressed)uiStart=mouse;
        if(benchQueued||testing){
            try{BenchTick();}catch(Exception e){Debug.LogException(e);FinishBench("Ошибка теста. Проверьте журнал игры.");}
            return;
        }
        if(showReport){if(Input.GetKeyDown(KeyCode.Escape))showReport=false;return;}
        if(!QA&&!touching&&screen==Page.Home&&Input.GetKeyDown(KeyCode.F8)){benchQueued=true;return;}
        if(!QA&&!touching)Controls();
        if(Cover)return;
        if(flying){
            float q=Mathf.Clamp01((clock-flight)/length);
            island.view=View.Interpolate(from,to,Mathf.SmoothStep(0,1,q));island.dirty=true;
            if(q>=1)flying=false;
        }
        if(screen!=Page.Play&&screen!=Page.Choose)return;
        foreach(int id in progress.ids)if(island.filled[id]<1){
            island.filled[id]=journal.motion?Mathf.SmoothStep(0,1,(clock-painted[id])*2.4f):1;
            island.dirty=true;
        }
        if(ending>=0){
            float t=clock-ending;
            island.wave=journal.motion?Mathf.Lerp(-3,34,Mathf.Clamp01((t-.52f)/1.9f)):40;
            island.dirty=true;
            if(t>(journal.motion?3.15f:.72f)){ending=-1;Chime(1.5f,.69f);Go(Page.Won);}
        }
    }
    Rect Hero{
        get{
            float h=Mathf.Min(H*.93f,W*.51f);
            return new Rect(W*.683f-h*.61f,H*.502f-h*.5f,h*1.22f,h);
        }
    }
    void LateUpdate(){
        if(sw<1||sh<1)return;
        if(showReport||(!testing&&Cover)){Canvas();return;}
        if(island.quality!=journal.quality){island.quality=journal.quality;island.dirty=true;}
        island.Draw(new Rect(0,0,sw,sh));
        Canvas();
    }
    void OnApplicationFocus(bool focus){if(!focus){held=false;if(testing&&!autoBench)cancelBench=true;}}
    void OnApplicationQuit(){if(journal!=null)Save();}
    partial void StartTestIfRequested();
}
