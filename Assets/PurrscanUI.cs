using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public static class PurrscanUI
{
    public static readonly Color Orange=new Color(.97f,.55f,.25f);
    public static Color Ink=>PurrscanTheme.Ink;
    public static Color Cream=>PurrscanTheme.Surface;
    public static Color Muted=>PurrscanTheme.Muted;
    public static Color Background=>PurrscanTheme.Background;
    static Font bodyFont,titleFont;
    public static Font BodyFont=>bodyFont?bodyFont:(bodyFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
    public static Font TitleFont=>titleFont?titleFont:(titleFont=Resources.Load<Font>("Fonts/Matcha Mint")??BodyFont);
    public static bool IsTitle(string name)=>name=="Brand"||name=="Heading"||name=="Title"||name=="Breed Name"||name=="Scanner Title"||name.EndsWith(" Heading");
    static Sprite rounded;
    public static Sprite Rounded
    {
        get
        {
            if(rounded)return rounded;
            var texture=new Texture2D(96,96,TextureFormat.RGBA32,false);texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
            for(int y=0;y<96;y++)for(int x=0;x<96;x++)
            {
                var p=new Vector2(x+.5f,y+.5f);var center=new Vector2(Mathf.Clamp(p.x,22,74),Mathf.Clamp(p.y,22,74));
                float alpha=Mathf.Clamp01(22.5f-Vector2.Distance(p,center));texture.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            texture.Apply();rounded=Sprite.Create(texture,new Rect(0,0,96,96),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(24,24,24,24));return rounded;
        }
    }
    public static void Round(GameObject go)
    {
        var image=go.GetComponent<Image>();image.sprite=Rounded;image.type=Image.Type.Sliced;
    }
    public static Transform Content(Canvas canvas,Color? background=null,bool migrate=false)
    {
        var responsive=canvas.GetComponent<PurrscanResponsiveCanvas>();if(!responsive)responsive=canvas.gameObject.AddComponent<PurrscanResponsiveCanvas>();
        if(background.HasValue)responsive.SetBackground(background.Value);
        if(migrate)responsive.MigrateExistingChildren();
        responsive.Refit();return responsive.Frame;
    }
    public static RectTransform Place(GameObject go,Transform parent,Vector2 min,Vector2 max)
    {
        go.transform.SetParent(parent,false);var rt=go.GetComponent<RectTransform>();rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=rt.offsetMax=Vector2.zero;return rt;
    }
    public static void Backdrop(GameObject parent)
    {
        if(parent.transform.Find("Background Photo"))return;
        var go=new GameObject("Background Photo",typeof(RectTransform),typeof(RawImage),typeof(PurrscanBackdrop));
        Place(go,parent.transform,Vector2.zero,Vector2.one);go.transform.SetAsFirstSibling();
    }
    public static GameObject Panel(Transform parent,string name,Vector2 min,Vector2 max,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));Place(go,parent,min,max);go.GetComponent<Image>().color=name=="Scroll View"?Color.clear:PurrscanTheme.PanelColor(color);
        if(name=="Breed Details"||name=="Breed Gallery"||name=="Saved Photo")Backdrop(go);
        return go;
    }
    public static Text Label(Transform parent,string name,string value,Vector2 min,Vector2 max,int size=28,TextAnchor align=TextAnchor.MiddleCenter)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Text));Place(go,parent,min,max);var t=go.GetComponent<Text>();t.font=IsTitle(name)?TitleFont:BodyFont;t.text=value;t.fontSize=size;t.color=Ink;t.alignment=align;t.raycastTarget=false;return t;
    }
    public static Button Button(Transform parent,string name,string title,Vector2 min,Vector2 max,UnityAction action,bool primary=true)
    {
        var go=Panel(parent,name,min,max,primary?Orange:Cream);Round(go);go.AddComponent<PurrscanButtonMotion>();var b=go.AddComponent<Button>();b.targetGraphic=go.GetComponent<Image>();b.onClick.AddListener(action);
        var text=Label(go.transform,"Label",title,Vector2.zero,Vector2.one,28);text.color=primary?Color.white:Ink;text.fontStyle=FontStyle.Normal;return b;
    }
    public static RawImage Photo(Transform parent,Texture image,Vector2 min,Vector2 max)
    {
        var box=Panel(parent,"Photo Frame",min,max,Cream);box.GetComponent<Image>().raycastTarget=false;Round(box);box.AddComponent<Mask>().showMaskGraphic=true;
        var go=new GameObject("Cat Photo",typeof(RectTransform),typeof(RawImage));Place(go,box.transform,Vector2.zero,Vector2.one);
        var raw=go.GetComponent<RawImage>();raw.texture=image;raw.raycastTarget=false;
        if(image){var fit=go.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=(float)image.width/image.height;}
        return raw;
    }
    [System.Serializable] class LogoDisplay {public float x,y,width,height,aspect;}
    public static float IconAspect(RawImage raw,string assetName)
    {
        float aspect=raw.texture?(float)raw.texture.width/raw.texture.height:1;
        var json=Resources.Load<TextAsset>("Navigation/"+assetName+"Display");
        if(json){var crop=JsonUtility.FromJson<LogoDisplay>(json.text);raw.uvRect=new Rect(crop.x,crop.y,crop.width,crop.height);aspect=crop.aspect;}
        return aspect;
    }
    public static RawImage Logo(Transform parent,Vector2 min,Vector2 max)
    {
        var box=new GameObject("Logo Container",typeof(RectTransform));Place(box,parent,min,max);
        var go=new GameObject("Purrscan Logo",typeof(RectTransform),typeof(RawImage));Place(go,box.transform,Vector2.zero,Vector2.one);
        var raw=go.GetComponent<RawImage>();raw.texture=Resources.Load<Texture2D>("Brand/logo");raw.raycastTarget=false;
        if(raw.texture)
        {
            float aspect=(float)raw.texture.width/raw.texture.height;var asset=Resources.Load<TextAsset>("Brand/logoDisplay");
            if(asset){var crop=JsonUtility.FromJson<LogoDisplay>(asset.text);raw.uvRect=new Rect(crop.x,crop.y,crop.width,crop.height);aspect=crop.aspect;}
            var fit=go.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=aspect;
        }
        return raw;
    }
    public static RectTransform Scroll(Transform parent,Vector2 min,Vector2 max,float height)
    {
        var view=Panel(parent,"Scroll View",min,max,Color.white);view.AddComponent<RectMask2D>();var scroll=view.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.decelerationRate=.10f;scroll.scrollSensitivity=32;scroll.movementType=ScrollRect.MovementType.Clamped;
        var go=new GameObject("Content",typeof(RectTransform));var rt=Place(go,view.transform,new Vector2(0,1),Vector2.one);rt.pivot=new Vector2(.5f,1);rt.sizeDelta=new Vector2(0,height);scroll.viewport=view.GetComponent<RectTransform>();scroll.content=rt;return rt;
    }
}
