using System;
using UnityEngine;
using UnityEngine.UI;
public class PurrscanCelebration : MonoBehaviour
{
    PurrscanIntro.AnimationData data;
    RawImage animation;
    RectTransform fill;
    Text caption;
    int frame;
    float frameTime,started;
    public float Duration {get;private set;}=3.25f;
    public int CurrentFrame=>frame;
    public static PurrscanCelebration Show(string breed)
    {
        var go=new GameObject("Cat Confirmation Celebration",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20000;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,1280);scaler.matchWidthOrHeight=.5f;
        var view=go.AddComponent<PurrscanCelebration>();view.Build(breed);return view;
    }
    void Build(string breed)
    {
        started=Time.realtimeSinceStartup;
        var page=PurrscanUI.Panel(transform,"White Celebration",Vector2.zero,Vector2.one,Color.white);page.GetComponent<Image>().color=Color.white;
        PurrscanUI.Logo(page.transform,new Vector2(.36f,.83f),new Vector2(.64f,.96f));
        var title=PurrscanUI.Label(page.transform,"Heading","Cat confirmed!",new Vector2(.06f,.73f),new Vector2(.94f,.83f),48);title.color=PurrscanUI.Orange;
        var box=new GameObject("Celebration Animation Container",typeof(RectTransform));PurrscanUI.Place(box,page.transform,new Vector2(.10f,.31f),new Vector2(.90f,.72f));
        var raw=new GameObject("Celebrating Cat",typeof(RectTransform),typeof(RawImage));PurrscanUI.Place(raw,box.transform,Vector2.zero,Vector2.one);
        animation=raw.GetComponent<RawImage>();animation.texture=Resources.Load<Texture2D>("Celebration/atlas");animation.raycastTarget=false;
        var fit=raw.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1;
        var json=Resources.Load<TextAsset>("Celebration/animation");if(json)data=JsonUtility.FromJson<PurrscanIntro.AnimationData>(json.text);
        if(data!=null && data.durations!=null){float duration=0;foreach(var t in data.durations)duration+=t;Duration=Mathf.Max(2.5f,duration);SetFrame();}
        caption=PurrscanUI.Label(page.transform,"Saving Caption","Preparing your cat profile...",new Vector2(.08f,.19f),new Vector2(.92f,.29f),27);caption.color=new Color(.20f,.16f,.14f);
        var name=PurrscanUI.Label(page.transform,"Breed Name",breed,new Vector2(.08f,.13f),new Vector2(.92f,.19f),27);name.color=new Color(.20f,.16f,.14f);
        var track=PurrscanUI.Panel(page.transform,"Celebration Track",new Vector2(.18f,.085f),new Vector2(.82f,.105f),new Color(1,.94f,.87f));PurrscanUI.Round(track);
        var progress=PurrscanUI.Panel(track.transform,"Progress",Vector2.zero,Vector2.one,PurrscanUI.Orange);PurrscanUI.Round(progress);fill=progress.GetComponent<RectTransform>();fill.anchorMax=new Vector2(0,1);
    }
    public void Saved(){if(caption)caption.text="Opening your cat's profile...";}
    void Update()
    {
        if(fill)fill.anchorMax=new Vector2(Mathf.Min(.98f,(Time.realtimeSinceStartup-started)/Duration),1);
        if(PurrscanPreferences.ReducedMotion||data==null||data.frameCount<1||!animation)return;
        frameTime+=Time.unscaledDeltaTime;int guard=0;
        while(frameTime>=data.durations[frame] && guard++<data.frameCount){frameTime-=data.durations[frame];frame=(frame+1)%data.frameCount;}
        SetFrame();
    }
    void SetFrame()
    {
        float pitchX=data.frameWidth+2*data.padding,pitchY=data.frameHeight+2*data.padding;
        animation.uvRect=new Rect((frame%data.columns*pitchX+data.padding)/data.atlasWidth,1-(frame/data.columns*pitchY+data.padding+data.frameHeight)/data.atlasHeight,(float)data.frameWidth/data.atlasWidth,(float)data.frameHeight/data.atlasHeight);
    }
}
