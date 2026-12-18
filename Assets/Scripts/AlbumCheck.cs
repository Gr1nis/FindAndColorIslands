using System.Collections;
using UnityEngine;
using System.IO;
using System;
public partial class AppleGame{
    // Player-only visual smoke test. Never writes to player progress.
    string qaPath;
    partial void StartTestIfRequested(){
        if(QA){
            qaPath=Environment.GetCommandLineArgs()[Array.IndexOf(Environment.GetCommandLineArgs(),"-albumTest")+1];
            Directory.CreateDirectory(qaPath);
            Application.runInBackground=true;
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-hintTimerOnly")>=0){
                StartCoroutine(HintTimerTest());
                return;
            }
            StartCoroutine(Array.IndexOf(Environment.GetCommandLineArgs(),"-performanceUI")>=0?PerformanceUI():Array.IndexOf(Environment.GetCommandLineArgs(),"-amberOnly")>=0?ChapterSmoke(5):Array.IndexOf(Environment.GetCommandLineArgs(),"-towersOnly")>=0?ChapterSmoke(4):Array.IndexOf(Environment.GetCommandLineArgs(),"-snowOnly")>=0?ChapterSmoke(3):Array.IndexOf(Environment.GetCommandLineArgs(),"-lavenderOnly")>=0?ChapterSmoke(2):testPhase==0?AlbumTest():RestartTest());
        }
    }
    // Existing click and save checks need a ready hint without waiting on every item.
    void MakeHintReadyForTest(){
        hintRemaining=0;
        invalidate=true;
    }
    IEnumerator HintTimerTest(){
        yield return null;
        journal.help=false;
        Enter(5);
        Check(HintSeconds==30,"initial countdown");
        Go(Page.Pause);
        yield return new WaitForSecondsRealtime(1.1f);
        Check(hintRemaining==30,"pause freezes countdown");
        Go(Page.Play);
        for(int i=0;i<2;i++){
            double start=lastHintTick;
            Hint();
            Check(progress.hints==i,"early hotkey blocked");
            yield return null;
            pressed=released=true;uiStart=mouse=new Vector2(HintX,TrayY);
            yield return new WaitForEndOfFrame();
            Check(progress.hints==i,"early tap blocked");
            if(i==0)yield return Snap("Countdown");
            while(HintSeconds>0 && Time.unscaledTimeAsDouble-start<35)yield return null;
            double elapsed=Time.unscaledTimeAsDouble-start;
            Debug.Log("HINT WAIT "+(i+1)+" "+elapsed.ToString("F3"));
            Check(elapsed>=30 && elapsed<31 && HintSeconds==0,"30 second interval");
            if(i==0){
                yield return Snap("Ready");
                yield return Tap(HintX,TrayY,Page.Play);
            }else Hint();
            Check(progress.hints==i+1 && HintSeconds==30,"hint accepted and timer reset");
        }
        yield return new WaitForSecondsRealtime(1.1f);
        Check(HintSeconds<30,"new countdown running");
        Enter(5);
        Check(HintSeconds==30,"re-entry resets timer");
        Debug.Log("HINT TIMER END failures="+checks);
        Application.Quit(checks);
    }
    IEnumerator Snap(string name){
        yield return null;
        yield return new WaitForEndOfFrame();
        var tmp=RenderTexture.GetTemporary(sw,sh,24);
        var cam=Camera.main;
        cam.targetTexture=tmp;cam.Render();cam.targetTexture=null;
        RenderTexture.active=tmp;
        var tx=new Texture2D(sw,sh,TextureFormat.RGB24,false);
        tx.ReadPixels(new Rect(0,0,sw,sh),0,0,false);tx.Apply();
        RenderTexture.active=null;RenderTexture.ReleaseTemporary(tmp);
        File.WriteAllBytes(Path.Combine(qaPath,name+".png"),tx.EncodeToPNG());Destroy(tx);
        Debug.Log("SNAP "+name);
    }
    int checks;
    void Check(bool success,string message){
        if(!success){checks++;Debug.LogError("CHECK FAILED "+message);}
    }
    IEnumerator Tap(float x,float y,Page expected){
        yield return null;
        pressed=released=true;uiStart=mouse=new Vector2(x,y);
        yield return new WaitForEndOfFrame();
        Check(screen==expected && !released,"click "+x+" / "+y+" "+screen+" expected "+expected);
    }
    IEnumerator PerformanceUI(){
        yield return null;
        yield return Snap("Home");
        float x=MenuX,y=H*.49f+17;
        yield return Tap(x,y+159,Page.Options);
        yield return Snap("Settings");
        var save=JsonUtility.ToJson(journal);
        yield return Tap(W/2-119,H/2+285,Page.Options);
        yield return null;
        Check(testing,"running");
        yield return Snap("Run");
        for(int i=0;i<3500&&!showReport;i++)yield return null;
        Check(showReport&&string.IsNullOrEmpty(benchError)&&report.models.Count==IslandCount&&report.results.Count==IslandCount*4,"report");
        Check(save==JsonUtility.ToJson(journal)&&Application.targetFrameRate==oldCap,"restore");
        foreach(var m in report.models)Check(m.expectedID==m.hitID,"pick "+m.island);
        yield return Snap("Report");
        yield return Tap(W/2+298,H/2+298,Page.Options);
        yield return Tap(W/2+171,H/2+285,Page.Home);
        yield return Tap(x,y+84,Page.Atlas);
        yield return Tap(W/2-407,H/2+352,Page.Atlas);
        for(int i=0;i<450&&screen==Page.Atlas;i++)yield return null;
        Check(index==3&&screen==Page.Play,"stream");
        yield return Snap("Loaded");
        if(screen==Page.Play){
            var v=island.view;
            pairMid=new Vector2(W*.5f,H*.5f);pairSize=100;
            TwoFingers(pairMid+new Vector2(30,0),200);
            Check(Mathf.Abs(island.view.height-v.height*.5f)<.01f&&island.view.focus!=v.focus,"pinch and pan");
            yield return Tap(59,56,Page.Pause);
            yield return Tap(W/2,H/2+55,Page.Options);
            var heldView=island.view;
            yield return Tap(W/2-119,H/2+285,Page.Options);
            yield return null;
            yield return Tap(W/2+304,H-93,Page.Options);
            yield return null;yield return null;
            Check(showReport&&!testing&&island.view.focus==heldView.focus&&island.view.height==heldView.height,"abort");
        }
        Debug.Log("PERFORMANCE UI END hits="+report.results.Count+" failures="+checks);
        Application.Quit(checks);
    }
    IEnumerator ChapterSmoke(int requested){
        yield return null;
        journal.motion=false;journal.help=false;
        Book();yield return Snap("Atlas");
        yield return Tap(W/2+(requested%3-1)*407,H/2-9+361*(requested/3),Page.Play);
        Check(index==requested&&total==100&&Names.Length==17&&PaperIsland.Names.Length==IslandCount,"island data");
        yield return Snap(PaperIsland.Names[requested]);
        MakeHintReadyForTest();
        Hint();yield return null;yield return new WaitForEndOfFrame();
        Click(island.Pixel(indicated.Hotspot));Check(count==1,"click");
        uiStart=mouse=new Vector2(W/2,H/2-34);
        released=true;
        FillKind(slots[0],needed[slots[0]]);
        Check(screen==Page.Choose&&options.Count==12&&!released,"choice requires fresh input");
        yield return Snap("Choose");
        int group=options[0];
        yield return Tap(W/2-338,H/2-34,Page.Play);
        Check(slots[0]==group,"replacement");
        for(int k=0;k<16&&count<total;k++){
            if(screen==Page.Choose)ReplaceType(options[0]);
            foreach(int g in slots)if(tally[g]<needed[g]){FillKind(g,needed[g]);break;}
        }
        Check(progress.complete&&count==100,"complete");
        yield return new WaitForSecondsRealtime(.86f);
        Check(screen==Page.Won,"victory");
        yield return Tap(W/2,H/2+153,Page.Gallery);
        yield return Snap("Gallery");
        Book();yield return Snap("Finished");
        Debug.Log(PaperIsland.Names[requested].ToUpperInvariant()+" END hits="+count+" failures="+checks);
        Application.Quit(checks);
    }
    IEnumerator AlbumTest(){
        yield return null;yield return null;
        yield return Snap("Home");
        float x=MenuX,y=H*.49f+17;
        yield return Tap(x,y+84,Page.Atlas);
        yield return Snap("Atlas");
        Check(Open(2)&&Open(3)&&Open(4)&&Open(5)&&Open(0)&&Open(1),"starting unlocks");
        yield return Tap(110,55,Page.Home);
        yield return Tap(x,y+159,Page.Options);yield return Snap("Settings");
        yield return Tap(W/2,H/2+75,Page.Options);
        Check(!journal.quality,"toggle quality");
        yield return Tap(W/2,H/2+75,Page.Options);
        yield return Tap(W/2+171,H/2+285,Page.Home);
        yield return Tap(x,y,Page.Play);
        yield return new WaitForSecondsRealtime(.41f);
        yield return Snap("Play");
        yield return Tap(59,56,Page.Pause);yield return Snap("Pause");
        yield return Tap(W/2,H/2-20,Page.Guide);yield return Snap("Guide");
        yield return Tap(W/2,H/2+258,Page.Pause);
        yield return Tap(W/2,H/2-95,Page.Play);
        yield return Tap(W/2-206,TrayY,Page.Play);
        Check(chosen==0,"select a card");
        MakeHintReadyForTest();
        yield return Tap(HintX,TrayY,Page.Play);
        yield return new WaitForSecondsRealtime(.95f);
        Check(highlight>0 && !flying,"animated hint");
        yield return Snap("Hint");
        int firstId=indicated.id;
        var point=island.Pixel(indicated.Hotspot);
        Click(point); Click(point);
        Check(count==1&&found[firstId],"no repeats");
        yield return new WaitForSecondsRealtime(.76f);
        yield return Snap("Found");
        yield return Tap(59,56,Page.Pause);
        yield return Tap(W/2,H/2+130,Page.Confirm);
        yield return Tap(W/2+133,H/2+80,Page.Play);
        Check(count==0 && !found[firstId],"reset");
        journal=new Journal(chapters.Length);

        journal.motion=false;
        int steps=0;
        for(int level=0;level<IslandCount;level++){
            Enter(level);
            Check(total==(level==0?64:100),"target count");
            yield return Snap("Island"+level);
            int swaps=0;
            while(count<total && steps<64+100*(IslandCount-1)){
                if(screen==Page.Choose){
                    if(swaps==0){
                        yield return Snap("Choice"+level);
                        Home();journal=JsonUtility.FromJson<Journal>(JsonUtility.ToJson(journal));Enter(level);
                        Check(screen==Page.Choose,"restore choice");
                        yield return Tap(W/2+563,H/2-34,Page.Choose);
                        Check(offset==3,"pagination");
                        yield return Tap(W/2-(Mathf.Min(options.Count-3,3)-1)*169,H/2-34,Page.Play);
                    }else ReplaceType(options[options.Count-1]);
                    swaps++;
                    continue;
                }
                int before=count;
                MakeHintReadyForTest();
                Hint();yield return null;yield return new WaitForEndOfFrame();
                int expected=indicated.id;
                var pt=island.Pixel(indicated.Hotspot);
                Click(pt);Click(pt);steps++;
                Check(count==before+1&&found[expected],"hit "+expected);
                if(count==before)break;
                if(count==4){FocusAll(true);yield return Snap("Progress"+level);}
            }
            Check(swaps==Names.Length-5 && count==total && progress.complete,"island "+level);
            yield return new WaitForSecondsRealtime(.9f);
            Check(screen==Page.Won,"victory");
            yield return Tap(W/2,H/2+153,Page.Gallery);
            yield return Snap("Gallery"+level);
            Book();yield return Snap("Book"+level);
        }
        Debug.Log("ISLES END clicks="+steps+" wins="+journal.Wins+" failures="+checks);
        Application.Quit(checks);
    }
}
