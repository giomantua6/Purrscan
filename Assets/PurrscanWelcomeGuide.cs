using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PurrscanWelcomeGuide : MonoBehaviour
{
    public const string CompletedKey="Purrscan.WelcomeGuide.Completed.v1";
    readonly string[] titles={"Home","CatDex","Camera","History","Companion","Settings"};
    readonly string[] messages={
        "Welcome! I'm your cat companion. Home is where your next discovery begins.",
        "Your CatDex collects the breeds you discover. Open it to see your collection and cat facts.",
        "Use Camera to scan a cat. You can also upload a photo from Home to explore possible breeds.",
        "History keeps your recent scan results so you can revisit them later.",
        "Come visit me here! Pet me, feed me, or let me nap. Switch Cat lets you choose a new friend.",
        "Open Settings from Home to control sounds, appearance, and whether I follow you around. Ready to explore?"
    };
    Transform root;
    GameObject layer;
    RectTransform topShade,bottomShade,leftShade,rightShade,highlight,arrow;
    RawImage cat;
    Texture2D normalFace,talkingFace;
    Text speech,heading;
    int step;
    float nextTap,talkUntil;
    bool finished;

    static bool deferUntilNextLaunch;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession(){deferUntilNextLaunch=false;}

    public static void ResetForNextLaunch()
    {
        // Reset only the welcome tour. Preserve name, collection, history and care.
        PlayerPrefs.DeleteKey(CompletedKey);
        PlayerPrefs.Save();
        deferUntilNextLaunch=true;
    }

    public static void MaybeShow(Transform parent)
    {
        if(!Application.isPlaying||deferUntilNextLaunch||(PlayerPrefs.GetInt(CompletedKey,0)==1&&PurrscanPreferences.HasUserName)||parent.Find("Welcome Guide"))return;
        var go=new GameObject("Welcome Guide",typeof(RectTransform));
        PurrscanUI.Place(go,parent,Vector2.zero,Vector2.one);
        go.AddComponent<PurrscanWelcomeGuide>().root=parent;
    }
    IEnumerator Start()
    {
        // Wait for the existing loading animation; don't speak behind it.
        while(Object.FindAnyObjectByType<PurrscanIntro>())yield return null;
        var floating=root.Find("Floating Companion");if(floating)floating.gameObject.SetActive(false);
        if(!PurrscanPreferences.HasUserName)yield return PurrscanNamePrompt.Ask(transform);
        if(PlayerPrefs.GetInt(CompletedKey,0)==1)
        {
            PurrscanFloatingCompanion.Show(root,PurrscanRoutes.Page.Home);
            // Refresh the greeting after the name has been entered.
            var greeting=root.Find("Purrscan Home/Greeting");
            if(greeting)greeting.GetComponent<Text>().text="Hello, "+PurrscanPreferences.Address;
            Destroy(gameObject);yield break;
        }
        Build();
    }
    void Build()
    {
        layer=new GameObject("Tap To Continue",typeof(RectTransform),typeof(Image),typeof(Button));
        PurrscanUI.Place(layer,transform,Vector2.zero,Vector2.one);
        layer.GetComponent<Image>().color=Color.clear;
        layer.GetComponent<Button>().onClick.AddListener(Next);
        var shade=new Color(0,0,0,.76f);
        topShade=Dim("Screen Shade",new Vector2(0,.10f),Vector2.one,shade);
        bottomShade=Dim("Lower Shade",Vector2.zero,Vector2.zero,shade);
        leftShade=Dim("Navigation Left Shade",Vector2.zero,new Vector2(0,.10f),shade);
        rightShade=Dim("Navigation Right Shade",new Vector2(1,0),new Vector2(1,.10f),shade);
        var marker=PurrscanUI.Panel(layer.transform,"Current Tab Highlight",Vector2.zero,Vector2.one,new Color(1,.65f,.27f,.20f));
        marker.GetComponent<Image>().raycastTarget=false;PurrscanUI.Round(marker);
        var outline=marker.AddComponent<Outline>();outline.effectColor=PurrscanUI.Orange;outline.effectDistance=new Vector2(3,-3);
        highlight=marker.GetComponent<RectTransform>();
        heading=PurrscanDesign.Text(layer.transform,"Tour Heading","",new Vector2(.07f,.85f),new Vector2(.93f,.94f),33,true,TextAnchor.MiddleCenter);heading.color=Color.white;
        speech=PurrscanCompanion.ChatBubble(layer.transform,false,new Vector2(.25f,.55f),new Vector2(.95f,.84f));
        speech.resizeTextMaxSize=29;speech.resizeTextMinSize=24;
        cat=PurrscanCompanion.Portrait(layer.transform,PurrscanCompanion.Selected,new Vector2(.06f,.30f),new Vector2(.64f,.63f));
        var catPath="Companions/"+PurrscanCompanion.AssetId(PurrscanCompanion.Selected)+"/";
        normalFace=Resources.Load<Texture2D>(catPath+"normal");talkingFace=Resources.Load<Texture2D>(catPath+"talking");
        var icon=PurrscanDesign.Icon(layer.transform,"right-arrow",Vector2.zero,Vector2.one);
        arrow=icon.transform.parent.GetComponent<RectTransform>();
        // The supplied image points right; turn it down toward the navigation.
        icon.transform.localRotation=Quaternion.Euler(0,0,-90);
        ShowStep();
    }
    RectTransform Dim(string name,Vector2 min,Vector2 max,Color color)
    {
        var go=PurrscanUI.Panel(layer.transform,name,min,max,color);go.GetComponent<Image>().raycastTarget=false;
        return go.GetComponent<RectTransform>();
    }
    void ShowStep()
    {
        var bounds=PurrscanRoutes.NavigationBounds(Mathf.Min(step,4));
        var target=new Rect(bounds.x+.008f,.012f,bounds.width-.016f,.082f);
        if(step==5)
        {
            var shortcut=root.Find("Purrscan Home/Settings Shortcut") as RectTransform;
            if(shortcut)
            {
                var corners=new Vector3[4];shortcut.GetWorldCorners(corners);
                var frame=(RectTransform)root;var rect=frame.rect;
                var min=frame.InverseTransformPoint(corners[0]);var max=frame.InverseTransformPoint(corners[2]);
                target=new Rect((min.x-rect.xMin)/rect.width,(min.y-rect.yMin)/rect.height,(max.x-min.x)/rect.width,(max.y-min.y)/rect.height);
            }
        }
        topShade.anchorMin=new Vector2(0,target.yMax);topShade.anchorMax=Vector2.one;
        bottomShade.anchorMin=Vector2.zero;bottomShade.anchorMax=new Vector2(1,target.yMin);
        leftShade.anchorMin=new Vector2(0,target.yMin);leftShade.anchorMax=new Vector2(target.xMin,target.yMax);
        rightShade.anchorMin=new Vector2(target.xMax,target.yMin);rightShade.anchorMax=new Vector2(1,target.yMax);
        highlight.anchorMin=target.min;highlight.anchorMax=target.max;highlight.offsetMin=highlight.offsetMax=Vector2.zero;
        arrow.anchorMin=new Vector2(target.xMin+.025f,target.yMax+.026f);arrow.anchorMax=new Vector2(target.xMax-.025f,target.yMax+.116f);arrow.offsetMin=arrow.offsetMax=Vector2.zero;
        heading.text=(step+1)+" / "+titles.Length+"   "+titles[step];
        speech.text=step==0?"Hi, "+PurrscanPreferences.Address+"! "+messages[step]:messages[step];
        nextTap=Time.unscaledTime+.6f;talkUntil=Time.unscaledTime+3.5f;
        PurrscanAudio.Cat("talking");
    }
    public void Next()
    {
        if(finished||!layer||Time.unscaledTime<nextTap)return;
        if(++step<titles.Length){ShowStep();return;}
        finished=true;PlayerPrefs.SetInt(CompletedKey,1);PlayerPrefs.Save();
        PurrscanAudio.StopCat();
        PurrscanFloatingCompanion.Show(root,PurrscanRoutes.Page.Home);
        Destroy(gameObject);
    }
    void Update()
    {
        if(!cat||!layer)return;
        float now=Time.unscaledTime;
        var texture=now<talkUntil&&Mathf.Sin(now*9)>0?talkingFace:normalFace;
        if(texture)cat.texture=texture;
        cat.rectTransform.localRotation=PurrscanPreferences.ReducedMotion?Quaternion.identity:Quaternion.Euler(0,0,Mathf.Sin(now*1.3f)*1.2f);
        arrow.anchoredPosition=PurrscanPreferences.ReducedMotion?Vector2.zero:new Vector2(0,Mathf.Sin(now*4)*5);
    }
}
