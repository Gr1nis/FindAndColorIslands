using UnityEngine;
using System.Collections.Generic;

public partial class AppleGame{
    static Color C(uint v,float alpha=1)=>new Color(((v>>16)&255)/255f,((v>>8)&255)/255f,(v&255)/255f,alpha);
    static readonly Color Ink=C(0x342e2a), Muted=C(0x76604d), Teal=C(0x225d57), Leaf=C(0x2d7566), Rust=C(0xb24a31), Cream=C(0xfff9e9), Gold=C(0xf7bf52), Tan=C(0xdac6a0), Sand=C(0xf1e6cd);
    Texture2D icons,sky,paper,grain,logo,classic,more;
    Texture2D[] chapterItems;
    Texture2D[] finished;
    int IslandCount=>labels.Length;
    Texture2D[] pictures=new Texture2D[6];
    Font serif,sans;
    int sliding;
    Rect Px(Rect r)=>new Rect(r.x*S,r.y*S,r.width*S,r.height*S);
    Rect Move(Rect r,float x,float y){r.position+=new Vector2(x,y);return r;}
    Rect Inset(Rect r,float m)=>new Rect(r.x+m,r.y+m,r.width-m*2,r.height-m*2);
    Rect Mid(float x,float y,float w,float h)=>new Rect(x-w/2,y-h/2,w,h);
    void InitArt(){
        icons=Resources.Load<Texture2D>("folio");sky=Resources.Load<Texture2D>("FrontSpan");logo=Resources.Load<Texture2D>("Logo");
        classic=Resources.Load<Texture2D>("Classics");more=Resources.Load<Texture2D>("Discoveries");
        chapterItems=new Texture2D[IslandCount];
        for(int i=2;i<IslandCount;i++)chapterItems[i]=Resources.Load<Texture2D>(PaperIsland.Names[i]+"Items");
        finished=new Texture2D[IslandCount];
        for(int i=0;i<finished.Length;i++)finished[i]=Resources.Load<Texture2D>("Finished"+i);
        for(int i=0;i<6;i++)pictures[i]=Resources.Load<Texture2D>("page"+i);
        serif=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Noto Serif","Cambria","Times New Roman","DejaVu Serif","Arial"},52);
        sans=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial","Roboto","Noto Sans","DejaVu Sans"},24);
        paper=new Texture2D(256,256,TextureFormat.RGBA32,false);
        grain=new Texture2D(256,256,TextureFormat.RGBA32,false);
        var random=new System.Random(218);
        for(int i=0;i<256;i++)for(int j=0;j<256;j++){
            float r=(new Vector2(i-128,j-128)).magnitude/160;
            paper.SetPixel(i,j,Color.Lerp(C(0xfffcf5),C(0xeeddbd),r*r*.85f));
            grain.SetPixel(i,j,C(0x72442b,(float)random.NextDouble()*.038f));
        }
        paper.Apply(false,true);grain.Apply(false,true);
    }
    void Sheet(Rect r,float radius=24){
        for(int i=1;i<=5;i++)Box(Inset(Move(r,0,4+i),-i*2),C(0x452a13,.024f),radius+i*2);
        Box(r,Cream,radius);Border(r,C(0x9a784f,.68f),radius,1.4f);
    }
    void T(float x,float y,string value,float size,Color color,bool title=false,bool bold=false){
        Txt(Mid(x,y,1050,size*1.7f),value,size,color,title,bold);
    }
    bool Hot(Rect r)=>r.Contains(mouse);
    bool Hit(Rect r){
        if(!released||!Hot(r)||!r.Contains(uiStart)||sliding!=0)return false;
        released=false;Chime(.78f,.21f);return true;
    }
    bool Button(Rect r,string label,int icon=-1,int kind=0,float fs=21){
        bool hot=Hot(r);
        Color bg=kind==1?Teal:kind==2?Rust:Cream,fg=kind==0?Ink:Cream;
        if(hot)bg=kind==0?C(0xffedc4):Color.Lerp(bg,Color.white,.1f);
        var b=r;if(hot&&journal.motion)b.y-=2;
        float rad=Mathf.Min(20,b.height*.46f);
        Box(Move(b,0,3),kind==0?C(0xbf9c6a):kind==1?C(0x143c38):C(0x82341e),rad);
        Box(b,bg,rad);
        Border(b,kind==0?C(0x977347):C(0x39211a,.54f),rad,1.5f);
        if(icon>=0)Icon(icon,b.x+34,b.center.y,29,kind>0?Cream:Teal);
        Txt(Move(b,icon<0?0:12,0),label,fs,fg,false,true);
        return Hit(r);
    }
    bool Round(float x,float y,int symbol,float size=55,bool active=false){
        var r=Mid(x,y,size,size);
        Box(Move(r,0,2.4f),C(0xa6845d),size/2);
        Box(r,active?Teal:Hot(r)?Gold:Cream,size/2);
        Border(r,C(0x84613e),size/2,1.3f);
        Icon(symbol,x,y,size*.53f,active?Cream:Ink);
        return Hit(r);
    }
    void Rule(float x,float y,float span){
        Box(new Rect(x-span/2,y,span/2-26,1.6f),C(0xb99861));
        Box(new Rect(x+26,y,span/2-26,1.6f),C(0xb99861));
        Icon(32,x,y-3,42);
    }
    float ArtWidth=>Mathf.Clamp(W,H*1.30f,H*2.15f);
    float MenuX=>Mathf.Max(265,W*.5f-.293f*ArtWidth);
    void DrawHome(){
        float x=MenuX,y=H*.49f;
        Pic(Mid(x,y-179,486,247),logo);
        T(x,y-37,"Н А Й Д И    И    Р А С К Р А С Ь",16,Teal,false,true);
        float b=y+17;
        int i=journal.last;
        bool playing=journal.pages[i].ids.Count>0 && journal.pages[i].ids.Count<books[i].Length;
        int next=Next(i-1);
        if(Button(Mid(x,b,334,70),playing?"Продолжить":"Играть",8,1,25)){
            if(playing)RequestIsland(i);else if(next>=0)RequestIsland(next);else Book();
        }
        if(Button(Mid(x,b+84,334,61),"Выбор уровня",9))Book();
        if(Button(Mid(x,b+159,334,61),"Настройки",10))Dialog(Page.Options);
        if(portable){
            if(Button(Mid(x,b+234,334,61),"Тест производительности",-1,0,19))benchQueued=true;
        }else if(Button(Mid(x,b+234,334,61),"Выход",11))Quit();
        if(Round(W-52,51,25))Dialog(Page.Guide);
        if(Round(W-120,51,journal.music>0?28:29)){
            if(journal.music>0){journal.previous=journal.music;journal.music=0;}
            else journal.music=journal.previous>0?journal.previous:.34f;
            tune.volume=journal.music;Save();
        }
    }
    int Next(int after){
        for(int k=1;k<=chapters.Length;k++){
            int i=(after+k+chapters.Length)%chapters.Length;
            if(Open(i)&&journal.pages[i].ids.Count<books[i].Length)return i;
        }
        return -1;
    }
    void Quit(){
        Save();
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
        #else
        Application.Quit();
        #endif
    }
    void Atlas(){
        Box(new Rect(0,0,W,H),C(0xfff4e0,.51f));
        float x=W/2,y=H/2;
        if(Button(new Rect(35,32,175,54),"Назад",12))Home();
        T(x,y-389,"Выбор уровня",50,Ink,true,true);
        T(x,y-334,"АТЛАС ОСТРОВОВ     /     ПРОЙДЕНО  "+journal.Wins+"  ИЗ  "+IslandCount,16,Teal,false,true);
        for(int i=0;i<6;i++){
            var c=chapters[i];var saved=journal.pages[i];bool open=Open(i),future=!c.Available;
            float cx=x+(i%3-1)*407, cy=y-135+(i/3)*361;
            Rect card=Mid(cx,cy,380,332);
            bool hover=Hot(card)&&open;
            if(hover && journal.motion){cy-=5;card.y-=5;}
            Sheet(card,22);
            if(hover)Border(card,Teal,22,3);
            Rect pic=Mid(cx,cy-53,350,195);
            Box(pic,C(0xfaf5eb));
            if(saved.complete && open)Pic(Mid(cx,cy-53,i==0?232:244,195),finished[i]);
            else Pic(pic,pictures[i],future?.88f:1);
            Box(new Rect(cx-165,cy-140,56,35),open?Teal:Ink,11);
            T(cx-137,cy-123,"0"+(i+1),18,Cream,false,true);
            if(saved.complete){Box(Mid(cx+143,cy-122,42,42),Leaf,23);Icon(14,cx+143,cy-122,25,Cream);}
            T(cx,cy+78,c.title,27,open?Ink:Muted,true,true);
            string caption=future?"Скоро":saved.ids.Count==books[i].Length?"Смотреть панораму":saved.ids.Count==0?(books[i].Length+(i==0?" предмета":" предметов")+"    ·    "+(labels[i].Length-1)+" видов"):"Продолжить    ·    "+saved.ids.Count+" из "+books[i].Length;
            Color color=open?Teal:Muted;
            Box(Mid(cx,cy+126,350,46),open?hover?Teal:C(0xe0ebd8):Sand,13);
            T(cx-(open?12:0),cy+125,caption,17,hover?Cream:color,false,true);
            if(open)Icon(24,cx+142,cy+125,24,hover?Cream:color);
            if(open && Hit(card))RequestIsland(i);
        }
    }

