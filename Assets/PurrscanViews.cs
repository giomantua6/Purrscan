using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PurrscanOwnedTextures : MonoBehaviour
{
    public readonly List<Texture2D> images=new List<Texture2D>();
    void OnDestroy(){foreach(var image in images)if(image)Destroy(image);}
}
public static class PurrscanViews
{
    class ProfileLayout
    {
        public RectTransform content;public float y=14;float width;
        public ProfileLayout(RectTransform parent){content=parent;Canvas.ForceUpdateCanvases();width=Mathf.Max(300,parent.rect.width-64);}
        void Top(RectTransform rt,float top,float height,float inset=32)
        {
            rt.anchorMin=new Vector2(0,1);rt.anchorMax=Vector2.one;rt.pivot=new Vector2(.5f,1);rt.sizeDelta=new Vector2(-2*inset,height);rt.anchoredPosition=new Vector2(0,-top);
        }
        float Height(string text,int size,float innerWidth,Font font=null)
        {
            var settings=new TextGenerationSettings{font=font?font:PurrscanUI.BodyFont,fontSize=size,lineSpacing=1.15f,scaleFactor=1,textAnchor=TextAnchor.UpperLeft,horizontalOverflow=HorizontalWrapMode.Wrap,verticalOverflow=VerticalWrapMode.Overflow,generationExtents=new Vector2(innerWidth,0),richText=false};
            return Mathf.Ceil(new TextGenerator().GetPreferredHeight(text??"",settings))+8;
        }
        public Text Text(string name,string value,int size=27,Color? color=null,bool bold=false)
        {
            float h=Height(value,size,width,PurrscanUI.IsTitle(name)?PurrscanUI.TitleFont:PurrscanUI.BodyFont);var t=PurrscanUI.Label(content,name,value,Vector2.zero,Vector2.one,size,TextAnchor.UpperLeft);t.lineSpacing=1.15f;t.supportRichText=false;if(color.HasValue)t.color=color.Value;if(bold)t.fontStyle=FontStyle.Normal;
            Top(t.rectTransform,y,h);y+=h+14;return t;
        }
        public void Section(string title,string value)
        {
            if(string.IsNullOrWhiteSpace(value))return;y+=10;Highlight(title,value);
        }
        public void Photo(Texture image)
        {
            var raw=PurrscanUI.Photo(content,image,Vector2.zero,Vector2.one);Top(raw.transform.parent.GetComponent<RectTransform>(),y,340);y+=358;
        }
        public void Facts(string labelA,string a,string labelB,string b)
        {
            var row=new GameObject(labelA+" and "+labelB,typeof(RectTransform));row.transform.SetParent(content,false);Top(row.GetComponent<RectTransform>(),y,156);
            Fact(row.transform,labelA,a,new Vector2(0,0),new Vector2(.48f,1));Fact(row.transform,labelB,b,new Vector2(.52f,0),Vector2.one);y+=172;
        }
        void Fact(Transform parent,string label,string value,Vector2 min,Vector2 max)
        {
            var card=PurrscanUI.Panel(parent,label+" Card",min,max,PurrscanUI.Cream);PurrscanUI.Round(card);
            PurrscanUI.Label(card.transform,"Caption",label.ToUpperInvariant(),new Vector2(.08f,.67f),new Vector2(.92f,.91f),19,TextAnchor.UpperLeft).color=PurrscanUI.Muted;
            var text=PurrscanUI.Label(card.transform,"Value",string.IsNullOrEmpty(value)?"See breed source":value,new Vector2(.08f,.08f),new Vector2(.92f,.64f),26,TextAnchor.UpperLeft);text.resizeTextForBestFit=true;text.resizeTextMinSize=18;text.resizeTextMaxSize=26;
        }
        public void Highlight(string title,string value)
        {
            float h=Height(value,27,width-48)+96;var card=PurrscanUI.Panel(content,title,Vector2.zero,Vector2.one,PurrscanUI.Cream);PurrscanUI.Round(card);Top(card.GetComponent<RectTransform>(),y,h);
            var label=PurrscanUI.Label(card.transform,"Heading",title,Vector2.zero,Vector2.one,26,TextAnchor.UpperLeft);label.fontStyle=FontStyle.Normal;label.color=PurrscanUI.Orange;
            label.rectTransform.anchorMin=new Vector2(0,1);label.rectTransform.anchorMax=Vector2.one;label.rectTransform.pivot=new Vector2(.5f,1);label.rectTransform.sizeDelta=new Vector2(-48,40);label.rectTransform.anchoredPosition=new Vector2(0,-22);
            var body=PurrscanUI.Label(card.transform,"Text",value,Vector2.zero,Vector2.one,27,TextAnchor.UpperLeft);body.lineSpacing=1.15f;body.rectTransform.offsetMin=new Vector2(24,16);body.rectTransform.offsetMax=new Vector2(-24,-70);y+=h+20;
        }
        public void Finish(){content.sizeDelta=new Vector2(0,y+28);}
    }

