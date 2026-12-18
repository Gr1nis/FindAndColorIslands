using UnityEngine;
using System;
using System.Collections;
using System.IO;

public partial class AppleGame{
    // Tests have their own PlayerPrefs namespace. Never load a player's data for QA.
    int testPhase,virtualWidth,virtualHeight;
    int OutputWidth=>virtualWidth==0?Mathf.Max(1,Mathf.RoundToInt(Safe.width)):virtualWidth;
    int OutputHeight=>virtualHeight==0?Mathf.Max(1,Mathf.RoundToInt(Safe.height)):virtualHeight;
    void ConfigureTestRun(){
        if(!QA)return;
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-restartTest");
        if(at>=0 && at+1<args.Length && int.TryParse(args[at+1],out int p)&&p>=1&&p<=3){
            testPhase=p;
            Journal.StorageKey="FindColor.QA.Restart.v2";
        }
    }
    void FillKind(int kind,int limit){
        foreach(var c in clues){
            if(limit==0)return;
            if(c.group!=kind||found[c.id])continue;
            Take(c.id,Vector2.zero);limit--;
        }
    }
    IEnumerator Layout(int width,int height,int level){
        virtualWidth=width;virtualHeight=height;Resize();
        string key=width+"x"+height+"_";
        Home();yield return Snap(key+"Home");
        Enter(level);journal.help=false;journal.motion=false;
        FocusAll(true);
        yield return Snap(key+"Play");
        Check(sw==width&&sh==height&&canvas.width==width&&canvas.height==height,"layout size "+key);
        Check(HintX+81<W && TrayY+80<H && W/2-605>0 && H/2-340>0,"layout safe "+key);
        FillKind(slots[0],needed[slots[0]]);
        Check(screen==Page.Choose,"choose "+key);
        yield return Snap(key+"Choice");
        int group=options[0];
        yield return Tap(W/2-338,H/2-34,Page.Play);
        Check(slots[0]==group,"choice tap "+key);
        MakeHintReadyForTest();
        yield return Tap(HintX,TrayY,Page.Play);
        Check(highlight>0 && indicated.group==group,"hint hit "+key);
        Debug.Log("LAYOUT "+key+" scale "+S+" checks "+checks);
    }
    IEnumerator RestartTest(){
        yield return null;
        yield return null;
        Debug.Log("RESTART phase "+testPhase+" process "+System.Diagnostics.Process.GetCurrentProcess().Id+" player "+Screen.width+"x"+Screen.height);
        if(testPhase==1){
            journal.motion=false;journal.music=.23f;journal.help=false;
            Enter(0);FillKind(1,2);FillKind(2,1);MakeHintReadyForTest();Hint();
            Enter(1);FillKind(11,3);FillKind(15,1);FillKind(2,3);
            Check(screen==Page.Choose&&count==7,"before restart");
            yield return Snap("BeforeExit");
        }else if(testPhase==2){
            Check(journal.last==1&&!journal.motion&&Mathf.Approximately(journal.music,.23f),"settings");
            yield return Tap(MenuX,H*.49f+17,Page.Choose);
            Check(index==1&&count==7&&vacant==1&&tally[11]==3&&tally[15]==1,"open choice restored");
            yield return Snap("AfterRestart");
            yield return Tap(W/2+563,H/2-34,Page.Choose);
            int next=options[3];
            yield return Tap(W/2-338,H/2-34,Page.Play);
            Check(next==6&&slots[1]==6,"replacement persisted");
            FillKind(1,1);
            Enter(0);
            Check(count==3&&progress.hints==1&&tally[1]==2&&tally[2]==1,"original island data");
            Enter(1);yield return Snap("Chosen");
        }else{
            yield return Tap(MenuX,H*.49f+17,Page.Play);
            Check(count==8&&slots[1]==6&&tally[1]==1&&tally[11]==3&&tally[2]==3&&tally[15]==1,"picked type after second restart");
            foreach(int id in progress.ids)Check(found[id]&&island.filled[id]==1,"color restored");
            yield return Snap("AfterSecondRestart");
            Debug.Log("PERSISTENCE completed: two islands and two restarts, errors "+checks);
            testPhase=0;
            PlayerPrefs.DeleteKey(Journal.StorageKey);PlayerPrefs.Save();
            int[] sizes={800,600,1280,720,1440,900,1920,1080,2560,1080,3440,1440,3840,1080};
            for(int i=0;i<sizes.Length;i+=2){
                journal=new Journal(chapters.Length);
                yield return Layout(sizes[i],sizes[i+1],(i/2)%2);
            }
        }
        Debug.Log("RESTART END errors="+checks);
        Application.Quit(checks);
    }
}
