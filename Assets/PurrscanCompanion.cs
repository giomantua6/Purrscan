using UnityEngine;
using UnityEngine.UI;

public static class PurrscanCompanion
{
    const string SelectionKey="Purrscan.Companion.Selected";
    static readonly string[] Names={"Orenji","Snow","Pinty","Marsh","Ellie","Cookie"};
    public static string AssetId(string name)=>name=="Orenji"||name=="Orange"?"orange":name.ToLowerInvariant();
    public static string Selected
    {
        get
        {
            string saved=PlayerPrefs.GetString(SelectionKey,"Orenji");
            if(saved=="Orange")saved="Orenji";
            return System.Array.IndexOf(Names,saved)>=0?saved:"Orenji";
        }
    }

    public static RawImage Portrait(Transform parent,string cat,Vector2 min,Vector2 max)
    {
        var box=new GameObject(cat+" Portrait",typeof(RectTransform));
        PurrscanUI.Place(box,parent,min,max);
        var go=new GameObject(cat+" Image",typeof(RectTransform),typeof(RawImage));
        PurrscanUI.Place(go,box.transform,Vector2.zero,Vector2.one);
        var image=go.GetComponent<RawImage>();
        image.texture=Resources.Load<Texture2D>("Companions/"+AssetId(cat));
        image.raycastTarget=false;
        var fit=go.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=image.texture?(float)image.texture.width/image.texture.height:1;
        return image;
    }

    public static void Show(Canvas canvas)
    {
        var page=PurrscanDesign.Page(canvas,"Cat Companion");
        var parent=page.transform;
        string selected=Selected;
        PurrscanDesign.Icon(parent,"cat companion logo",new Vector2(.06f,.84f),new Vector2(.28f,.98f));
        var switchButton=PurrscanUI.Button(parent,"Switch Cat","",new Vector2(.73f,.84f),new Vector2(.95f,.98f),()=>{},false);
        switchButton.GetComponent<Image>().color=Color.clear;
        PurrscanDesign.Icon(switchButton.transform,"switch cat logo",new Vector2(0,.25f),Vector2.one);
        PurrscanDesign.Text(switchButton.transform,"Switch Cat Label","Switch Cat",new Vector2(-.1f,0),new Vector2(1.1f,.28f),22,false,TextAnchor.MiddleCenter);
        var speech=ChatBubble(parent,false,new Vector2(selected=="Snow"?.17f:.40f,selected=="Snow"?.60f:.52f),new Vector2(selected=="Snow"?.81f:.98f,selected=="Snow"?.84f:.82f));
        var stage=new GameObject("Interactive Cat",typeof(RectTransform));
        PurrscanUI.Place(stage,parent,new Vector2(.06f,.17f),new Vector2(.94f,.68f));
        var portrait=Portrait(stage.transform,selected,Vector2.zero,Vector2.one);
        var behavior=page.AddComponent<PurrscanCompanionInteraction>();
        behavior.Initialize(selected,portrait,stage.GetComponent<RectTransform>(),speech);
        behavior.ConfigureGuide(PurrscanRoutes.Page.Companion);
        portrait.raycastTarget=true;
        portrait.gameObject.AddComponent<PurrscanCatTouch>().companion=behavior;
        var feed=CareAction(parent,"Feed","feed logo",.06f,behavior.Feed);
        var rest=CareAction(parent,"Sleep","sleep logo",.65f,behavior.Rest);
        var play=CareAction(parent,"Play","play yarn",.355f,behavior.Play);
        behavior.playButton=play;
        behavior.feedButton=feed;behavior.sleepButton=rest;
        behavior.sleepLabel=rest.transform.Find("Action Label").GetComponent<Text>();
        behavior.careStatus=PurrscanDesign.Text(parent,"Care Status","",new Vector2(.12f,.175f),new Vector2(.88f,.22f),22,false,TextAnchor.MiddleCenter);
        behavior.moodLabel=PurrscanDesign.Text(parent,"Cat Mood","Content",new Vector2(.20f,.23f),new Vector2(.80f,.27f),22,true,TextAnchor.MiddleCenter);
        behavior.moodLabel.color=PurrscanUI.Muted;

        var overlay=PurrscanUI.Panel(parent,"Cat Selection Overlay",Vector2.zero,Vector2.one,new Color(0,0,0,.55f));
        var panel=PurrscanDesign.Card(overlay.transform,"Choose Cat Panel",new Vector2(.06f,.08f),new Vector2(.94f,.90f));
        panel.GetComponent<Image>().color=Color.clear;
        var pickerBackground=PurrscanDesign.Icon(panel.transform,"cat-picker-panel",Vector2.zero,Vector2.one);
        // Stretch the frame with the dialog so it encloses every card on tall screens.
        Object.Destroy(pickerBackground.GetComponent<AspectRatioFitter>());
        var backgroundRect=pickerBackground.rectTransform;
        backgroundRect.anchorMin=Vector2.zero;backgroundRect.anchorMax=Vector2.one;
        backgroundRect.offsetMin=backgroundRect.offsetMax=Vector2.zero;
        PurrscanDesign.Icon(panel.transform,"choose-cat-title",new Vector2(.18f,.88f),new Vector2(.81f,.98f));
        var close=PurrscanUI.Button(panel.transform,"Close Cat Picker","",new Vector2(.82f,.89f),new Vector2(.98f,.98f),()=>overlay.SetActive(false),false);
        close.GetComponent<Image>().color=Color.clear;
        PurrscanDesign.Icon(close.transform,"close-cat-picker",new Vector2(.10f,.10f),new Vector2(.90f,.90f));
        PurrscanDesign.Text(panel.transform,"Picker Hint","Tap a cat to make it your companion.",new Vector2(.06f,.82f),new Vector2(.94f,.89f),21).color=PurrscanUI.Muted;
        for(int i=0;i<Names.Length;i++)
        {
            string cat=Names[i];float left=i%2==0?.06f:.52f;float top=.80f-(i/2)*.245f;
            var card=PurrscanUI.Button(panel.transform,"Select "+cat,"",new Vector2(left,top-.22f),new Vector2(left+.42f,top),()=>
            {
                PlayerPrefs.SetString(SelectionKey,cat);PlayerPrefs.Save();
                PurrscanRoutes.Go(PurrscanRoutes.Page.Companion);
            },false);
            if(cat==selected)card.GetComponent<Image>().color=new Color(1,.84f,.67f);
            Portrait(card.transform,cat,new Vector2(.06f,.23f),new Vector2(.94f,.96f));
            PurrscanDesign.Text(card.transform,"Cat Name",cat,new Vector2(.04f,.02f),new Vector2(.96f,.25f),25,true,TextAnchor.MiddleCenter);
            if(cat==selected)PurrscanDesign.Text(card.transform,"Selected Badge","Selected",new Vector2(.02f,.81f),new Vector2(.98f,.99f),16,true,TextAnchor.MiddleCenter).color=PurrscanUI.Ink;
        }
        overlay.SetActive(false);
        switchButton.onClick.AddListener(()=>overlay.SetActive(true));
    }

