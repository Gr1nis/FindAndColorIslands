using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Clue
{
    public int id,group;
    public float[] center,size,hint,hintPoint;
    static Vector3 FromBlender(float[] v)=>new Vector3(v[0],v[2],v[1]);
    public Vector3 Position => FromBlender(center);
    public Vector3 Hotspot => FromBlender(hintPoint);
}
[Serializable] public class ClueBook { public Clue[] targets; }

[Serializable]
public class Chapter
{
    public string title;
    public string resource;
    public float angle,elevation;
    public Chapter(string t,string asset="",float az=0,float el=22.5f){title=t;resource=asset;angle=az;elevation=el;}
    public bool Available=>!string.IsNullOrEmpty(resource);
}

[Serializable] public class Bookmark
{
    public bool complete;
    public int hints, plays;
    public int[] slots=new int[4];
    public List<int> ids=new List<int>();
    public void Restart(){
        ids.Clear();
        complete=false;
        hints=0;
        plays++;
        slots=new int[4];
    }
    public void Validate(Clue[] targets){
        ids ??= new List<int>();
        var seen=new HashSet<int>();
        ids.RemoveAll(id=>id<1 || id>targets.Length || !seen.Add(id));
        complete=targets.Length>0 && ids.Count==targets.Length;
        seen.Clear();
        if(slots==null || slots.Length!=4 ||
           Array.Exists(slots,g=>g<1 || !seen.Add(g) || !Array.Exists(targets,c=>c.group==g)))
            slots=new int[4];
    }
}
[Serializable] public class Journal
{
    public Bookmark[] pages;
    public int last;
    public float previous=.34f,music=.34f, sounds=.65f, sensitivity=1f;
    public bool economy,motion=true, quality=true, help=true, fullscreen=false;
    [NonSerialized] int activeCount;
    public Journal(int count){
        Fit(count);
    }
    // Keep trailing bookmarks in the save if this version has fewer islands.
    void Fit(int count){
        activeCount=count;
        if(pages==null || pages.Length<count)Array.Resize(ref pages,count);
        for(int i=0;i<count;i++)pages[i] ??= new Bookmark();
        if(last<0 || last>=count)last=0;
    }
    public int Wins {
        get{
            int n=0;
            for(int i=0;i<activeCount;i++)if(pages[i].complete)n++;
            return n;
        }
    }
    public static string StorageKey {get;internal set;}="IslesBook1";
    public static Journal Read(int count){
        try {
            var j=JsonUtility.FromJson<Journal>(PlayerPrefs.GetString(StorageKey,""));
            if(j!=null){
                j.Fit(count);
                return j;
            }
        }catch(Exception e){Debug.LogWarning(e.Message);}
        return new Journal(count);
    }
    public void Save(){PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(this));PlayerPrefs.Save();}
}
