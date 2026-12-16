using UnityEngine;

// A camera with two render targets preserves exact per-fragment IDs, including
// small objects and thin silhouettes. Only the affected frames are re-rendered.
public class PaperIsland : MonoBehaviour
{
    public Camera eye;
    public int redraws;
    public MeshRenderer town;
    public static readonly string[] Names={"OldTown","Harbor","Lavender","Snow","Towers","Amber"};
    MeshFilter filter;
    Mesh activeMesh;
    int activeID=-1;
    public void Show(int id){
        if(!filter)filter=town.GetComponent<MeshFilter>();
        if(activeID==id&&activeMesh){dirty=true;return;}
        Unload();
        var mesh=Resources.Load<Mesh>("Islands/"+Names[id]);
        if(!mesh)throw new System.Exception("Missing island "+Names[id]);
        if(!Application.isEditor&&mesh.isReadable)mesh.UploadMeshData(true);
        activeMesh=mesh;activeID=id;filter.sharedMesh=mesh;dirty=true;
    }
    void Unload(){
        if(filter)filter.sharedMesh=null;
        if(activeMesh&&!Application.isEditor)Resources.UnloadAsset(activeMesh);
        activeMesh=null;activeID=-1;
    }
    public void Free(){
        Unload();Release();
        paint=guide=artwork=null;layers=null;dirty=true;
    }
    public struct View {
        public float az,el,height;
        public Vector3 focus;
        public View(float a,float e,Vector3 c,float h){az=a;el=e;focus=c;height=h;}
        public Quaternion Rotation => Quaternion.Euler(el,-az,0);
        public Vector3 Right => Rotation*Vector3.right;
        public Vector3 Up => Rotation*Vector3.up;
        public static View Interpolate(View a,View b,float t) => new View(
            Mathf.LerpAngle(a.az,b.az,t),Mathf.Lerp(a.el,b.el,t),Vector3.Lerp(a.focus,b.focus,t),
            a.height*Mathf.Pow(b.height/a.height,t));
    }
    public View view;
    public float[] filled=new float[101];
    public float wave=-5,sunset;
    public Vector3 source;
    public bool dirty=true,quality=true,mobile;
    RenderTexture paint,guide,artwork;
    Material pigment,pen;
    Texture2D probe;
    RenderBuffer[] layers;
    int width,height;
    Rect page;
    public float UnitsPerPixel => view.height/page.height;
    public Texture Image => artwork;
    public void Init(){
        pigment=town.material;
        pigment.SetFloat("_Playing",1);
        pen=new Material(Resources.Load<Shader>("Etching"));
        probe=new Texture2D(33,33,TextureFormat.RGBA32,false,true);
        eye.enabled=false;
        eye.orthographic=true;
        eye.clearFlags=CameraClearFlags.SolidColor;
        eye.backgroundColor=Color.clear;
        eye.allowMSAA=eye.allowHDR=false;
        eye.nearClipPlane=.1f;
        eye.farClipPlane=96;
    }
    RenderTexture Sheet(RenderTextureFormat f,int depth=0){
        var rt=new RenderTexture(width,height,depth,f,RenderTextureReadWrite.Linear);
        rt.filterMode=FilterMode.Bilinear;
        rt.wrapMode=TextureWrapMode.Clamp;
        rt.Create();
        return rt;
    }
    void Release(){
        if(eye)eye.targetTexture=null;
        foreach(var r in new[]{paint,guide,artwork}) if(r){r.Release();Destroy(r);}
    }
    void OnDestroy(){
        Free(); if(probe)Destroy(probe);if(pen)Destroy(pen);if(pigment)Destroy(pigment);
    }
    // Pixel rect, top-left origin. Used by both drawing and hit testing.
    public void Draw(Rect r){
        page=r;

        float pixels=mobile?(quality?1650000f:880000f):7600000f;
        float density=Mathf.Min(quality?(mobile?1.12f:1.65f):1f,Mathf.Min((mobile?2048f:3600f)/Mathf.Max(r.width,r.height),Mathf.Sqrt(pixels/(r.width*r.height))));
        int w=Mathf.Max(16,Mathf.RoundToInt(r.width*density)),h=Mathf.Max(16,Mathf.RoundToInt(r.height*density));
        if(!artwork || w!=width || h!=height || !artwork.IsCreated()||!paint.IsCreated()||!guide.IsCreated()){
            Release();
            width=w;height=h;
            paint=Sheet(RenderTextureFormat.ARGB32,24);guide=Sheet(RenderTextureFormat.ARGBHalf);
            artwork=Sheet(RenderTextureFormat.ARGB32);
            layers=new []{paint.colorBuffer,guide.colorBuffer};
            dirty=true;
        }
        if(!dirty)return;
        eye.SetTargetBuffers(layers,paint.depthBuffer);
        eye.aspect=(float)width/height;
        eye.orthographicSize=view.height*.5f;
        var rot=view.Rotation;
        eye.transform.SetPositionAndRotation(view.focus-rot*Vector3.forward*48,rot);
        pigment.SetFloatArray("_Found",filled);
        pigment.SetFloat("_Wave",wave);
        pigment.SetVector("_Source",source);
        var tmp=RenderTexture.active;
        eye.Render();redraws++;
        pen.SetTexture("_Guide",guide);
        pen.SetTexture("_MainTex",paint);
        pen.SetVector("_Step",new Vector4(1f/width,1f/height,0,0));
        pen.SetFloat("_Span",view.height/height);
        pen.SetFloat("_Light",sunset);
        Graphics.Blit(paint,artwork,pen);
        RenderTexture.active=tmp;
        dirty=false;
    }
    public Vector2 Pixel(Vector3 p){
        var delta=p-view.focus;
        return page.center+new Vector2(Vector3.Dot(delta,view.Right),-Vector3.Dot(delta,view.Up))/UnitsPerPixel;
    }
    public int Pick(Vector2 p,float radius=3f){
        if(!paint || !page.Contains(p))return 0;
        int x=Mathf.FloorToInt((p.x-page.x)*width/page.width);
        int y=height-1-Mathf.FloorToInt((p.y-page.y)*height/page.height);
        int r=Mathf.Clamp(Mathf.CeilToInt(radius*width/page.width),0,16);
        int x0=Mathf.Max(0,x-r),y0=Mathf.Max(0,y-r);
        int w=Mathf.Min(width,x+r+1)-x0,h=Mathf.Min(height,y+r+1)-y0;
        var previous=RenderTexture.active;RenderTexture.active=paint;
        probe.ReadPixels(new Rect(x0,y0,w,h),0,0,false);
        RenderTexture.active=previous;
        var rgba=probe.GetRawTextureData<Color32>();
        int closest=r*r+1,id=0;
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            int k=rgba[j*probe.width+i].a;
            int d=(x0+i-x)*(x0+i-x)+(y0+j-y)*(y0+j-y);
            if(k>0 && k<=100 && d<closest){id=k;closest=d;}
        }
        return id;
    }
}