    static Button CareAction(Transform parent,string label,string icon,float x,UnityEngine.Events.UnityAction action)
    {
        var button=PurrscanUI.Button(parent,label+" Cat","",new Vector2(x,.025f),new Vector2(x+.29f,.17f),action,false);
        button.GetComponent<Image>().color=Color.clear;
        PurrscanDesign.Icon(button.transform,icon,new Vector2(.1f,.26f),new Vector2(.9f,1));
        PurrscanDesign.Text(button.transform,"Action Label",label,new Vector2(0,0),new Vector2(1,.27f),25,false,TextAnchor.MiddleCenter);
        return button;
    }

    public static Text ChatBubble(Transform parent,bool compact,Vector2 min,Vector2 max)
    {
        var bubble=new GameObject("Cat Chat Bubble",typeof(RectTransform),typeof(RawImage));
        PurrscanUI.Place(bubble,parent,min,max);
        var art=bubble.GetComponent<RawImage>();
        art.texture=Resources.Load<Texture2D>("CompanionUI/bubble-soft");
        art.raycastTarget=false;
        // Mirror only the artwork: the outlined tail now points down toward the cat's head.
        art.uvRect=new Rect(0,0,1,1);
        // Each PNG has different internal padding; keep the text inside its white area.
        var speech=PurrscanDesign.Text(bubble.transform,"Cat Speech","Psst... a little head scratch?",new Vector2(.13f,.35f),new Vector2(.87f,.78f),compact?23:28,false,TextAnchor.MiddleCenter);
        speech.font=Resources.Load<Font>("Fonts/Gocake")??PurrscanUI.BodyFont;
        speech.color=new Color(.19f,.13f,.10f);
        speech.resizeTextForBestFit=true;speech.resizeTextMinSize=compact?18:22;speech.resizeTextMaxSize=compact?23:28;
        return speech;
    }
}
