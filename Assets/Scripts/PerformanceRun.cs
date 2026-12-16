using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;
using View=PaperIsland.View;
using Timer=System.Diagnostics.Stopwatch;

public partial class AppleGame {
    const int Warm=18, Frames=120;
    static readonly string[] tasks={"Обзор","Вращение","Приближение","Акварель"};
    [Serializable] class Measurement {
        public string island,scenario;
        public int level,frames,redraws,uiDraws,gcCollections,over16ms,over33ms;
        public double fps,p50ms,p95ms,p99ms,maxMs,gpuAvgMs,threadBytesPerFrame,unityMB,managedMB;
        public double[] frameMs;
    }
    [Serializable] class ModelSample {
        public string island;
        public int vertices,triangles,rtWidth,rtHeight,expectedID,hitID;
        public double switchMs,firstFrameMs,pickMs,meshMB,renderBuffersMB;
    }
    [Serializable] class BenchReport {
        public string protocol="Islands.1",utc,build,version,engine,device,os,cpu,gpu,driver,backend,profile;
        public int width,height,logicalCores,systemMB,graphicsMB,warmupFrames=Warm,framesPerScenario=Frames,frameCap;
        public bool smooth,mobile,portablePreview;
        public string graphicsStatus,selectedMode;
        public double refreshHz,initialUnityMB,peakUnityMB,seconds;
        public List<Measurement> results=new List<Measurement>();
        public List<ModelSample> models=new List<ModelSample>();
    }
    BenchReport report;
    bool testing,showReport,autoBench,benchQueued,cancelBench;
    string benchPath,benchText,benchError,benchStatus,benchCaption;
    int stage,sample,oldCap,oldVSync,collections,startDraw,startUI,canvasDraws;
    int gpuFrames;
    double startTime,tick,allocated,gpuSum;
    View savedView,overview,closeUp;
    float oldWave,oldSun;
    Vector3 oldSource;
    readonly float[] savedColors=new float[101];
    readonly FrameTiming[] timing=new FrameTiming[1];
    Measurement row;
    ModelSample model;
    Clue probeTarget;
    static double Now=>Timer.GetTimestamp()/(double)Timer.Frequency;
    static double MB(long v)=>Math.Round(v/1048576d,2);
    static double R(double x)=>Math.Round(x,3);
    static double Memory()=>MB(Profiler.GetTotalAllocatedMemoryLong());
    void InitBench(){
        autoBench=Array.IndexOf(Environment.GetCommandLineArgs(),"-islandBench")>=0;
        if(autoBench){Application.runInBackground=true;benchQueued=true;}
    }
    void BeginBench(){
        benchQueued=false;cancelBench=false;showReport=false;benchError=benchPath=benchStatus=benchText="";
        savedView=island.view;oldWave=island.wave;oldSun=island.sunset;oldSource=island.source;
        Array.Copy(island.filled,savedColors,101);
        oldCap=Application.targetFrameRate;oldVSync=QualitySettings.vSyncCount;
        testing=true;
        held=drag=pressed=released=false;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=Application.isMobilePlatform?oldCap:-1;
        startTime=Now;
        report=new BenchReport{
            utc=DateTime.UtcNow.ToString("o"),build=Application.buildGUID,version=Application.version,engine=Application.unityVersion,
            device=SystemInfo.deviceModel,os=SystemInfo.operatingSystem,cpu=SystemInfo.processorType,logicalCores=SystemInfo.processorCount,
            gpu=SystemInfo.graphicsDeviceName,driver=SystemInfo.graphicsDeviceVersion,backend=SystemInfo.graphicsDeviceType.ToString(),
            graphicsMB=SystemInfo.graphicsMemorySize,systemMB=SystemInfo.systemMemorySize,
            width=sw,height=sh,refreshHz=R(Screen.currentResolution.refreshRateRatio.value),smooth=journal.quality,
            mobile=Application.isMobilePlatform,portablePreview=portable&&!Application.isMobilePlatform,
            selectedMode=oldCap+" FPS",frameCap=Application.targetFrameRate,initialUnityMB=Memory(),profile="streamed-hud"
        };
        stage=0;sample=-Warm;
        StartStage();
    }
    void StartStage(){
        int id=stage/4,task=stage%4;
        if(task==0){
            double t=Now;
            island.Show(id);
            var mesh=island.town.GetComponent<MeshFilter>().sharedMesh;
            model=new ModelSample{island=chapters[id].title,switchMs=R(1000*(Now-t)),vertices=mesh.vertexCount,
                triangles=(int)mesh.GetIndexCount(0)/3,meshMB=MB(Profiler.GetRuntimeMemorySizeLong(mesh))};
            report.models.Add(model);
            Array.Clear(island.filled,0,101);island.wave=-5;island.sunset=0;
            overview=WideFor(id,false);
            probeTarget=books[id][0];closeUp=HintView(probeTarget);
            island.source=probeTarget.Hotspot;
        }
        row=new Measurement{island=model.island,level=id+1,scenario=tasks[task],frames=Frames,frameMs=new double[Frames]};
        benchCaption=model.island+"    /    "+tasks[task];
        sample=-Warm;gpuFrames=0;gpuSum=0;
        island.view=overview;island.dirty=true;
    }
    void BenchTick(){
        if(benchQueued){BeginBench();}
        else {
            double now=Now;
            if(cancelBench||sw!=report.width||sh!=report.height||Input.GetKeyDown(KeyCode.Escape)){
                FinishBench("Замер прерван");return;
            }
            if(sample==-Warm&&stage%4==0){
                model.firstFrameMs=R((now-tick)*1000+model.switchMs);
                model.rtWidth=island.Image.width;model.rtHeight=island.Image.height;
                model.renderBuffersMB=MB((long)model.rtWidth*model.rtHeight*20+(long)sw*sh*4);
            }
            if(sample>=0){
                row.frameMs[sample]=R(1000*(now-tick));
                if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].gpuFrameTime>0&&timing[0].gpuFrameTime<60000){
                    gpuSum+=timing[0].gpuFrameTime;gpuFrames++;
                }
            }
            if(++sample==Frames){
                CompleteStage();
                if(++stage==IslandCount*4){FinishBench(null);return;}
                StartStage();
            }
        }
        if(sample==0){
            collections=GC.CollectionCount(0);startDraw=island.redraws;startUI=canvasDraws;
            allocated=GC.GetAllocatedBytesForCurrentThread();
        }
        float f=Mathf.Clamp01((sample+1f)/Frames);
        var v=overview;
        switch(stage%4){
            case 1:v.az+=360*f;v.el+=16*Mathf.Sin(6.283185f*f);break;
            case 2:v=View.Interpolate(overview,closeUp,Mathf.SmoothStep(0,1,f));break;
            case 3:island.wave=Mathf.Lerp(-3,34,f);break;
        }
        if(stage%4!=0){island.view=v;island.dirty=true;}
        FrameTimingManager.CaptureFrameTimings();
        tick=Now;
    }
    void CompleteStage(){
        row.threadBytesPerFrame=R((GC.GetAllocatedBytesForCurrentThread()-allocated)/Frames);
        row.gcCollections=GC.CollectionCount(0)-collections;
        row.redraws=island.redraws-startDraw;row.uiDraws=canvasDraws-startUI;
        row.unityMB=Memory();row.managedMB=MB(GC.GetTotalMemory(false));report.peakUnityMB=Math.Max(report.peakUnityMB,row.unityMB);
        row.gpuAvgMs=gpuFrames==0?-1:R(gpuSum/gpuFrames);
        double total=0;
        foreach(double d in row.frameMs){total+=d;if(d>1000/60d)row.over16ms++;if(d>1000/30d)row.over33ms++;}
        var p=(double[])row.frameMs.Clone();Array.Sort(p);
        row.fps=R(1000*Frames/Math.Max(.001,total));row.p50ms=p[Frames/2-1];row.p95ms=p[(int)Math.Ceiling(.95*Frames)-1];
        row.p99ms=p[(int)Math.Ceiling(.99*Frames)-1];row.maxMs=p[Frames-1];
        report.results.Add(row);
        if(stage%4==2){
            var point=island.Pixel(probeTarget.Hotspot);
            double t=Now;model.expectedID=probeTarget.id;model.hitID=island.Pick(point);
            model.pickMs=R((Now-t)*1000);
        }
    }
    void FinishBench(string error){
        testing=false;benchQueued=false;showReport=true;
        Application.targetFrameRate=oldCap;QualitySettings.vSyncCount=oldVSync;
        island.view=savedView;island.wave=oldWave;island.sunset=oldSun;island.source=oldSource;
        Array.Copy(savedColors,island.filled,101);island.dirty=true;
        pressed=released=false;
        try{
            if(error==null){
                report.graphicsStatus=report.results.Exists(r=>r.gpuAvgMs>=0)?"timings":"unavailable";
                report.seconds=R(Now-startTime);WriteReport();
            }
        }catch(Exception e){Debug.LogException(e);error="Не удалось сохранить отчёт";}
        benchError=error??"";
        if(autoBench){Debug.Log("BENCH END "+benchPath+" "+error);Application.Quit(error==null?0:1);}
        if(!Cover)island.Show(index);else island.Free();
    }
    void WriteReport(){
        var b=new StringBuilder("Find & Color Islands   /   "+report.utc+"\n");
        b.AppendLine(report.device+"   "+report.os+"   Unity "+report.engine+"   "+report.build);
        b.AppendLine(report.cpu+"   "+report.logicalCores+" потоков   RAM "+report.systemMB+" МБ");
        b.AppendLine(report.gpu+"   "+report.graphicsMB+" МБ   "+report.driver);
        b.AppendLine(sw+" × "+sh+"   "+report.refreshHz+" Гц   "+report.profile+"   Сглаживание "+report.smooth+"   "+(report.frameCap<0?"Без ограничения FPS":"Лимит FPS "+report.frameCap)+(report.portablePreview?"   Мобильный профиль на ПК":""));
        b.AppendLine("Прогрев "+Warm+" кадров, выборка "+Frames+". Память Unity в МиБ. GPU −1 означает отсутствие данных.");
        b.AppendLine("Уровень / Сценарий | FPS | P50 / P95 / P99 / max, мс | GPU мс | >16,67 / >33,33 мс | МиБ | байт на кадр | GC | сцена / интерфейс");
        foreach(var m in report.models){
            b.AppendLine(m.island+"   "+m.triangles+" треуг.   "+m.vertices+" вершин   "+m.meshMB+" МиБ   "+m.rtWidth+" × "+m.rtHeight+"   буферы ≈ "+m.renderBuffersMB+" МиБ");
            b.AppendLine("Переключение "+m.switchMs+" мс   первый кадр "+m.firstFrameMs+" мс   выбор "+m.pickMs+" мс   ID "+m.hitID+" / "+m.expectedID);
            foreach(var r in report.results)if(r.island==m.island)b.AppendLine(r.scenario+" | "+r.fps+" | "+r.p50ms+" / "+r.p95ms+" / "+r.p99ms+" / "+r.maxMs+" | "+r.gpuAvgMs+" | "+r.over16ms+" / "+r.over33ms+" | "+r.unityMB+" | "+r.threadBytesPerFrame+" | "+r.gcCollections+" | "+r.redraws+" / "+r.uiDraws);
        }
        b.AppendLine("Память на старте "+report.initialUnityMB+" МиБ   максимум по этапам "+report.peakUnityMB+" МиБ   время "+report.seconds+" с");
        benchText=b.ToString();
        string dir=Path.Combine(Application.persistentDataPath,"Reports");
        Directory.CreateDirectory(dir);
        benchPath=Path.Combine(dir,"Islands-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        File.WriteAllText(benchPath+".json",JsonUtility.ToJson(report,true),Encoding.UTF8);
        File.WriteAllText(benchPath+".txt",benchText,Encoding.UTF8);
        Debug.Log("REPORT "+benchPath);
    }
    void OpenReports(){
        string folder=Path.GetDirectoryName(benchPath);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        System.Diagnostics.Process.Start("explorer.exe","\""+folder+"\"");
#else
        Application.OpenURL(new Uri(folder+Path.DirectorySeparatorChar).AbsoluteUri);
#endif
    }
    void BenchUI(){
        float x=W/2,y=H/2;
        if(testing){

            Sheet(Mid(x,H-93,888,126),24);
            T(x-104,H-111,benchCaption,24,Ink,true,true);
            Box(Mid(x-100,H-73,570,11),Sand,6);
            Box(new Rect(x-385,H-78,570*(stage+1)/(IslandCount*4f),11),Teal,6);
            if(Button(Mid(x+304,H-93,192,60),"Остановить", -1,2))cancelBench=true;
            return;
        }
        Pic(new Rect(0,0,W,H),paper);Grain();
        Sheet(Mid(x,y,1040,798),36);
        T(x,y-327,"Тест производительности",46,Ink,true,true);
        if(string.IsNullOrEmpty(benchError)){
            T(x,y-263,report.gpu+"    ·    "+report.width+" × "+report.height+"    ·    "+report.seconds+" c",21,Teal,false,true);
            string[] heads={"Остров","Вращение","Зум","Акварель","P95","Unity","Выбор"};
            int[] cols={-340,-122,0,126,235,336,430};
            for(int j=0;j<heads.Length;j++)T(x+cols[j],y-181,heads[j],19,Muted,false,true);
            for(int i=0;i<report.models.Count;i++){
                var m=report.models[i];float h=y-130+i*46;
                Box(Mid(x,h,951,43),i%2==0?C(0xe9ead9):Cream,10);
                T(x+cols[0],h,m.island,21,Ink,true,true);
                double slow=0;
                for(int j=1;j<=3;j++){
                    var r=report.results[i*4+j];slow=Math.Max(slow,r.p95ms);
                    T(x+cols[j],h,r.fps.ToString("0"),22,Ink,false,true);
                }
                T(x+cols[4],h,slow.ToString("0.0"),21,slow>33.34?Rust:Teal,false,true);
                T(x+cols[5],h,report.results[i*4+1].unityMB.ToString("0"),20,Ink,false,true);
                T(x+cols[6],h,m.hitID==m.expectedID?"OK":"Сбой",18,m.hitID==m.expectedID?Leaf:Rust,false,true);
            }
            T(x,y+143,"Средний FPS по сценарию    ·    Худший P95 в мс    ·    Память Unity в МиБ",19,Muted);
            T(x,y+202,"Отчёт сохранён в Reports    /    "+Path.GetFileName(benchPath),18,Teal,false,true);
            if(Button(Mid(x-298,y+298,282,63),"Копировать отчёт",-1,0,19)){
                GUIUtility.systemCopyBuffer=benchText;benchStatus="Скопировано";
            }
            if(!portable){
                if(Button(Mid(x,y+298,270,63),"Папка отчётов", -1,0,19))OpenReports();
            }else if(Button(Mid(x,y+298,270,63),"Копировать JSON",-1,0,19)){
                GUIUtility.systemCopyBuffer=JsonUtility.ToJson(report);benchStatus="JSON скопирован";
            }
            T(x,y+246,benchStatus,16,Teal);
        }else T(x,y,benchError,24,Rust,false,true);
        if(Button(Mid(x+298,y+298,266,63),"Готово",14,1))showReport=false;
    }
}