    public static void Details(Canvas canvas,string id,Texture2D photo,string status,Action retry=null,bool ownPhoto=false)
    {
        var info=BreedCatalog.Get(id);if(info==null)return;
        var root=PurrscanUI.Content(canvas);
        var existing=root.Find("Breed Details");if(existing)UnityEngine.Object.Destroy(existing.gameObject);
        var page=PurrscanUI.Panel(root,"Breed Details",new Vector2(0,.11f),Vector2.one,Color.white);
        if(ownPhoto && photo)page.AddComponent<PurrscanOwnedTextures>().images.Add(photo);
        PurrscanUI.Button(page.transform,"Back","Back",new Vector2(.04f,.92f),new Vector2(.23f,.985f),()=>UnityEngine.Object.Destroy(page),false);
        PurrscanUI.Label(page.transform,"Eyebrow","PURRSCAN / CAT PROFILE",new Vector2(.27f,.925f),new Vector2(.96f,.98f),21).color=PurrscanUI.Orange;
        var content=PurrscanUI.Scroll(page.transform,new Vector2(.015f,.16f),new Vector2(.985f,.91f),1800);
        var layout=new ProfileLayout(content);
        layout.Text("Breed Name",info.name,48);
        layout.Text("Profile Rarity",(info.rarity??"Common").ToUpperInvariant()+" / BREED GUIDE",20,PurrscanUI.Orange);
        var reference=BreedCatalog.Photo(id);
        layout.Photo(reference?reference:photo);
        layout.Text("Photo Caption",reference?"BREED REFERENCE PHOTO":"YOUR CONFIRMED PHOTO",18,PurrscanUI.Muted);
        layout.Highlight("Your discovery",status);
        layout.Section("Meet the "+info.name,info.description);
        layout.Text("Quick Facts Heading","Quick facts",35);
        layout.Facts("Temperament",info.temperament,"Activity",info.activity);
        layout.Facts("Adult size",info.size,"Life expectancy",info.lifespan);
        if(!string.IsNullOrEmpty(info.femaleWeight)||!string.IsNullOrEmpty(info.maleWeight))
            layout.Facts("Adult female weight",info.femaleWeight,"Adult male weight",info.maleWeight);
        layout.Section("Look & coat",info.characteristics??info.appearance);
        layout.Section("Colors & patterns",info.colors);
        if(!string.IsNullOrEmpty(info.about) && !info.about.StartsWith(info.description??""))layout.Section("More about this breed",info.about);
        layout.Section("Daily care checklist","Keep fresh water available and follow an appropriate feeding routine. Offer daily play, scratching surfaces and places to climb or explore. Keep litter trays clean and provide a quiet place to rest.");
        layout.Section("Coat & comfort","Check your cat's coat regularly and choose grooming tools that suit its length and texture. Build a gentle routine around what your cat tolerates, and introduce handling gradually.");
        layout.Highlight("Did you know?",info.didYouKnow);
        layout.Facts("Similar breeds",info.similar,"Different in style",info.contrast);
        layout.Section("Understanding this profile","Breed traits describe tendencies, so your cat may behave differently. Weight and lifespan are estimates. A photo suggests a possible breed and cannot prove ancestry.");
        layout.Section("Your photo collection","Each new confirmed camera capture is saved under this breed in CatDex. Open the breed's gallery to see your own photos; uploads can explore the guide but do not unlock entries.");
        layout.Finish();
        var footer=PurrscanUI.Panel(page.transform,"Profile Actions",Vector2.zero,new Vector2(1,.15f),PurrscanUI.Cream);
        var camera=UnityEngine.Object.FindAnyObjectByType<PurrscanCamera>();
        if(retry!=null)
        {
            PurrscanUI.Button(footer.transform,"Retake Scan","Camera",new Vector2(.05f,.43f),new Vector2(.48f,.94f),()=>{UnityEngine.Object.Destroy(page);retry();});
            PurrscanUI.Button(footer.transform,"Profile CatDex","CatDex",new Vector2(.52f,.43f),new Vector2(.95f,.94f),()=>{if(camera)camera.OpenCatDexTab();else{UnityEngine.Object.Destroy(page);CatDex(canvas);}},false);
        }
        else PurrscanUI.Button(footer.transform,"Back to CatDex",root.Find("Breed Gallery")?"Back to photos":"Back to CatDex",new Vector2(.05f,.43f),new Vector2(.95f,.94f),()=>UnityEngine.Object.Destroy(page));
        PurrscanUI.Button(footer.transform,"Breed Source","Read the breed source",new Vector2(.14f,.06f),new Vector2(.86f,.34f),()=>Application.OpenURL(info.source),false);
        PurrscanMotion.Reveal(page);
        var nav=root.Find("Bottom Navigation");if(nav)nav.SetAsLastSibling();
    }
    static Color RarityTint(string rarity)
    {
        switch(rarity){case "Legendary":return new Color(.76f,.32f,.02f);case "Epic":return new Color(.82f,.28f,.12f);case "Rare":return PurrscanUI.Orange;case "Uncommon":return new Color(.65f,.39f,.20f);default:return new Color(.48f,.43f,.40f);}
    }
    public static void CatDex(Canvas canvas){PurrscanAppUI.CatDex(canvas);}

