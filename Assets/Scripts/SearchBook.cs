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
}
[Serializable] public class Journal
{
    public Bookmark[] pages;
    public int last;
    public float previous=.34f,music=.34f, sounds=.65f, sensitivity=1f;
    public bool economy,motion=true, quality=true, help=true, fullscreen=false;
    public Journal(int count){
        pages=new Bookmark[count];
        for(int i=0;i<count;i++)pages[i]=new Bookmark();
    }
    public int Wins {get{int n=0;foreach(var p in pages)if(p.complete)n++;return n;}}
    public static string StorageKey {get;internal set;}="IslesBook1";
    public static Journal Read(int count){
        try {
            var j=JsonUtility.FromJson<Journal>(PlayerPrefs.GetString(StorageKey,""));
            if(j!=null && j.pages!=null && j.pages.Length==count && j.last>=0 && j.last<count)
               return j;
        }catch(Exception e){Debug.LogWarning(e.Message);}
        return new Journal(count);
    }
    public void Save(){PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(this));PlayerPrefs.Save();}
}
