using UnityEngine;
[RequireComponent(typeof(Camera))]
public sealed class Presentation: MonoBehaviour {
    public RenderTexture page;
    public Texture world,paper,grain;
    Material mix;
    void OnRenderImage(RenderTexture source,RenderTexture destination){
        if(!page){Graphics.Blit(source,destination);return;}
        if(!world&&!Application.isMobilePlatform){Graphics.Blit(page,destination);return;}
        if(!mix)mix=new Material(Resources.Load<Shader>("Combine"));
        var r=Application.isMobilePlatform?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
        mix.SetVector("_Safe",new Vector4(r.x/Screen.width,r.y/Screen.height,Screen.width/Mathf.Max(1f,r.width),Screen.height/Mathf.Max(1f,r.height)));
        mix.SetFloat("_HasView",world?1:0);
        mix.SetTexture("_Island",world);
        mix.SetTexture("_Grain",grain);mix.SetTexture("_Paper",paper);
        mix.SetVector("_Repeat",new Vector4(page.width/256f,page.height/256f,0,0));
        Graphics.Blit(page,destination,mix);
    }
    void OnDestroy(){if(mix)Destroy(mix);}
}
