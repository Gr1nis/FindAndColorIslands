using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.IO;

public static class BuildAlbum
{
    const string ScenePath="Assets/Islands.unity";
    [InitializeOnLoadMethod]
    static void Welcome(){
        if(Application.isBatchMode || SessionState.GetBool("Orchard.Opened",false))return;
        SessionState.SetBool("Orchard.Opened",true);
        EditorApplication.delayCall+=()=>{
            var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(!EditorApplication.isPlayingOrWillChangePlaymode && string.IsNullOrEmpty(active.path) && !active.isDirty && File.Exists(ScenePath)){
                EditorSceneManager.OpenScene(ScenePath);
                var view=SceneView.lastActiveSceneView;
                if(view!=null)view.LookAt(new Vector3(0,1.4f,0),Quaternion.Euler(34.55f,-45,0),16,true);
            }
        };
    }
    static string Art(string name) => "Assets/Resources/"+name+".png";

    static void PrepareArt(){
        foreach(var name in new[]{"folio","sky","page0","page1","page2","page3","page4","page5","Classics","Discoveries","Finished0","Finished1","Finished2","Finished3","Finished4","Finished5","AmberItems","AmberFrame","TowersItems","TowersFrame","SnowItems","SnowFrame","LavenderItems","LavenderFrame","Logo","Front","FrontSpan","Brine","OrchardFrame"}){
            var ti=(TextureImporter)AssetImporter.GetAtPath(Art(name));
            ti.alphaIsTransparency=name=="folio"||name=="Logo"||name=="OrchardFrame"||name=="Brine"||name=="LavenderFrame"||name=="SnowFrame"||name=="TowersFrame"||name=="AmberFrame";ti.npotScale=TextureImporterNPOTScale.None;
            ti.mipmapEnabled=name!="sky";ti.wrapMode=TextureWrapMode.Clamp;ti.maxTextureSize=name.StartsWith("Finished")?1024:name=="FrontSpan"?4096:2048;
            ti.textureCompression=TextureImporterCompression.Uncompressed;
            ti.filterMode=FilterMode.Trilinear;ti.SaveAndReimport();
        }
    }
    const string MeshFolder="Assets/Resources/Islands/";
    public static void PrepareStreaming(){
        var scene=EditorSceneManager.OpenScene(ScenePath);
        if(!AssetDatabase.IsValidFolder("Assets/Resources/Islands"))AssetDatabase.CreateFolder("Assets/Resources","Islands");
        foreach(string name in PaperIsland.Names){
            string file=name+".square";
            if(File.Exists("Assets/"+file)){
                var error=AssetDatabase.MoveAsset("Assets/"+file,MeshFolder+file);
                if(!string.IsNullOrEmpty(error))throw new System.Exception(error);
            }
            if(!AssetDatabase.LoadAssetAtPath<Mesh>(MeshFolder+file))throw new System.Exception(file);
        }
        var viewer=Object.FindFirstObjectByType<PaperIsland>();
        viewer.town.GetComponent<MeshFilter>().sharedMesh=null;
        EditorUtility.SetDirty(viewer);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Scene");
        AssetDatabase.SaveAssets();
        Build();
    }
    static Mesh LavenderMesh(){
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshFolder+"Lavender.square");
        if(!mesh||mesh.vertexCount!=870140)throw new System.Exception("Lavender import");
        return mesh;
    }
    public static void RefreshBuild(){PrepareArt();Build();}
    static Mesh SnowMesh(){
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshFolder+"Snow.square");
        if(!mesh||mesh.vertexCount!=876657||mesh.GetIndexCount(0)!=1448184*3)throw new System.Exception("Snow import");
        return mesh;
    }
    static void TowersMesh(){
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshFolder+"Towers.square");
        if(!mesh||mesh.vertexCount!=602931||mesh.GetIndexCount(0)!=719906*3)throw new System.Exception("Towers import");
    }
    static void AmberMesh(){
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshFolder+"Amber.square");
        if(!mesh||mesh.vertexCount!=687745||mesh.GetIndexCount(0)!=859144*3)throw new System.Exception("Amber import");
    }
    public static void AddLavender()=>AddTowers();
    public static void AddSnow()=>AddTowers();
    public static void AddTowers(){
        PrepareArt();
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var game=Object.FindFirstObjectByType<AppleGame>();
        SnowMesh();LavenderMesh();TowersMesh();AmberMesh();
        game.chapters[5]=new Chapter("Янтарный лес","Amber",0,26.5f);
        game.chapters[4]=new Chapter("Башни заката","Towers",0,26.5f);
        game.chapters[3]=new Chapter("Снежный перевал","Snow",0,26.5f);
        game.chapters[2]=new Chapter("Лавандовые холмы","Lavender",0,24f);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Saving Islands failed");
        AssetDatabase.SaveAssets();
        Build();
    }
    [MenuItem("Find and Color/Recreate the starter scene")]
    public static void Prepare(){
        PrepareArt();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Find & Color Islands • Игра");
        var game=root.AddComponent<AppleGame>();
        var main=new GameObject("Paper • Main Camera").AddComponent<Camera>();
        main.gameObject.tag="MainCamera";main.clearFlags=CameraClearFlags.SolidColor;
        main.backgroundColor=new Color(.97f,.945f,.88f);main.cullingMask=0;
        main.gameObject.AddComponent<AudioListener>();
        var town=new GameObject("Остров • активная диорама");
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshFolder+"OldTown.square");
        if(!mesh||mesh.vertexCount!=858174)throw new System.Exception("Missing island mesh");
        Debug.Log("ISLAND "+mesh.vertexCount+" bounds "+mesh.bounds+" tris "+mesh.GetIndexCount(0)/3);
        town.AddComponent<MeshFilter>();
        var renderer=town.AddComponent<MeshRenderer>();
        const string matPath="Assets/InkAndWatercolor.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if(!mat){
            mat=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Pigment.shader"));
            AssetDatabase.CreateAsset(mat,matPath);
        }
        renderer.sharedMaterial=mat;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        var viewer=root.AddComponent<PaperIsland>();
        viewer.town=renderer;
        var harbor=AssetDatabase.LoadAssetAtPath<Mesh>(MeshFolder+"Harbor.square");
        if(!harbor||harbor.vertexCount!=917102)throw new System.Exception("Harbor import");
        LavenderMesh();SnowMesh();TowersMesh();AmberMesh();
        viewer.eye=new GameObject("Orbit • Pigment & IDs").AddComponent<Camera>();
        viewer.eye.enabled=false;viewer.eye.orthographic=true;
        viewer.eye.transform.position=new Vector3(24,22,-24);viewer.eye.transform.LookAt(new Vector3(0,1.46f,0));
        viewer.eye.orthographicSize=13;
        game.island=viewer;
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.companyName="Paper Atlas";
        PlayerSettings.productName="Find & Color Islands";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.paperatlas.findandcolor");
        PlayerSettings.bundleVersion="1.0.0";
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=false;
        PlayerSettings.colorSpace=ColorSpace.Gamma;
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CompassIcon.png");
        if(icon!=null)PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Application);
        AssetDatabase.SaveAssets();
    }
    public static void Run(){
        Prepare();
        Build();
    }
    [MenuItem("Find and Color/Build Windows x64")]
    public static void Build(){
        var path=Path.GetFullPath("Build/Windows/FindAndColor.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{ScenePath},locationPathName=path,target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.CompressWithLz4HC
        });
        if(b.summary.result!=BuildResult.Succeeded)throw new System.Exception(b.summary.result.ToString());
        Debug.Log("PLAYER READY "+path);
    }
}

