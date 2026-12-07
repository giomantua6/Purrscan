using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PurrscanTheme : MonoBehaviour
{
    public const string PreferenceKey="Purrscan.NightMode";
    static PurrscanTheme instance;
    static bool? night;
    bool changing;
    public static bool Night {get {if(!night.HasValue)night=PlayerPrefs.GetInt(PreferenceKey,0)==1;return night.Value;}}
    public static Color Background=>Night?new Color(.065f,.075f,.10f):new Color(1,.985f,.97f);
    public static Color Ink=>Night?new Color(1,.95f,.88f):new Color(.26f,.25f,.29f);
    public static Color Surface=>Night?new Color(.14f,.15f,.19f):new Color(1,.96f,.91f);
    public static Color Muted=>Night?new Color(.73f,.72f,.74f):new Color(.48f,.43f,.40f);
    static bool Close(Color a,Color b)=>Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)<.025f && Mathf.Abs(a.a-b.a)<.025f;
    public static Color PanelColor(Color color)
    {
        if(Close(color,Color.white))return Background;
        if(Night && Close(color,new Color(1,.91f,.80f)))return new Color(.22f,.17f,.13f);
        return color;
    }
    public static bool Toggle()
    {
        if(!instance)
        {
            var go=new GameObject("Purrscan Theme");instance=go.AddComponent<PurrscanTheme>();DontDestroyOnLoad(go);
        }
        if(instance.changing)return false;
        instance.StartCoroutine(instance.Change());return true;
    }
    struct Tint {public Graphic graphic;public Color from,to;}
    IEnumerator Change()
    {
        changing=true;var oldBackground=Background;var oldInk=Ink;var oldSurface=Surface;var oldMuted=Muted;
        bool wasNight=Night;night=!wasNight;PlayerPrefs.SetInt(PreferenceKey,Night?1:0);PlayerPrefs.Save();
        var colors=new List<Tint>();
        foreach(var g in FindObjectsByType<Graphic>(FindObjectsInactive.Include))
        {
            // Photos, camera frames, the logo and intro animation retain their actual colors.
            if(g is RawImage || g.GetComponentInParent<PurrscanIntro>())continue;
            var from=g.color;var to=from;
            if(g is Text)
            {
                if(Close(from,oldInk))to=Ink;
                else if(Close(from,oldMuted))to=Muted;
            }
            else
            {
                if(Close(from,oldBackground))to=Background;
                else if(Close(from,oldSurface))to=Surface;
                else if(Close(from,wasNight?new Color(.22f,.17f,.13f):new Color(1,.91f,.80f)))to=Night?new Color(.22f,.17f,.13f):new Color(1,.91f,.80f);
            }
            if(!Close(from,to))colors.Add(new Tint{graphic=g,from=from,to=to});
        }
        var cameras=FindObjectsByType<Camera>();var cameraColors=new Color[cameras.Length];for(int i=0;i<cameras.Length;i++)cameraColors[i]=cameras[i].backgroundColor;
        float elapsed=0;
        while(elapsed<.38f)
        {
            elapsed+=Time.unscaledDeltaTime;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.38f));
            foreach(var color in colors)if(color.graphic)color.graphic.color=Color.Lerp(color.from,color.to,t);
            for(int i=0;i<cameras.Length;i++)if(cameras[i])cameras[i].backgroundColor=Color.Lerp(cameraColors[i],Background,t);
            yield return null;
        }
        foreach(var color in colors)if(color.graphic)color.graphic.color=color.to;
        changing=false;
    }
}