    static GameObject CollectionPage(Canvas canvas,string name)
    {
        var root=PurrscanUI.Content(canvas);
        var page=PurrscanUI.Panel(root,name,new Vector2(0,.11f),Vector2.one,Color.white);
        var nav=root.Find("Bottom Navigation");if(nav)nav.SetAsLastSibling();
        return page;
    }
    public static void BreedGallery(Canvas canvas,string id)
    {
        var info=BreedCatalog.Get(id);var entry=CatDexStore.Get(id);if(info==null||entry==null)return;
        var root=PurrscanUI.Content(canvas);if(root.Find("Breed Gallery"))return;
        var page=CollectionPage(canvas,"Breed Gallery");
        var owned=page.AddComponent<PurrscanOwnedTextures>();
        PurrscanUI.Button(page.transform,"Back to Collection","Back",new Vector2(.04f,.91f),new Vector2(.24f,.985f),()=>UnityEngine.Object.Destroy(page),false);
        PurrscanUI.Label(page.transform,"Heading",info.name,new Vector2(.27f,.91f),new Vector2(.96f,.985f),36);
        var photos=CatDexStore.GetPhotos(entry);
        PurrscanUI.Label(page.transform,"Photo Count",photos.Count+" saved "+(photos.Count==1?"photo":"photos"),new Vector2(.06f,.845f),new Vector2(.94f,.90f),25).color=PurrscanUI.Orange;
        PurrscanUI.Button(page.transform,"Breed Guide","About this breed",new Vector2(.06f,.755f),new Vector2(.94f,.83f),()=>{
            Details(canvas,id,BreedCatalog.Photo(id),"BREED REFERENCE PHOTO");
            var details=root.Find("Breed Details");if(details){details.GetComponent<RectTransform>().anchorMin=new Vector2(0,.11f);var back=details.Find("Profile Actions/Back to CatDex/Label");if(back)back.GetComponent<Text>().text="Back to photos";}
            var nav=root.Find("Bottom Navigation");if(nav)nav.SetAsLastSibling();
        },false);
        var content=PurrscanUI.Scroll(page.transform,new Vector2(.035f,.04f),new Vector2(.965f,.73f),800);
        var grid=content.gameObject.AddComponent<GridLayoutGroup>();
        grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=2;
        grid.spacing=new Vector2(18,18);grid.padding=new RectOffset(12,12,12,12);
        var responsive=content.gameObject.AddComponent<PurrscanDexGrid>();responsive.itemCount=photos.Count;
        for(int i=photos.Count-1;i>=0;i--)
        {
            var photo=photos[i];
            var card=PurrscanUI.Panel(content,"Saved Capture "+i,Vector2.zero,Vector2.one,PurrscanUI.Cream);PurrscanUI.Round(card);
            var image=CatDexStore.LoadPhoto(photo,512);if(image)owned.images.Add(image);
            if(image)PurrscanUI.Photo(card.transform,image,new Vector2(.04f,.22f),new Vector2(.96f,.96f));
            else PurrscanUI.Label(card.transform,"Missing Photo","Photo unavailable",new Vector2(.04f,.22f),new Vector2(.96f,.96f),22);
            string date="Camera capture";DateTime captured;
            if(DateTime.TryParse(photo.capturedUtc,null,System.Globalization.DateTimeStyles.RoundtripKind,out captured))date=captured.ToLocalTime().ToString("MMM d, yyyy");
            PurrscanUI.Label(card.transform,"Capture Date",date,new Vector2(.03f,.03f),new Vector2(.97f,.20f),19);
            var button=card.AddComponent<Button>();button.targetGraphic=card.GetComponent<Image>();
            button.onClick.AddListener(()=>SavedPhoto(canvas,id,photo));
        }
        if(photos.Count==0)PurrscanUI.Label(page.transform,"Empty Gallery","Capture and confirm a cat to save its photo here.",new Vector2(.08f,.35f),new Vector2(.92f,.65f),27);
        Canvas.ForceUpdateCanvases();responsive.Refresh();
    }
    static void SavedPhoto(Canvas canvas,string id,CatDexStore.Photo photo)
    {
        var root=PurrscanUI.Content(canvas);if(root.Find("Saved Photo"))return;
        var page=CollectionPage(canvas,"Saved Photo");
        var image=CatDexStore.LoadPhoto(photo);if(image)page.AddComponent<PurrscanOwnedTextures>().images.Add(image);
        PurrscanUI.Button(page.transform,"Back to Gallery","Back",new Vector2(.04f,.91f),new Vector2(.24f,.985f),()=>UnityEngine.Object.Destroy(page),false);
        PurrscanUI.Label(page.transform,"Heading",BreedCatalog.Get(id).name,new Vector2(.27f,.91f),new Vector2(.96f,.985f),36);
        PurrscanUI.Label(page.transform,"Photo Caption","YOUR CAMERA CAPTURE",new Vector2(.06f,.83f),new Vector2(.94f,.90f),23).color=PurrscanUI.Orange;
        if(image)PurrscanUI.Photo(page.transform,image,new Vector2(.04f,.06f),new Vector2(.96f,.81f));
        else PurrscanUI.Label(page.transform,"Missing Photo","This saved photo is no longer available.",new Vector2(.08f,.30f),new Vector2(.92f,.70f),27);
    }
}