    void PlayHUD(){
        if(screen==Page.Gallery){
            if(Button(new Rect(30,27,232,57),"К уровням",12))Book();
            if(Button(Mid(W/2,H-62,300,58),"Сыграть заново",18,1))NewRun();
        }else{
            if(ending>=0)return;
            if(Round(59,56,15,62))Go(Page.Pause);
            var info=new Rect(104,20,311,86);
            Sheet(info,20);
            Txt(new Rect(123,26,277,30),chapter.title,21,Ink,true,true,-1);
            Box(new Rect(124,62,270,6),Sand,5);
            Box(new Rect(124,62,270*count/(float)total,6),Leaf,5);
            Txt(new Rect(124,70,257,28),"Найдено  "+count+" из "+total,17,Teal,false,true,-1);
            DrawTray();
            float x=W/2;
            HintButton();
            bool guide=journal.help&&highlight==0&&count==0&&clock-sceneTime<8;
            if(guide||messageUntil>clock){
                string s=messageUntil>clock?message:"Ищите все предметы четырёх видов";
                Box(Mid(x,H-236,498,40),C(0x283e36,.94f),20);T(x,H-237,s,17,Cream,false,true);
            }
            if(highlight>0 && clock<glowUntil && !flying){
                Vector2 c=island.Pixel(indicated.Hotspot)/S;
                float z=journal.motion?Mathf.Sin(clock*5)*8:0;
                Border(Mid(c.x,c.y,112+z,112+z),C(0xfff9e9,.9f),70,6);
                Border(Mid(c.x,c.y,112+z,112+z),Rust,70,3);
                Icon(33,c.x,c.y-56-z*.5f,31);
            }
            if(marked>=0&&clock-marked<.69f&&journal.motion){
                float a=(clock-marked)/.69f;
                for(int i=0;i<8;i++){
                    float f=i*.7854f+a*.4f,radius=18+a*(i%2==0?83:50);
                    Icon(33,pop.x+Mathf.Cos(f)*radius,pop.y+Mathf.Sin(f)*radius-35*a,36*(1-a));
                }
            }
        }
        if(Round(W-52,55,18))FocusAll();
        if(Round(W-121,55,19))Zoom(1.7f,new Vector2(W*.5f,H*.5f));
        if(Round(W-190,55,20))Zoom(-1.7f,new Vector2(W*.5f,H*.5f));
    }
    void Slide(int id,float x,float y,string label,ref float value,float max,float min=0){
        Txt(new Rect(x-265,y-21,230,42),label,20,Ink,false,true,-1);
        Rect bar=new Rect(x-27,y-5,215,10);
        
        if(pressed && Hot(Inset(bar,-14))){sliding=id;pressed=false;}
        if(sliding==id){
            value=Mathf.Lerp(min,max,(mouse.x-bar.x)/bar.width);
            if(released){sliding=0;Save();Chime(1.4f);released=false;}
        }
        float a=(value-min)/(max-min);
        Box(bar,Sand,6);Box(new Rect(bar.x,bar.y,bar.width*a,10),Teal,6);
        Box(Mid(bar.x+bar.width*a,y,24,24),Teal,15);Box(Mid(bar.x+bar.width*a,y,14,14),Cream,9);
        Txt(new Rect(x+191,y-21,76,42),Mathf.RoundToInt(value*100)+"%",18,Muted,false,true,1);
    }
    bool Toggle(float x,float y,string label,bool state){
        Rect r=Mid(x,y,530,48);
        Txt(r,label,20,Ink,false,true,-1);
        Box(Mid(x+234,y,63,34),state?Leaf:C(0xc8b89a),20);
        Box(Mid(x+(state?248:220),y,26,26),Cream,15);
        return Hit(r);
    }
    void Modal(){
        float x=W/2,y=H/2;
        Box(new Rect(0,0,W,H),C(0x1e231e,.51f));
        if(screen==Page.Options){
            Sheet(Mid(x,y,665,733),32);T(x,y-296,"Настройки",44,Ink,true,true);
            Slide(1,x,y-201,"Музыка",ref journal.music,1);tune.volume=journal.music;
            Slide(2,x,y-139,"Звуки",ref journal.sounds,1);
            Slide(3,x,y-77,"Чувствительность",ref journal.sensitivity,2,.35f);
            Box(Mid(x,y-28,535,1.5f),Tan);
            if(portable){
                if(Toggle(x,y+15,"Экономия заряда  ·  30 FPS",journal.economy)){
                    journal.economy=!journal.economy;Application.targetFrameRate=journal.economy?30:60;
                }
            }else if(Toggle(x,y+15,"На весь экран",journal.fullscreen))SetFullscreen(!journal.fullscreen);
            if(Toggle(x,y+75,"Сглаживание контуров",journal.quality))journal.quality=!journal.quality;
            if(Toggle(x,y+135,"Плавные переходы",journal.motion))journal.motion=!journal.motion;
            if(Toggle(x,y+195,"Подсказка при старте",journal.help))journal.help=!journal.help;
            if(Button(Mid(x-119,y+285,323,62),"Тест производительности",-1,0,19))benchQueued=true;
            if(Button(Mid(x+171,y+285,211,62),"Готово",14,1))Return();
        }else if(screen==Page.Pause){
            Sheet(Mid(x,y,515,686),35);
            Rule(x,y-288,230);T(x,y-223,"Пауза",46,Ink,true,true);
            T(x,y-164,chapter.title+"    ·    "+count+" / "+total,18,Teal,false,true);
            string[] names={"Продолжить","Как играть","Настройки","Начать заново","Выбор уровня","Главное меню"};
            int[] ids={8,25,10,18,9,17};
            for(int i=0;i<6;i++)if(Button(Mid(x,y-95+i*75,364,57),names[i],ids[i],i==0?1:0)){
                switch(i){
                    case 0:Go(Page.Play);break;
                    case 1:Dialog(Page.Guide);break;
                    case 2:Dialog(Page.Options);break;
                    case 3:Dialog(Page.Confirm);break;
                    case 4:Book();break;
                    case 5:Home();break;
                }
            }
        }else if(screen==Page.Confirm){
            Sheet(Mid(x,y,616,318));
            T(x,y-82,"Начать заново?",38,Ink,true,true);
            T(x,y-9,"Текущие находки на этом уровне будут сброшены.",19,Muted);
            if(Button(Mid(x-133,y+80,238,55),"Отмена"))Return();
            if(Button(Mid(x+133,y+80,238,55),"Начать",18,2))NewRun();
        }else if(screen==Page.Guide){
            Sheet(Mid(x,y,760,666),32);T(x,y-262,"Как играть",44,Ink,true,true);
            string[] lines={"Нажмите на любой предмет нужного вида.\nОн окрасится, а счётчик на карточке изменится.",
                "Соберите все предметы одного вида и выберите\nему замену. Остальные счётчики сохранятся.",
                "Тяните мышью, чтобы повернуть остров. Правая\nкнопка сдвигает вид, колесо меняет масштаб.",
                "Выберите карточку и нажмите «Подсказка» или H.\nПодсказки доступны каждые 30 секунд.",
                "Пробел возвращает общий вид. Esc открывает паузу.\nПрогресс сохраняется после каждой находки."};
            if(portable){
                lines[2]="Одним пальцем поворачивайте остров. Двумя\nсдвигайте вид или меняйте масштаб.";
                lines[3]="Коснитесь карточки и нажмите «Подсказка».\nПодсказки доступны каждые 30 секунд.";
                lines[4]="Круговая стрелка вернёт общий вид. Прогресс\nсохраняется после каждой находки.";
            }
            int[] ids={30,9,26,16,18};
            for(int i=0;i<5;i++){
                float cy=y-164+i*86;
                Icon(ids[i],x-294,cy,45,Teal);
                Txt(new Rect(x-244,cy-40,591,80),lines[i],19,Ink,false,false,-1);
            }
            if(Button(Mid(x,y+258,290,59),"Понятно",14,1))Return();
        }else if(screen==Page.Won){
            Sheet(Mid(x,y,590,559),34);
            Rule(x,y-222,330);T(x,y-151,"Уровень пройден!",42,Teal,true,true);
            T(x,y-84,chapter.title,29,Ink,true);
            T(x,y-31,"Найдено "+count+" из "+total+"     ·     Подсказок "+progress.hints,19,Muted,false,true);
            if(unlocked)T(x,y+13,"Открыт новый маршрут!",19,Rust,false,true);
            else if(journal.Wins==IslandCount)T(x,y+13,"Все острова раскрашены!",19,Rust,false,true);
            int next=Next(index);
            if(Button(Mid(x,y+80,382,56),next<0?"Главное меню":"Следующий уровень",24,1)){
                if(next<0)Home();else RequestIsland(next);
            }
            if(Button(Mid(x,y+153,382,56),"Смотреть панораму",22)){Go(Page.Gallery);FocusAll();}
            if(Button(Mid(x,y+225,382,56),"Выбор уровня",9))Book();
        }
    }
    void PaintPage(){
        if(testing||showReport){BenchUI();return;}
        if(fetching!=null){
            Pic(new Rect(0,0,W,H),paper);Grain();
            Sheet(Mid(W/2,H/2,522,374),28);
            Pic(Mid(W/2,H/2-49,350,195),pictures[pendingChapter]);
            T(W/2,H/2+84,chapters[pendingChapter].title,28,Ink,true,true);
            T(W/2,H/2+129,"Открываем остров…",18,Teal,false,true);return;
        }
        var all=new Rect(0,0,W,H);
        if(Cover){
            Quad(all,sky,new Rect(.5f-W/(4*ArtWidth),.5f-H/(1.6875f*ArtWidth),W/(2*ArtWidth),H/(.84375f*ArtWidth)),Color.white);Grain();
            if(screen==Page.Atlas){Atlas();return;}
            if(screen==Page.Home){DrawHome();return;}

        }else{
            // The camera composites the live island underneath this layer.
            if(screen==Page.Choose){DrawTray();DrawChoice();return;}
            if(screen==Page.Play||screen==Page.Gallery){PlayHUD();return;}
        }
        Modal();
    }
}
