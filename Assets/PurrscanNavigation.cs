using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PurrscanRoutes
{
    public enum Page {Home,CatDex,Camera,History,Settings,Upload,Companion}
    static Page requested=Page.Home;
    static bool upload;
    public static Page ConsumePage(){var page=requested;requested=Page.Home;return page;}
    public static bool ConsumeUpload(){bool result=upload;upload=false;return result;}
    public static void Go(Page page)
    {
        var camera=Object.FindAnyObjectByType<PurrscanCamera>();
        if(camera && !camera.CanNavigate)return;
        if(page==Page.Camera||page==Page.Upload)
        {
            if(camera){if(page==Page.Upload)camera.UploadPhoto();else camera.OpenCameraTab();return;}
            upload=page==Page.Upload;SceneManager.LoadScene("SampleScene");return;
        }
        var menu=Object.FindAnyObjectByType<MenuManager>();
        if(menu){menu.ShowPage(page);return;}
        if(camera)camera.PrepareToLeave();requested=page;SceneManager.LoadScene("MainMenu");
    }
    public static Rect NavigationBounds(int index)
    {
        // Five equal destinations keep Camera centered; Settings lives on Home.
        return new Rect(index*.20f,0,.20f,1);
    }
    public static Transform Navigation(Canvas canvas,Page selected)
    {
        var root=PurrscanUI.Content(canvas);
        var old=root.Find("Bottom Navigation");if(old){old.gameObject.SetActive(false);Object.Destroy(old.gameObject);}
        var bar=PurrscanUI.Panel(root,"Bottom Navigation",Vector2.zero,new Vector2(1,.10f),PurrscanUI.Cream);
        var pages=new[]{Page.Home,Page.CatDex,Page.Camera,Page.History,Page.Companion};
        for(int i=0;i<pages.Length;i++)
        {
            var page=pages[i];var bounds=NavigationBounds(i);float width=bounds.width;float x=bounds.x;
            var button=PurrscanUI.Button(bar.transform,"Navigation "+page,"",new Vector2(x+.008f,.12f),new Vector2(x+width-.008f,.94f),()=>Go(page),false);
            button.GetComponent<Image>().color=page==selected?new Color(1,.84f,.67f):Color.clear;
            if(page==Page.Camera)button.GetComponent<Image>().color=PurrscanTheme.Night?PurrscanUI.Cream:new Color(1,.89f,.77f);
            if(page==Page.Companion)
            {
                PurrscanDesign.Icon(button.transform,"cat companion logo",new Vector2(.06f,.13f),new Vector2(.94f,.94f));
            }
            else if(page==Page.Camera||page==Page.CatDex)
                PurrscanDesign.Icon(button.transform,page==Page.Camera?"capture":"Catdex logo",new Vector2(.13f,.18f),new Vector2(.87f,.86f));
            else PurrscanDesign.Vector(button.transform,page==Page.Home?PurrscanVectorIcon.Kind.Home:page==Page.History?PurrscanVectorIcon.Kind.History:PurrscanVectorIcon.Kind.Settings,new Vector2(.20f,.25f),new Vector2(.80f,.80f),page==selected?PurrscanUI.Orange:PurrscanUI.Muted);
            foreach(RectTransform child in button.transform)if(child.name.EndsWith("Icon Box")){child.anchorMin=new Vector2(.18f,.36f);child.anchorMax=new Vector2(.82f,.95f);child.offsetMin=child.offsetMax=Vector2.zero;}
            PurrscanDesign.Text(button.transform,"Navigation Label",page==Page.CatDex?"CatDex":page.ToString(),new Vector2(.02f,.10f),new Vector2(.98f,.33f),16,false,TextAnchor.MiddleCenter);
            if(page==selected){var dot=PurrscanUI.Panel(button.transform,"Active tab",new Vector2(.44f,.02f),new Vector2(.56f,.07f),PurrscanUI.Orange);dot.GetComponent<Image>().raycastTarget=false;}
        }
        PurrscanFloatingCompanion.Show(root,selected);
        if(selected==Page.Home)PurrscanWelcomeGuide.MaybeShow(root);
        return bar.transform;
    }
}

[RequireComponent(typeof(CanvasRenderer))]
public class PurrscanVectorIcon : MaskableGraphic
{
    public enum Kind { Home,History,Settings,Arrow,Check,Search }
    public Kind kind;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var r=rectTransform.rect;float side=Mathf.Min(r.width,r.height);var origin=r.center-Vector2.one*side*.5f;
        System.Action<Vector2,Vector2> line=(a,b)=>{a=origin+a*side;b=origin+b*side;var normal=new Vector2(-(b-a).y,(b-a).x).normalized*side*.035f;int n=vh.currentVertCount;vh.AddVert(a-normal,color,Vector2.zero);vh.AddVert(a+normal,color,Vector2.zero);vh.AddVert(b+normal,color,Vector2.zero);vh.AddVert(b-normal,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);};
        System.Action<Vector2,float> circle=(center,radius)=>{for(int i=0;i<32;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;line(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius);}};
        if(kind==Kind.Home){line(new Vector2(.12f,.48f),new Vector2(.5f,.82f));line(new Vector2(.5f,.82f),new Vector2(.88f,.48f));line(new Vector2(.24f,.50f),new Vector2(.24f,.19f));line(new Vector2(.24f,.19f),new Vector2(.76f,.19f));line(new Vector2(.76f,.19f),new Vector2(.76f,.5f));line(new Vector2(.5f,.19f),new Vector2(.5f,.42f));}
        else if(kind==Kind.History){circle(new Vector2(.5f,.5f),.34f);line(new Vector2(.5f,.5f),new Vector2(.5f,.74f));line(new Vector2(.5f,.5f),new Vector2(.69f,.40f));}
        else if(kind==Kind.Settings){circle(new Vector2(.5f,.5f),.24f);circle(new Vector2(.5f,.5f),.09f);for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));line(new Vector2(.5f,.5f)+d*.27f,new Vector2(.5f,.5f)+d*.39f);}}
        else if(kind==Kind.Arrow){line(new Vector2(.65f,.80f),new Vector2(.35f,.50f));line(new Vector2(.35f,.50f),new Vector2(.65f,.20f));}
        else if(kind==Kind.Search){circle(new Vector2(.44f,.58f),.24f);line(new Vector2(.61f,.40f),new Vector2(.84f,.16f));}
        else{line(new Vector2(.18f,.49f),new Vector2(.40f,.27f));line(new Vector2(.40f,.27f),new Vector2(.82f,.75f));}
    }
}

