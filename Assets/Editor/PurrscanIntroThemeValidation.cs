using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PurrscanIntroThemeValidation
{
    const string ActiveKey="Purrscan.IntroThemeValidation.Active";
    static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../MLValidation"));
    static string Flag=>Path.Combine(Root,"validate-intro-theme.flag");
    [Serializable] class Report
    {
        public bool whiteIntro,slowerIntro,largerLogo,themeIcons,iconOnly;
        public float introSeconds;
        public bool passed,introSeen,gifAdvanced,loadingReachedComplete,introClosed,logoPresent,nightChanged,prefSaved,photoColorsPreserved,darkCatDex,restoredOriginalTheme;
        public int distinctGifFrames,atlasWidth,atlasHeight;
        public string error,checkedUtc;
    }
    static Report report;
    static HashSet<int> frames=new HashSet<int>();
    static int stage;
    static double deadline,phase,introStartedAt;
    static bool captured,originalNight;
    static PurrscanIntroThemeValidation(){EditorApplication.update+=Update;}
    [MenuItem("Purrscan/Validate Intro and Theme")]
    public static void Request(){Directory.CreateDirectory(Root);File.WriteAllText(Flag,"run");}
    static void Update()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Flag)&&!SessionState.GetBool(ActiveKey,false))
        {
            if(EditorSceneIsDirty())return;
            if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
            File.Delete(Flag);SessionState.SetBool(ActiveKey,true);
            SessionState.SetBool(ActiveKey+".OriginalNight",PurrscanTheme.Night);
            EditorApplication.isPlaying=true;
        }
        if(!SessionState.GetBool(ActiveKey,false)||!EditorApplication.isPlaying)return;
        try {Tick();}
        catch(Exception e){if(report==null)report=new Report();report.error=e.ToString();Finish();}
    }
    static bool EditorSceneIsDirty()=>SceneManager.GetActiveScene().isDirty;
    static void Tick()
    {
        if(report==null)
        {
            report=new Report{checkedUtc=DateTime.UtcNow.ToString("o")};frames.Clear();stage=0;captured=false;
            introStartedAt=EditorApplication.timeSinceStartup;
            originalNight=SessionState.GetBool(ActiveKey+".OriginalNight",false);deadline=EditorApplication.timeSinceStartup+45;
            Application.runInBackground=true;
            var atlas=Resources.Load<Texture2D>("Brand/loadingAtlas");report.atlasWidth=atlas?atlas.width:0;report.atlasHeight=atlas?atlas.height:0;
        }
        if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Intro/theme validation timed out.");
        if(stage==0)
        {
            var intro=UnityEngine.Object.FindFirstObjectByType<PurrscanIntro>();
            if(intro)
            {
                var white=GameObject.Find("White Intro");report.whiteIntro=white && white.GetComponent<Image>().color==Color.white;
                report.introSeen=true;frames.Add(intro.CurrentFrame);report.loadingReachedComplete|=intro.Progress>=.999f;
                if(!captured && intro.CurrentFrame>=5){Capture("intro-loading.png");captured=true;}
                return;
            }
            if(!report.introSeen)return;
            report.introSeconds=(float)(EditorApplication.timeSinceStartup-introStartedAt);report.slowerIntro=report.introSeconds>=4;
            report.introClosed=true;report.distinctGifFrames=frames.Count;report.gifAdvanced=frames.Count>=3;
            var logo=GameObject.Find("Purrscan Logo");report.logoPresent=logo && logo.GetComponent<RawImage>().texture==Resources.Load<Texture2D>("Brand/logo");
            report.largerLogo=logo && logo.GetComponent<RectTransform>().rect.height>=180;
            var mode=GameObject.Find("Theme Mode Icon");report.themeIcons=mode && mode.GetComponent<RawImage>().texture==Resources.Load<Texture2D>(PurrscanTheme.Night?"ThemeIcons/day-mode":"ThemeIcons/night");
            report.iconOnly=string.IsNullOrEmpty(GameObject.Find("Night Mode Toggle").GetComponentInChildren<Text>().text);
            Capture(PurrscanTheme.Night?"menu-night.png":"menu-day.png");
            GameObject.Find("Night Mode Toggle").GetComponent<Button>().onClick.Invoke();phase=EditorApplication.timeSinceStartup;stage=1;return;
        }
        if(stage==1 && EditorApplication.timeSinceStartup-phase>.65)
        {
            report.nightChanged=PurrscanTheme.Night!=originalNight;
            var icon=GameObject.Find("Theme Mode Icon");report.themeIcons &= icon && icon.GetComponent<RawImage>().texture==Resources.Load<Texture2D>(PurrscanTheme.Night?"ThemeIcons/day-mode":"ThemeIcons/night");
            report.prefSaved=PlayerPrefs.GetInt(PurrscanTheme.PreferenceKey,-1)==(PurrscanTheme.Night?1:0);
            var logo=GameObject.Find("Purrscan Logo");report.photoColorsPreserved=logo && logo.GetComponent<RawImage>().color==Color.white;
            Capture(PurrscanTheme.Night?"menu-night.png":"menu-day.png");
            if(PurrscanTheme.Night)
            {
                var menu=UnityEngine.Object.FindFirstObjectByType<MenuManager>();menu.OpenCatDex();
                var dex=GameObject.Find("CatDex");report.darkCatDex=dex && dex.GetComponent<Image>().color==PurrscanTheme.Background;
                UnityEngine.Object.Destroy(dex);
            }
            else report.darkCatDex=true;
            GameObject.Find("Night Mode Toggle").GetComponent<Button>().onClick.Invoke();phase=EditorApplication.timeSinceStartup;stage=2;return;
        }
        if(stage==2 && EditorApplication.timeSinceStartup-phase>.65)
        {
            report.restoredOriginalTheme=PurrscanTheme.Night==originalNight;
            var menu=UnityEngine.Object.FindFirstObjectByType<MenuManager>();if(menu)menu.RefreshThemeIcon();
            report.passed=report.whiteIntro&&report.slowerIntro&&report.largerLogo&&report.themeIcons&&report.iconOnly&&report.introSeen&&report.gifAdvanced&&report.loadingReachedComplete&&report.introClosed&&report.logoPresent&&report.nightChanged&&report.prefSaved&&report.photoColorsPreserved&&report.darkCatDex&&report.restoredOriginalTheme;
            Finish();
        }
    }
    static void Finish()
    {
        Directory.CreateDirectory(Root);File.WriteAllText(Path.Combine(Root,"intro-theme-validation.json"),JsonUtility.ToJson(report,true));
        SessionState.SetBool(ActiveKey,false);Debug.Log("Purrscan intro/theme checks: "+(report.passed?"passed":report.error??"failed"));report=null;
    }
    static void Capture(string name)
    {
        var camera=Camera.main;if(!camera)return;
        var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        var modes=canvases.Select(c=>c.renderMode).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();
        var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;float aspect=camera.aspect;
        var rt=new RenderTexture(720,1280,24);var image=new Texture2D(720,1280,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=rt;camera.aspect=720f/1280;
            for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=camera;canvases[i].planeDistance=1;}
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,720,1280),0,0);image.Apply();
            Directory.CreateDirectory(Root);File.WriteAllBytes(Path.Combine(Root,name),image.EncodeToPNG());
        }
        finally
        {
            for(int i=0;i<canvases.Length;i++)if(canvases[i]){canvases[i].renderMode=modes[i];canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}
            camera.targetTexture=oldTarget;camera.aspect=aspect;RenderTexture.active=oldActive;
            UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
