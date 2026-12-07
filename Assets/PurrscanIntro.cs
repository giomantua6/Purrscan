using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PurrscanIntro : MonoBehaviour
{
    [Serializable] public class AnimationData
    {
        public int frameCount,columns,rows,frameWidth,frameHeight,padding,atlasWidth,atlasHeight;
        public float[] durations;
    }
    static bool launched;
    RawImage cat;
    AnimationData animationData;
    int frame;
    float frameTime;
    public float Progress {get;private set;}
    public int CurrentFrame=>frame;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession(){launched=false;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Launch()
    {
        if(launched)return;launched=true;
        var go=new GameObject("Purrscan Intro");DontDestroyOnLoad(go);go.AddComponent<PurrscanIntro>();
    }
    IEnumerator Start()
    {
        PurrscanAudio.Intro();
        var canvasObject=new GameObject("Intro Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvasObject.transform.SetParent(transform,false);
        var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=10000;
        var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,1280);scaler.matchWidthOrHeight=.5f;
        var page=PurrscanUI.Panel(PurrscanUI.Content(canvas,Color.white),"White Intro",Vector2.zero,Vector2.one,Color.white);
        page.GetComponent<Image>().color=Color.white;
        var title=PurrscanUI.Label(page.transform,"Brand","PURRSCAN",new Vector2(.08f,.77f),new Vector2(.92f,.88f),62);title.color=new Color(.20f,.16f,.14f);
        var frameBox=new GameObject("Animation Container",typeof(RectTransform));PurrscanUI.Place(frameBox,page.transform,new Vector2(.10f,.38f),new Vector2(.90f,.74f));
        var rawObject=new GameObject("Animated Loading Cat",typeof(RectTransform),typeof(RawImage));PurrscanUI.Place(rawObject,frameBox.transform,Vector2.zero,Vector2.one);
        cat=rawObject.GetComponent<RawImage>();cat.raycastTarget=false;cat.color=Color.clear;
        var fit=rawObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=320f/213;
        var track=PurrscanUI.Panel(page.transform,"Loading Track",new Vector2(.12f,.25f),new Vector2(.88f,.275f),new Color(.94f,.90f,.85f));PurrscanUI.Round(track);
        var fill=PurrscanUI.Panel(track.transform,"Loading Fill",Vector2.zero,Vector2.one,PurrscanUI.Orange);PurrscanUI.Round(fill);
        var fillRect=fill.GetComponent<RectTransform>();fillRect.anchorMax=new Vector2(0,1);
        var caption=PurrscanUI.Label(page.transform,"Loading Caption","Waking up the cats...",new Vector2(.10f,.16f),new Vector2(.90f,.23f),27);caption.color=new Color(.20f,.16f,.14f);
        var percent=PurrscanUI.Label(page.transform,"Loading Percent","0%",new Vector2(.12f,.29f),new Vector2(.88f,.34f),24);percent.color=PurrscanUI.Orange;
        float started=Time.realtimeSinceStartup;
        var info=Resources.Load<TextAsset>("Brand/loadingAnimation");if(info)animationData=JsonUtility.FromJson<AnimationData>(info.text);
        string[] assets={"Brand/loadingAtlas","Brand/logo","PurrscanML/breed_info","PurrscanML/breed_labels","PurrscanML/cat_detector","PurrscanML/cat_breed","Fonts/Super Waffles","Fonts/Matcha Mint"};
        const float introSeconds=4.5f;
        for(int i=0;i<assets.Length;i++)
        {
            var request=Resources.LoadAsync(assets[i]);
            while(!request.isDone)
            {
                AdvanceProgress((i+request.progress)/assets.Length,fillRect,percent,introSeconds);yield return null;
            }
            if(i==0 && request.asset is Texture2D atlas && animationData!=null){cat.texture=atlas;cat.color=Color.white;SetFrame();}
            AdvanceProgress((i+1f)/assets.Length,fillRect,percent,introSeconds);yield return null;
        }
        while(Progress<1 || Time.realtimeSinceStartup-started<introSeconds)
        {
            AdvanceProgress(1,fillRect,percent,introSeconds);yield return null;
        }
        caption.text="Ready to discover!";yield return new WaitForSecondsRealtime(.15f);
        var group=canvasObject.AddComponent<CanvasGroup>();group.blocksRaycasts=true;
        float fade=0;
        while(fade<.4f){fade+=Time.unscaledDeltaTime;group.alpha=1-Mathf.SmoothStep(0,1,fade/.4f);yield return null;}
        Destroy(gameObject);
    }
    void AdvanceProgress(float target,RectTransform fill,Text text,float seconds)
    {
        Progress=Mathf.MoveTowards(Progress,Mathf.Clamp01(target),Mathf.Min(.1f,Time.unscaledDeltaTime)/seconds);DrawProgress(fill,text);
    }
    void DrawProgress(RectTransform fill,Text text){fill.anchorMax=new Vector2(Mathf.Clamp01(Progress),1);text.text=Mathf.RoundToInt(Progress*100)+"%";}
    void Update()
    {
        if(PurrscanPreferences.ReducedMotion)return;
        if(!cat || !cat.texture || animationData==null || animationData.frameCount<1)return;
        frameTime+=Time.unscaledDeltaTime;int safety=0;
        while(frameTime>=animationData.durations[frame] && safety++<animationData.frameCount)
        {
            frameTime-=animationData.durations[frame];frame=(frame+1)%animationData.frameCount;
        }
        SetFrame();
    }
    void SetFrame()
    {
        int pitchX=animationData.frameWidth+animationData.padding*2,pitchY=animationData.frameHeight+animationData.padding*2;
        float x=(frame%animationData.columns*pitchX+animationData.padding)/(float)animationData.atlasWidth;
        float y=1-(frame/animationData.columns*pitchY+animationData.padding+animationData.frameHeight)/(float)animationData.atlasHeight;
        cat.uvRect=new Rect(x,y,animationData.frameWidth/(float)animationData.atlasWidth,animationData.frameHeight/(float)animationData.atlasHeight);
    }
}
