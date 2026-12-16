using UnityEngine;

public partial class AppleGame{
    // All coordinates are expressed in book units. Render the page at native
    // resolution to keep text sharp as the window changes size.
    Presentation output;
    Material brush;
    RenderTexture canvas;
    bool released,pressed;
    Vector2 uiStart;
    readonly Rect uvFull=new Rect(0,0,1,1);
    bool invalidate=true,hadGuide;
    Vector2 lastCursor;
    int previousMode=-1;
    // Keep an independent premultiplied HUD. Camera movement only replaces the world texture.
    void Canvas(){
        if(!brush){
            brush=new Material(Resources.Load<Shader>("PaperUI"));
            output=Camera.main.gameObject.AddComponent<Presentation>();
        }
        if(!canvas||canvas.width!=sw||canvas.height!=sh||!canvas.IsCreated()){
            if(canvas){canvas.Release();Destroy(canvas);}
            canvas=new RenderTexture(sw,sh,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            canvas.Create();output.page=canvas;output.grain=grain;output.paper=paper;invalidate=true;
        }
        output.world=testing||(!Cover&&!showReport)?island.Image:null;
        bool play=screen==Page.Play&&!testing&&!showReport;
        bool guide=play&&journal.help&&highlight==0&&count==0&&clock-sceneTime<8;
        if(hadGuide!=guide){invalidate=true;hadGuide=guide;}
        bool animated=play&&(ending>=0||clock<messageUntil||clock<glowUntil&&highlight!=0||marked>=0&&clock-marked<.71f);
        int mode=testing?100+stage:showReport?200:(int)screen;
        Vector2 cursor=(play&&!OverUI(mouse))||(testing&&mouse.y<H-160)?new Vector2(-1,-1):mouse;
        bool change=pressed||released||sliding!=0||Input.anyKeyDown;
        if(!invalidate&&!animated&&!change&&lastCursor==cursor&&mode==previousMode)return;
        previousMode=mode;lastCursor=cursor;invalidate=change||animated;
        var previous=RenderTexture.active;
        RenderTexture.active=canvas;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,sw,sh,0);
        GL.Clear(false,true,Color.clear);
        try{canvasDraws++;PaintPage();}
        finally{GL.PopMatrix();RenderTexture.active=previous;}
    }
    void OnDestroy(){
        if(canvas){canvas.Release();Destroy(canvas);}
        if(brush)Destroy(brush);
        if(serif)Destroy(serif);if(sans)Destroy(sans);
        if(paper)Destroy(paper);if(grain)Destroy(grain);if(bell)Destroy(bell);
    }
    void StartBatch(Texture texture,int mode,Color tint){
        brush.mainTexture=texture;
        brush.SetFloat("_Mode",mode);
        brush.SetPass(0);
        GL.Begin(GL.QUADS);
        GL.Color(tint);
    }
    void V(float x,float y,float u,float v){
        GL.TexCoord2(u,v); GL.Vertex3(x,y,0);
    }
    void Quad(Rect r,Texture tx,Rect uv,Color c,int mode=0){
        r=Px(r);
        StartBatch(tx,mode,c);
        V(r.xMin,r.yMin,uv.xMin,uv.yMax);
        V(r.xMin,r.yMax,uv.xMin,uv.yMin);
        V(r.xMax,r.yMax,uv.xMax,uv.yMin);
        V(r.xMax,r.yMin,uv.xMax,uv.yMax);
        GL.End();
    }
    void Border(Rect r,Color color,float radius,float w=1.5f){
        if(r.width<=0||r.height<=0)return;
        radius=Mathf.Min(radius,Mathf.Min(r.width,r.height)*.5f);
        brush.SetVector("_Panel",new Vector4(r.width*S,r.height*S,radius*S,w*S));
        Quad(r,Texture2D.whiteTexture,uvFull,color,2);
    }
    void Box(Rect r,Color c,float rad=0)=>Border(r,c,rad,0);
    void Pic(Rect r,Texture tx,float opacity=1){
        if(tx)Quad(r,tx,uvFull,new Color(1,1,1,opacity));
    }
    void Icon(int id,float x,float y,float size,Color? c=null){
        if(id>=0)Quad(Mid(x,y,size,size),icons,new Rect((id%6+.006f)/6,(5-id/6+.006f)/6,.988f/6,.988f/6),c??Color.white);
    }
    void Grain()=>Quad(new Rect(0,0,W,H),grain,new Rect(0,0,sw/256f,sh/256f),Color.white);
    void Txt(Rect r,string value,float size,Color color,bool title=false,bool bold=false,int anchor=0){
        r=Px(r);
        var font=title?serif:sans;
        int px=Mathf.Max(8,Mathf.RoundToInt(size*S));
        var style=bold?FontStyle.Bold:FontStyle.Normal;
        font.RequestCharactersInTexture(value,px,style);
        int start=0,lines=1;
        foreach(char ch in value)if(ch=='\n')lines++;
        float step=px*1.35f;
        float cy=r.center.y-(lines-1)*step/2;
        for(int i=0;i<lines;i++){
            int end=value.IndexOf('\n',start);
            if(end<0)end=value.Length;
            int width=0;
            for(int j=start;j<end;j++)
                if(font.GetCharacterInfo(value[j],out var ch,px,style))width+=ch.advance;
            float x=Mathf.Round(anchor<0?r.x:anchor>0?r.xMax-width:r.center.x-width*.5f);
            float baseline=Mathf.Round(cy+i*step+px*.335f);
            StartBatch(font.material.mainTexture,1,color);
            for(int j=start;j<end;j++){
                if(!font.GetCharacterInfo(value[j],out var ch,px,style))continue;
                if(ch.glyphWidth>0){
                    V(x+ch.minX,baseline-ch.maxY,ch.uvTopLeft.x,ch.uvTopLeft.y);
                    V(x+ch.minX,baseline-ch.minY,ch.uvBottomLeft.x,ch.uvBottomLeft.y);
                    V(x+ch.maxX,baseline-ch.minY,ch.uvBottomRight.x,ch.uvBottomRight.y);
                    V(x+ch.maxX,baseline-ch.maxY,ch.uvTopRight.x,ch.uvTopRight.y);
                }
                x+=ch.advance;
            }
            GL.End();
            start=end+1;
        }
    }
}
