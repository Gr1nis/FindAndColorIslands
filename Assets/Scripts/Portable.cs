using UnityEngine;
using System;

public partial class AppleGame{
    bool portable,pinch,blockTap;
    Vector2 pairMid;
    float pairSize;
    int fingerA,fingerB;
    ResourceRequest fetching;
    int pendingChapter;
    Rect Safe=>Application.isMobilePlatform?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
    void ConfigurePortable(){
        portable=Application.isMobilePlatform||(QA&&Array.IndexOf(Environment.GetCommandLineArgs(),"-mobilePreview")>=0);
        island.mobile=portable;
        if(!portable)return;
        Input.multiTouchEnabled=true;
        Input.simulateMouseWithTouches=false;
        Application.targetFrameRate=journal.economy?30:60;
    }
    void RequestIsland(int id){
        if(fetching!=null||!Open(id))return;
        if(QA&&Array.IndexOf(Environment.GetCommandLineArgs(),"-performanceUI")<0){Enter(id);return;}
        pendingChapter=id;
        fetching=Resources.LoadAsync<Mesh>("Islands/"+PaperIsland.Names[id]);
        invalidate=true;
    }
    void CheckLoad(){
        pressed=released=drag=held=false;
        if(!fetching.isDone)return;
        var mesh=fetching.asset;
        fetching=null;invalidate=true;
        if(mesh)Enter(pendingChapter);
        else{Debug.LogError("Island load failed: "+pendingChapter);Book();}
    }
    Vector2 Point(Vector2 raw){
        Rect a=Safe;
        return new Vector2(raw.x-a.xMin,a.yMax-raw.y)/S;
    }
    void TwoFingers(Vector2 center,float separation){
        Manual();
        var v=island.view;
        float h=Mathf.Clamp(v.height*pairSize/separation,1.25f,40f);
        v.focus+=((pairMid.x-W*.5f)*v.Right-(pairMid.y-H*.5f)*v.Up)*(v.height/H);
        v.focus-=((center.x-W*.5f)*v.Right-(center.y-H*.5f)*v.Up)*(h/H);
        v.height=h;SetView(v);
    }
    bool TouchControls(){
        if(!portable||QA)return false;
        int n=Input.touchCount;
        if(n==0){pinch=blockTap=false;held=false;return false;}
        Touch a=Input.GetTouch(0);
        mouse=Point(a.position);
        bool active=!testing&&!showReport&&!benchQueued&&ending<0&&(screen==Page.Play||screen==Page.Gallery);
        if(n>1){
            pressed=released=held=drag=false;sliding=0;blockTap=true;
            var b=Input.GetTouch(1);
            if(!active||(int)a.phase>=(int)TouchPhase.Ended||(int)b.phase>=(int)TouchPhase.Ended){pinch=false;return true;}
            var q=Point(b.position);
            float d=Mathf.Max(18,Vector2.Distance(mouse,q));
            var center=(mouse+q)*.5f;
            if(pinch&&fingerA==a.fingerId&&fingerB==b.fingerId){
                if((pairMid-center).sqrMagnitude>.001f||Mathf.Abs(pairSize-d)>.01f)TwoFingers(center,d);
            }else if(OverUI(mouse)||OverUI(q)){pinch=false;return true;}
            pairMid=center;pairSize=d;fingerA=a.fingerId;fingerB=b.fingerId;pinch=true;
            return true;
        }
        pinch=false;
        if(a.phase==TouchPhase.Began)blockTap=false;
        if(blockTap||a.phase==TouchPhase.Canceled){
            held=pressed=released=drag=false;sliding=0;return true;
        }
        pressed=a.phase==TouchPhase.Began;released=a.phase==TouchPhase.Ended;
        if(pressed){uiStart=mouse;held=active&&!OverUI(mouse);drag=false;press=last=mouse;}
        if(active&&held){
            if((press-mouse).sqrMagnitude>100)drag=true;
            if(drag&&mouse!=last){
                Manual();var v=island.view;var delta=mouse-last;
                v.az-=delta.x*.29f*journal.sensitivity;v.el+=delta.y*.24f*journal.sensitivity;SetView(v);
            }
            last=mouse;
            if(released){
                if(!drag&&screen==Page.Play&&!flying&&!OverUI(mouse))Click(mouse*S);
                held=drag=released=false;
            }
        }
        return true;
    }
    void OnApplicationPause(bool paused){
        if(!paused)return;
        if(testing)cancelBench=true;
        held=drag=pinch=false;
        if(journal!=null)Save();
    }
}
