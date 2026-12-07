using UnityEngine;
using UnityEngine.UI;

public static class PurrscanDexProfile
{
    public static void Show(Canvas canvas,string id,string status=null)
    {
        var info=BreedCatalog.Get(id);if(info==null)return;
        var root=PurrscanUI.Content(canvas);var old=root.Find("Dex Profile");
        if(old){old.name="Closing profile";old.gameObject.SetActive(false);Object.Destroy(old.gameObject);}
        var page=PurrscanDesign.Page(canvas,"Dex Profile",true);var owned=page.AddComponent<PurrscanOwnedTextures>();
        var content=PurrscanUI.Scroll(page.transform,Vector2.zero,Vector2.one,1740);
        var hero=PurrscanDesign.Card(content,"Portrait Hero",Vector2.zero,Vector2.one,PurrscanUI.Orange);PurrscanDesign.Top(hero.GetComponent<RectTransform>(),0,490,0);
        PurrscanDesign.Cover(hero.transform,BreedCatalog.Photo(id),Vector2.zero,Vector2.one);
        var back=PurrscanUI.Button(hero.transform,"Back","",new Vector2(.035f,.84f),new Vector2(.14f,.975f),()=>Object.Destroy(page),false);
        PurrscanDesign.Vector(back.transform,PurrscanVectorIcon.Kind.Arrow,new Vector2(.20f,.16f),new Vector2(.80f,.84f),PurrscanUI.Ink);
        int number=System.Array.FindIndex(BreedCatalog.All,x=>x.id==id)+1;
        var index=PurrscanDesign.Card(hero.transform,"Index",new Vector2(.80f,.86f),new Vector2(.96f,.96f),PurrscanUI.Cream);
        PurrscanDesign.Text(index.transform,"Index Text","#"+number.ToString("D2"),Vector2.zero,Vector2.one,24,true,TextAnchor.MiddleCenter);
        var nameplate=PurrscanDesign.Card(hero.transform,"Nameplate",new Vector2(.07f,.025f),new Vector2(.93f,.18f),PurrscanUI.Cream);
        var name=PurrscanDesign.Text(nameplate.transform,"Breed Name",info.name,Vector2.zero,Vector2.one,37,true,TextAnchor.MiddleCenter);name.font=PurrscanUI.TitleFont;name.resizeTextForBestFit=true;name.resizeTextMinSize=26;name.resizeTextMaxSize=37;
        var entry=CatDexStore.Get(id);bool discovered=entry!=null;
        var section=PurrscanDesign.Text(content,"Profile Section",status??"BREED PROFILE",Vector2.zero,Vector2.one,22,true);PurrscanDesign.Top(section.rectTransform,516,42);section.color=status!=null&&status.StartsWith("Could not")?new Color(.75f,.18f,.10f):PurrscanUI.Orange;
        var traits=PurrscanDesign.Card(content,"Breed Traits",Vector2.zero,Vector2.one);PurrscanDesign.Top(traits.GetComponent<RectTransform>(),568,305,32);
        var rarity=PurrscanDesign.Card(traits.transform,"Rarity",new Vector2(.69f,.80f),new Vector2(.94f,.93f),PurrscanUI.Muted);
        PurrscanDesign.Text(rarity.transform,"Rarity Label",info.rarity.ToUpperInvariant(),Vector2.zero,Vector2.one,18,true,TextAnchor.MiddleCenter).color=Color.white;
        PurrscanDesign.Text(traits.transform,"Collection State",discovered?"DISCOVERED":"NOT DISCOVERED",new Vector2(.06f,.79f),new Vector2(.69f,.96f),20,true).color=PurrscanUI.Orange;
        PurrscanDesign.Text(traits.transform,"Activity Label","ACTIVITY",new Vector2(.06f,.59f),new Vector2(.35f,.76f),17,true).color=PurrscanUI.Muted;
        PurrscanDesign.Text(traits.transform,"Activity Value",info.activity,new Vector2(.35f,.59f),new Vector2(.94f,.76f),25,true,TextAnchor.MiddleRight);
        var track=PurrscanDesign.Card(traits.transform,"Activity Track",new Vector2(.06f,.53f),new Vector2(.94f,.56f),new Color(.91f,.83f,.65f));
        string activity=(info.activity??"").ToLowerInvariant();float level=activity.Contains("very")||activity.Contains("high")?.94f:activity.Contains("active")?.72f:activity.Contains("low")||activity.Contains("calm")?.30f:.5f;
        PurrscanDesign.Card(track.transform,"Activity Fill",Vector2.zero,new Vector2(level,1),PurrscanUI.Orange);
        PurrscanDesign.Text(traits.transform,"Life Label","LIFE EXPECTANCY",new Vector2(.06f,.34f),new Vector2(.51f,.48f),17,true).color=PurrscanUI.Muted;
        PurrscanDesign.Text(traits.transform,"Life Value",info.lifespan,new Vector2(.51f,.31f),new Vector2(.94f,.50f),24,true,TextAnchor.MiddleRight);
        var chip=PurrscanDesign.Card(traits.transform,"Temperament Chip",new Vector2(.055f,.07f),new Vector2(.945f,.27f),PurrscanUI.Background);
        PurrscanDesign.Text(chip.transform,"Temperament",info.temperament,new Vector2(.05f,.05f),new Vector2(.95f,.95f),24,true);
        var note=PurrscanDesign.Text(content,"Trait Note","Breed tendencies • Rarity is a collection-game tier",Vector2.zero,Vector2.one,18);PurrscanDesign.Top(note.rectTransform,885,36);note.color=PurrscanUI.Muted;
        var captured=PurrscanDesign.Text(content,"Captured Heading","CAPTURED HERE",Vector2.zero,Vector2.one,22,true);PurrscanDesign.Top(captured.rectTransform,944,42);captured.color=PurrscanUI.Orange;
        var album=PurrscanDesign.Card(content,"Your Captures",Vector2.zero,Vector2.one);PurrscanDesign.Top(album.GetComponent<RectTransform>(),998,285,32);
        var photos=CatDexStore.GetPhotos(entry);
        if(discovered&&photos.Count>0)
        {
            PurrscanDesign.Text(album.transform,"Album Count",photos.Count+" saved "+(photos.Count==1?"memory":"memories"),new Vector2(.05f,.77f),new Vector2(.95f,.96f),26,true);
            int count=Mathf.Min(3,photos.Count);
            for(int i=0;i<count;i++)
            {
                var photo=CatDexStore.LoadPhoto(photos[photos.Count-1-i],384);if(!photo)continue;owned.images.Add(photo);
                PurrscanDesign.Cover(album.transform,photo,new Vector2(.05f+i*.305f,.16f),new Vector2(.335f+i*.305f,.73f));
            }
            var button=album.AddComponent<Button>();button.targetGraphic=album.GetComponent<Image>();button.onClick.AddListener(()=>PurrscanViews.BreedGallery(canvas,id));album.AddComponent<PurrscanButtonMotion>();
            PurrscanDesign.Text(album.transform,"Album Hint","Tap to see your photo collection  >",new Vector2(.05f,.01f),new Vector2(.95f,.15f),19).color=PurrscanUI.Muted;
        }
        else
        {
            PurrscanDesign.Text(album.transform,"Locked Note","A little space for your discoveries",new Vector2(.07f,.62f),new Vector2(.93f,.90f),27,true);
            PurrscanDesign.Text(album.transform,"Unlock Rule","Capture this breed and confirm the result\nto unlock it and start your photo collection.",new Vector2(.07f,.32f),new Vector2(.93f,.63f),23).color=PurrscanUI.Muted;
            PurrscanUI.Button(album.transform,"Discover Breed","Scan to discover",new Vector2(.07f,.07f),new Vector2(.93f,.28f),()=>PurrscanRoutes.Go(PurrscanRoutes.Page.Camera));
        }
        var about=PurrscanDesign.Card(content,"At a Glance",Vector2.zero,Vector2.one);PurrscanDesign.Top(about.GetComponent<RectTransform>(),1305,240,32);
        PurrscanDesign.Text(about.transform,"About Heading","A little about this breed",new Vector2(.06f,.67f),new Vector2(.94f,.94f),29,true);
        PurrscanDesign.Text(about.transform,"About Text",info.description,new Vector2(.06f,.13f),new Vector2(.94f,.69f),25);
        var guide=PurrscanUI.Button(content,"Read Breed Guide","Full breed profile & care guide",Vector2.zero,Vector2.one,()=>PurrscanViews.Details(canvas,id,BreedCatalog.Photo(id),status??(discovered?"Discovered in your CatDex":"Breed reference • not discovered yet")),false);PurrscanDesign.Top(guide.GetComponent<RectTransform>(),1570,94,32);
        var caption=PurrscanDesign.Text(content,"Photo Reference Note","Hero image: breed reference • Your own photos appear in Captured Here",Vector2.zero,Vector2.one,17);PurrscanDesign.Top(caption.rectTransform,1680,42,34);caption.color=PurrscanUI.Muted;
        var nav=root.Find("Bottom Navigation");if(nav)nav.SetAsLastSibling();
    }
}
