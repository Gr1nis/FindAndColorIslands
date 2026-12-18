using UnityEngine;
public partial class AppleGame{
    Texture2D[] frames;
    void Ornament(Rect where,float x,float y,float width,float height){
        if(frames==null)frames=new[]{Resources.Load<Texture2D>("OrchardFrame"),Resources.Load<Texture2D>("Brine"),Resources.Load<Texture2D>("LavenderFrame"),Resources.Load<Texture2D>("SnowFrame"),Resources.Load<Texture2D>("TowersFrame"),Resources.Load<Texture2D>("AmberFrame")};
        Quad(where,frames[index],new Rect(x/720,1-(y+height)/588,width/720,height/588),Color.white);
    }
    void Sample(int group,float x,float y,float size){
        if(index==0){Icon(group-1,x,y,size);return;}
        if(index>=2){
            int k=group-1;
            Quad(Mid(x,y,size,size),chapterItems[index],new Rect((k%4+.03f)/4,(3-k/4+.03f)/4,.235f,.235f),Color.white,4);
            return;
        }
        bool a=group<=10;
        int col=a?5:4,n=group-(a?1:11);
        Quad(Mid(x,y,size,size),a?classic:more,new Rect((n%col+.028f)/col,(1-n/col+.028f)/2,.944f/col,.472f),Color.white,3);
    }
    float TrayY=>H-82;
    float HintX=>W/2+432;
    void DrawTray(){
        float x=W/2,y=TrayY;
        Ornament(new Rect(x-360,y-127,720,208),0,0,720,208);
        T(x,y-92,count+" / "+total,25,Teal,false,true);
        for(int i=0;i<4;i++){
            int g=slots[i];float cx=x-205.5f+i*137;
            Rect card=Mid(cx,y,128,105);
            bool done=ticked[i],active=chosen==i&&!done;
            if(done||active||Hot(card)){
                Box(card,active?C(0xffcd6b,.68f):done?C(0x9dbc87,.58f):C(0xfffaf0,.46f),12);
                Border(card,active?Rust:done?Teal:Tan,12,active?2.5f:1.6f);
            }
            Sample(g,cx-7,y-15,69);
            Rect chip=Mid(cx+30,y+11,63,27);
            Box(chip,index==0?C(0x335741):index==2?C(0x594070):index==5?C(0x24594b):index==4?C(0x343867):index==3?C(0x285273):Teal,14);
            Border(chip,Ink,14,1.3f);
            T(cx+30,y+10,tally[g]+"/"+needed[g],S<.9f?18:16,Cream,false,true);
            T(cx,y+36,Names[g],Names[g].Length>11?14:Names[g].Length>9?16:18,Ink,false,true);
            if(done)Icon(14,cx+42,y-30,24,Leaf);
            else if(screen==Page.Play&&Hit(card))SelectSlot(active?-1:i);
        }
    }
    void HintButton(){
        float hx=HintX,y=TrayY;
        Rect hint=Mid(hx,y,134,136);
        bool hot=Ready&&HintSeconds==0&&Hot(hint);
        if(hot&&Hit(hint))Hint();
        int seconds=HintSeconds;
        if(seconds==0&&hot&&journal.motion)y-=3;
        Ornament(Mid(hx,y,162,152),322,208,162,152);
        if(seconds>0){
            T(hx,y-10,"0:"+seconds.ToString("00"),28,Teal,false,true);
            T(hx,y+24,"Подсказка",15,Muted,false,true);
        }else{
            Icon(16,hx,y-10,52,hot?Rust:Ink);
            T(hx,y+24,"Подсказка",15,Ink,false,true);
        }
    }
    void DrawChoice(){
        float x=W/2,y=H/2-34;
        Box(new Rect(0,0,W,H),C(0x132627,.72f));
        T(x,y-283,"Выберите следующий вид",41,Cream,true,true);
        T(x,y-224,Names[slots[vacant]]+"   ·   "+needed[slots[vacant]]+" из "+needed[slots[vacant]]+" найдено",22,Gold,false,true);
        int n=Mathf.Min(options.Count-offset,3);
        for(int i=0;i<n;i++){
            float cx=x+(i-(n-1)*.5f)*338;int g=options[offset+i];
            Rect card=Mid(cx,y,301,365);bool hot=Hot(card);
            float cy=hot&&journal.motion?y-7:y;
            Ornament(Mid(cx,cy,310,380),0,208,310,380);
            if(hot){
                Box(Mid(cx,cy+122,238,49),C(0xffc454,.6f),18);
                Border(Mid(cx,cy+122,238,49),C(0xb87537),18,2);
            }
            Sample(g,cx,cy-45,188);
            T(cx,cy+120,Names[g],Names[g].Length>11?22:27,Ink,true,true);
            T(cx-112,cy-148,needed[g].ToString(),29,Cream,false,true);
            if(Hit(card)){ReplaceType(g);return;}
        }
        if(offset>0&&Round(x-563,y,12,63))offset-=3;
        if(offset+3<options.Count&&Round(x+563,y,24,63))offset+=3;
        if(options.Count>3)T(x,y+218,"Страница "+(offset/3+1)+" из "+((options.Count+2)/3),18,Cream,false,true);
        if(Button(new Rect(30,27,222,55),"К уровням",12))Book();
    }
}