public static class PurrscanDesign
{
    public static Text Text(Transform parent,string name,string text,Vector2 min,Vector2 max,int size=27,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
    {
        var label=PurrscanUI.Label(parent,name,text,min,max,size,align);label.font=PurrscanUI.BodyFont;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;return label;
    }
    public static RawImage Icon(Transform parent,string asset,Vector2 min,Vector2 max)
    {
        var box=new GameObject(asset+" Icon Box",typeof(RectTransform));PurrscanUI.Place(box,parent,min,max);
        var go=new GameObject(asset+" Icon",typeof(RectTransform),typeof(RawImage));PurrscanUI.Place(go,box.transform,Vector2.zero,Vector2.one);
        var raw=go.GetComponent<RawImage>();raw.texture=Resources.Load<Texture2D>("Navigation/"+asset);raw.raycastTarget=false;
        var fit=go.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=PurrscanUI.IconAspect(raw,asset);return raw;
    }
    public static void Vector(Transform parent,PurrscanVectorIcon.Kind kind,Vector2 min,Vector2 max,Color color)
    {
        if(kind==PurrscanVectorIcon.Kind.History){Icon(parent,"history logo",min,max);return;}
        if(kind==PurrscanVectorIcon.Kind.Home){Icon(parent,"menu logo",min,max);return;}
        if(kind==PurrscanVectorIcon.Kind.Settings){Icon(parent,"settings logo",min,max);return;}
        var go=new GameObject(kind+" Icon",typeof(RectTransform),typeof(CanvasRenderer),typeof(PurrscanVectorIcon));PurrscanUI.Place(go,parent,min,max);var icon=go.GetComponent<PurrscanVectorIcon>();icon.kind=kind;icon.color=color;icon.raycastTarget=false;icon.SetVerticesDirty();
    }
    public static GameObject Card(Transform parent,string name,Vector2 min,Vector2 max,Color? color=null)
    {var go=PurrscanUI.Panel(parent,name,min,max,color??PurrscanUI.Cream);PurrscanUI.Round(go);return go;}
    public static RawImage Cover(Transform parent,Texture photo,Vector2 min,Vector2 max)
    {
        var box=Card(parent,"Cover Photo",min,max);box.GetComponent<Image>().raycastTarget=false;box.AddComponent<Mask>().showMaskGraphic=true;
        var go=new GameObject("Photo",typeof(RectTransform),typeof(RawImage));PurrscanUI.Place(go,box.transform,Vector2.zero,Vector2.one);var image=go.GetComponent<RawImage>();image.texture=photo;image.raycastTarget=false;
        if(photo){var fit=go.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;fit.aspectRatio=(float)photo.width/photo.height;}return image;
    }
    public static GameObject Page(Canvas canvas,string name,bool paper=false)
    {
        var root=PurrscanUI.Content(canvas);
        var page=PurrscanUI.Panel(root,name,new Vector2(0,.10f),Vector2.one,PurrscanUI.Background);
        if(paper)PurrscanUI.Backdrop(page);
        return page;
    }
    public static void Header(Transform page,string title,string subtitle)
    {
        string artwork=title=="Your CatDex"?"title-catdex":title=="Scan History"?"title-history":title=="Settings"?"title-settings":null;
        if(artwork!=null)Icon(page,artwork,new Vector2(.06f,.90f),new Vector2(.94f,.985f));
        else Text(page,"Heading",title,new Vector2(.06f,.90f),new Vector2(.94f,.975f),44,true);
        Text(page,"Subtitle",subtitle,new Vector2(.06f,.845f),new Vector2(.94f,.905f),23).color=PurrscanUI.Muted;
    }
    public static string Date(string utc)
    {System.DateTime date;return System.DateTime.TryParse(utc,null,System.Globalization.DateTimeStyles.RoundtripKind,out date)?date.ToLocalTime().ToString("MMM d, yyyy • h:mm tt"):"Earlier discovery";}
    public static void Top(RectTransform rt,float y,float height,float inset=34)
    {rt.anchorMin=new Vector2(0,1);rt.anchorMax=Vector2.one;rt.pivot=new Vector2(.5f,1);rt.sizeDelta=new Vector2(-2*inset,height);rt.anchoredPosition=new Vector2(0,-y);}
}
