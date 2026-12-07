using System;
using UnityEngine;
using UnityEngine.UI;

public static class PurrscanAppUI
{
    public static void Home(Canvas canvas)
    {
        var page=PurrscanDesign.Page(canvas,"Purrscan Home");
        var greeting=PurrscanDesign.Text(page.transform,"Greeting","Hello, "+(PurrscanPreferences.HasUserName?PurrscanPreferences.UserName:"cat explorer"),new Vector2(.06f,.925f),new Vector2(.81f,.985f),39,true);
        greeting.font=Resources.Load<Font>("Fonts/Super Waffles")??PurrscanUI.TitleFont;
        greeting.fontStyle=FontStyle.Normal;
        greeting.resizeTextForBestFit=true;greeting.resizeTextMinSize=23;greeting.resizeTextMaxSize=39;
        PurrscanDesign.Text(page.transform,"Tagline","Little paws. New discoveries.",new Vector2(.06f,.878f),new Vector2(.82f,.93f),24).color=PurrscanUI.Muted;
        PurrscanUI.Logo(page.transform,new Vector2(.82f,.91f),new Vector2(.96f,.99f));
        var hero=PurrscanDesign.Card(page.transform,"Discovery Hero",new Vector2(.06f,.64f),new Vector2(.94f,.855f),PurrscanUI.Orange);
        HomeCardBorder(hero);
        PurrscanDesign.Text(hero.transform,"Eyebrow","YOUR CAT JOURNAL",new Vector2(.07f,.77f),new Vector2(.61f,.94f),17,true).color=Color.white;
        PurrscanDesign.Text(hero.transform,"Hero Title","A new cat.\nA new discovery.",new Vector2(.07f,.32f),new Vector2(.62f,.78f),34,true).color=Color.white;
        PurrscanDesign.Cover(hero.transform,Resources.Load<Texture2D>("Brand/cat photo menu logo"),new Vector2(.65f,.10f),new Vector2(.96f,.90f));
        var scan=PurrscanUI.Button(hero.transform,"Hero Scan","",new Vector2(.06f,.065f),new Vector2(.60f,.305f),()=>PurrscanRoutes.Go(PurrscanRoutes.Page.Camera),false);
        scan.GetComponent<Image>().color=Color.clear;
        PurrscanDesign.Icon(scan.transform,"scan-cat-button",Vector2.zero,Vector2.one);
        PurrscanDesign.Text(page.transform,"Explore Heading","What would you like to do?",new Vector2(.06f,.565f),new Vector2(.94f,.625f),30,true);
        ActionCard(page.transform,"Scan Cat","Open camera and\ndiscover cats","Camera logo",null,new Vector2(.06f,.39f),new Vector2(.48f,.55f),PurrscanRoutes.Page.Camera);
        ActionCard(page.transform,"Upload Image","Identify cats\nfrom gallery","upload image",null,new Vector2(.52f,.39f),new Vector2(.94f,.55f),PurrscanRoutes.Page.Upload);
        ActionCard(page.transform,"CatDex","Explore discovered\nbreeds","Catdex logo",null,new Vector2(.06f,.205f),new Vector2(.48f,.37f),PurrscanRoutes.Page.CatDex);
        ActionCard(page.transform,"Scan History","View previous\nscans",null,PurrscanVectorIcon.Kind.History,new Vector2(.52f,.205f),new Vector2(.94f,.37f),PurrscanRoutes.Page.History);
        var settings=PurrscanUI.Button(page.transform,"Settings Shortcut","",new Vector2(.06f,.085f),new Vector2(.94f,.18f),()=>PurrscanRoutes.Go(PurrscanRoutes.Page.Settings),false);
        HomeCardBorder(settings.gameObject);
        PurrscanDesign.Vector(settings.transform,PurrscanVectorIcon.Kind.Settings,new Vector2(.035f,.22f),new Vector2(.14f,.78f),PurrscanUI.Orange);
        PurrscanDesign.Text(settings.transform,"Settings Title","Settings",new Vector2(.19f,.48f),new Vector2(.87f,.88f),27,true);
        PurrscanDesign.Text(settings.transform,"Settings Subtitle","Preferences, privacy and about",new Vector2(.19f,.12f),new Vector2(.90f,.52f),21).color=PurrscanUI.Muted;
        PurrscanDesign.Text(settings.transform,"Open Settings",">",new Vector2(.89f,.20f),new Vector2(.97f,.80f),32);
        PurrscanDesign.Text(page.transform,"Collection Summary",CatDexStore.Count+" / "+BreedCatalog.All.Length+" breeds discovered  •  "+PurrscanHistory.All().Count+" recent scans",new Vector2(.06f,.015f),new Vector2(.94f,.065f),21,false,TextAnchor.MiddleCenter).color=PurrscanUI.Muted;
    }
    static void ActionCard(Transform parent,string title,string detail,string icon,PurrscanVectorIcon.Kind? vector,Vector2 min,Vector2 max,PurrscanRoutes.Page route)
    {
        var card=PurrscanUI.Button(parent,title,"",min,max,()=>PurrscanRoutes.Go(route),false);
        HomeCardBorder(card.gameObject);
        if(icon!=null)PurrscanDesign.Icon(card.transform,icon,new Vector2(.08f,.66f),new Vector2(.30f,.94f));
        else PurrscanDesign.Vector(card.transform,vector.Value,new Vector2(.08f,.66f),new Vector2(.30f,.94f),PurrscanUI.Orange);
        PurrscanDesign.Text(card.transform,"Action Title",title,new Vector2(.09f,.38f),new Vector2(.96f,.65f),28,true);
        PurrscanDesign.Text(card.transform,"Action Detail",detail,new Vector2(.09f,.06f),new Vector2(.96f,.39f),21).color=PurrscanUI.Muted;
    }
    static void HomeCardBorder(GameObject card)
    {
        var border=card.AddComponent<Outline>();
        border.effectColor=Color.black;
        border.effectDistance=new Vector2(4,-4);
        border.useGraphicAlpha=true;
    }
    public static void CatDex(Canvas canvas)
    {
        var root=PurrscanUI.Content(canvas);if(root.Find("CatDex"))return;
        var page=PurrscanDesign.Page(canvas,"CatDex",true);
        PurrscanDesign.Header(page.transform,"Your CatDex",CatDexStore.Count+" of "+BreedCatalog.All.Length+" breeds discovered");
        var track=PurrscanDesign.Card(page.transform,"Discovery Progress",new Vector2(.06f,.817f),new Vector2(.94f,.831f),new Color(.90f,.84f,.73f));
        PurrscanDesign.Card(track.transform,"Progress",Vector2.zero,new Vector2(Mathf.Max(.005f,(float)CatDexStore.Count/BreedCatalog.All.Length),1),PurrscanUI.Orange).GetComponent<Image>().raycastTarget=false;
        var search=PurrscanDesign.Card(page.transform,"Breed Search",new Vector2(.06f,.722f),new Vector2(.94f,.794f),PurrscanUI.Background);
        PurrscanDesign.Vector(search.transform,PurrscanVectorIcon.Kind.Search,new Vector2(.035f,.24f),new Vector2(.12f,.77f),PurrscanUI.Muted);
        var input=search.AddComponent<InputField>();input.targetGraphic=search.GetComponent<Image>();
        var text=PurrscanDesign.Text(search.transform,"Input Text","",new Vector2(.16f,.10f),new Vector2(.96f,.90f),25);text.supportRichText=false;input.textComponent=text;
        var placeholder=PurrscanDesign.Text(search.transform,"Placeholder","Search breeds",new Vector2(.16f,.10f),new Vector2(.96f,.90f),25);placeholder.color=PurrscanUI.Muted;input.placeholder=placeholder;
        var all=PurrscanUI.Button(page.transform,"All Breeds","All breeds",new Vector2(.06f,.646f),new Vector2(.48f,.704f),()=>{},true);
        var discovered=PurrscanUI.Button(page.transform,"Discovered Breeds","Discovered",new Vector2(.52f,.646f),new Vector2(.94f,.704f),()=>{},false);
        var content=PurrscanUI.Scroll(page.transform,new Vector2(.025f,.035f),new Vector2(.975f,.625f),1600);
        var grid=content.gameObject.AddComponent<GridLayoutGroup>();grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=2;grid.spacing=new Vector2(20,20);grid.padding=new RectOffset(24,24,14,24);
        var responsive=content.gameObject.AddComponent<PurrscanDexGrid>();responsive.heightRatio=1.18f;
        bool onlyDiscovered=false;
        var empty=PurrscanDesign.Text(page.transform,"Empty Search","No breeds found. Try another search.",new Vector2(.10f,.30f),new Vector2(.90f,.55f),27,false,TextAnchor.MiddleCenter);
        Action rebuild=()=>
        {
            for(int i=content.childCount-1;i>=0;i--){var child=content.GetChild(i);child.gameObject.SetActive(false);UnityEngine.Object.Destroy(child.gameObject);}
            int number=0,count=0;
            foreach(var breed in BreedCatalog.All)
            {
                number++;var entry=CatDexStore.Get(breed.id);bool owned=entry!=null;
                if(onlyDiscovered&&!owned||breed.name.IndexOf(input.text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                count++;var info=breed;var card=PurrscanDesign.Card(content,"Entry "+info.id,Vector2.zero,Vector2.one);
                var photo=PurrscanDesign.Cover(card.transform,BreedCatalog.Photo(info.id),new Vector2(.04f,.34f),new Vector2(.96f,.96f));
                if(!owned)photo.color=new Color(1,1,1,.25f);
                var numberCard=PurrscanDesign.Card(card.transform,"Number",new Vector2(.07f,.83f),new Vector2(.31f,.94f),PurrscanUI.Background);
                PurrscanDesign.Text(numberCard.transform,"Number Text","#"+number.ToString("D2"),Vector2.zero,Vector2.one,18,true,TextAnchor.MiddleCenter);
                var rarity=PurrscanDesign.Card(card.transform,"Rarity",new Vector2(.51f,.84f),new Vector2(.93f,.94f),owned?PurrscanUI.Orange:PurrscanUI.Muted);
                PurrscanDesign.Text(rarity.transform,"Rarity Text",info.rarity.ToUpperInvariant(),new Vector2(.02f,0),new Vector2(.98f,1),14,true,TextAnchor.MiddleCenter).color=Color.white;
                if(!owned)PurrscanDesign.Text(card.transform,"Locked","?",new Vector2(.20f,.43f),new Vector2(.80f,.78f),65,true,TextAnchor.MiddleCenter).color=PurrscanUI.Orange;
                var label=PurrscanDesign.Text(card.transform,"Breed Name",info.name,new Vector2(.07f,.13f),new Vector2(.93f,.33f),28,true,TextAnchor.MiddleCenter);label.resizeTextForBestFit=true;label.resizeTextMinSize=20;label.resizeTextMaxSize=28;
                PurrscanDesign.Text(card.transform,"Discovery State",owned?"DISCOVERED  •  "+CatDexStore.GetPhotos(entry).Count+" photos":"SCAN TO DISCOVER",new Vector2(.04f,.035f),new Vector2(.96f,.12f),15,true,TextAnchor.MiddleCenter).color=owned?PurrscanUI.Orange:PurrscanUI.Muted;
                var button=card.AddComponent<Button>();button.targetGraphic=card.GetComponent<Image>();button.onClick.AddListener(()=>PurrscanDexProfile.Show(canvas,info.id));card.AddComponent<PurrscanButtonMotion>();
            }
            empty.text=onlyDiscovered&&string.IsNullOrWhiteSpace(input.text)?"Your CatDex is waiting.\nScan a cat and confirm its breed\nto collect your first discovery.":"No breeds found. Try another search.";
            responsive.itemCount=count;empty.gameObject.SetActive(count==0);Canvas.ForceUpdateCanvases();responsive.Refresh();content.anchoredPosition=Vector2.zero;
            all.GetComponent<Image>().color=onlyDiscovered?PurrscanUI.Cream:PurrscanUI.Orange;discovered.GetComponent<Image>().color=onlyDiscovered?PurrscanUI.Orange:PurrscanUI.Cream;
            all.GetComponentInChildren<Text>().color=onlyDiscovered?PurrscanUI.Ink:Color.white;discovered.GetComponentInChildren<Text>().color=onlyDiscovered?Color.white:PurrscanUI.Ink;
        };
        all.onClick.AddListener(()=>{onlyDiscovered=false;rebuild();});discovered.onClick.AddListener(()=>{onlyDiscovered=true;rebuild();});input.onValueChanged.AddListener(_=>rebuild());rebuild();
        PurrscanDesign.Text(page.transform,"Rarity Note","Collect with your camera • Rarity tiers are game labels",new Vector2(.04f,.003f),new Vector2(.96f,.033f),16,false,TextAnchor.MiddleCenter).color=PurrscanUI.Muted;
    }
    public static void History(Canvas canvas)
    {
        var page=PurrscanDesign.Page(canvas,"Scan History");var scans=PurrscanHistory.All();
        PurrscanDesign.Header(page.transform,"Scan History",scans.Count+" recent scans • Stored on this device");
        var search=PurrscanDesign.Card(page.transform,"History Search",new Vector2(.06f,.745f),new Vector2(.94f,.817f),PurrscanUI.Cream);
        PurrscanDesign.Vector(search.transform,PurrscanVectorIcon.Kind.Search,new Vector2(.035f,.24f),new Vector2(.12f,.77f),PurrscanUI.Muted);
        var input=search.AddComponent<InputField>();input.targetGraphic=search.GetComponent<Image>();input.characterLimit=80;
        var searchText=PurrscanDesign.Text(search.transform,"Search Text","",new Vector2(.16f,.10f),new Vector2(.96f,.90f),25);searchText.supportRichText=false;input.textComponent=searchText;
        var placeholder=PurrscanDesign.Text(search.transform,"Search Placeholder","Search by breed",new Vector2(.16f,.10f),new Vector2(.96f,.90f),25);placeholder.color=PurrscanUI.Muted;input.placeholder=placeholder;
        var filters=new Button[3];string[] labels={"All scans","Camera","Uploads"};
        for(int f=0;f<filters.Length;f++)filters[f]=PurrscanUI.Button(page.transform,"History Filter "+f,labels[f],new Vector2(.06f+f*.30f,.669f),new Vector2(.34f+f*.30f,.727f),()=>{},f==0);
        var summary=PurrscanDesign.Text(page.transform,"History Count","",new Vector2(.06f,.617f),new Vector2(.94f,.661f),20);summary.color=PurrscanUI.Muted;
        var content=PurrscanUI.Scroll(page.transform,new Vector2(.02f,.04f),new Vector2(.98f,.61f),Mathf.Max(400,scans.Count*192+24));
        var cards=new System.Collections.Generic.List<GameObject>();
        var owned=page.AddComponent<PurrscanOwnedTextures>();int i=0;
        foreach(var item in scans)
        {
            var scan=item;var card=PurrscanDesign.Card(content,"History "+scan.id,Vector2.zero,Vector2.one);cards.Add(card);PurrscanDesign.Top(card.GetComponent<RectTransform>(),12+i*192,174,26);
            var photo=PurrscanHistory.Load(scan,256);if(photo){owned.images.Add(photo);PurrscanDesign.Cover(card.transform,photo,new Vector2(.025f,.10f),new Vector2(.25f,.90f));}
            else PurrscanDesign.Icon(card.transform,"Camera logo",new Vector2(.06f,.27f),new Vector2(.22f,.73f));
            var title=PurrscanDesign.Text(card.transform,"Scan Title",scan.Title??"Saved discovery",new Vector2(.29f,.57f),new Vector2(.96f,.90f),27,true);title.resizeTextForBestFit=true;title.resizeTextMinSize=20;title.resizeTextMaxSize=27;
            PurrscanDesign.Text(card.transform,"Scan Date",PurrscanDesign.Date(scan.utc),new Vector2(.29f,.31f),new Vector2(.96f,.57f),19).color=PurrscanUI.Muted;
            string state=scan.confirmed?"CONFIRMED":scan.outcome=="rejected"?"REJECTED":scan.outcome=="not_cat"?"NO CAT":scan.outcome=="uncertain"?"UNCERTAIN":"MODEL RESULT";
            PurrscanDesign.Text(card.transform,"Scan Source",(scan.fromCamera?"CAMERA":"UPLOAD")+"  •  "+state,new Vector2(.29f,.09f),new Vector2(.96f,.31f),17,true).color=PurrscanUI.Orange;
            var button=card.AddComponent<Button>();button.targetGraphic=card.GetComponent<Image>();button.onClick.AddListener(()=>PurrscanResults.History(canvas,scan));card.AddComponent<PurrscanButtonMotion>();i++;
        }
        var emptyTitle=PurrscanDesign.Text(page.transform,"Empty History","",new Vector2(.08f,.40f),new Vector2(.92f,.52f),31,true,TextAnchor.MiddleCenter);
        var emptyNote=PurrscanDesign.Text(page.transform,"Empty History Note","",new Vector2(.08f,.25f),new Vector2(.92f,.40f),23,false,TextAnchor.MiddleCenter);emptyNote.color=PurrscanUI.Muted;
        int selected=0;
        var emptyAction=PurrscanUI.Button(page.transform,"History Empty Action","Scan a cat",new Vector2(.20f,.13f),new Vector2(.80f,.22f),()=>{},true);
        Action refresh=null;
        refresh=()=>
        {
            string query=input.text.Trim();int visible=0;
            for(int index=0;index<scans.Count;index++)
            {
                var scan=scans[index];bool match=MatchesHistory(scan,query,selected);
                cards[index].SetActive(match);
                if(match){PurrscanDesign.Top(cards[index].GetComponent<RectTransform>(),12+visible*192,174,26);visible++;}
            }
            content.sizeDelta=new Vector2(0,Mathf.Max(400,visible*192+24));content.anchoredPosition=Vector2.zero;
            content.GetComponentInParent<ScrollRect>().StopMovement();
            summary.text=visible+" of "+scans.Count+" saved scans"+(PurrscanPreferences.History?"":" • Saving paused");
            for(int f=0;f<filters.Length;f++)
            {
                bool active=f==selected;filters[f].GetComponent<Image>().color=active?PurrscanUI.Orange:PurrscanUI.Cream;
                filters[f].GetComponentInChildren<Text>().color=active?Color.white:PurrscanUI.Ink;
            }
            bool noResults=visible==0;emptyTitle.gameObject.SetActive(noResults);emptyNote.gameObject.SetActive(noResults);emptyAction.gameObject.SetActive(noResults);
            bool noHistory=scans.Count==0;
            emptyTitle.text=noHistory?"Your discoveries start here":"No matching scans";
            emptyNote.text=noHistory?(PurrscanPreferences.History?"Scan a cat and confirm a breed.\nYour saved discoveries will appear here.":"History saving is paused.\nTurn it on in Settings to keep new scans."):"Try another breed name or show all scans.";
            emptyAction.GetComponentInChildren<Text>().text=noHistory?(PurrscanPreferences.History?"Scan a cat":"Open Settings"):"Reset filters";
        };
        for(int f=0;f<filters.Length;f++){int filter=f;filters[f].onClick.AddListener(()=>{selected=filter;refresh();});}
        input.onValueChanged.AddListener(_=>refresh());
        emptyAction.onClick.AddListener(()=>
        {
            if(scans.Count==0)PurrscanRoutes.Go(PurrscanPreferences.History?PurrscanRoutes.Page.Camera:PurrscanRoutes.Page.Settings);
            else{selected=0;input.SetTextWithoutNotify("");refresh();}
        });
        refresh();
    }
    public static bool MatchesHistory(PurrscanHistory.Scan scan,string query,int source)
    {
        if(scan==null||source==1&&!scan.fromCamera||source==2&&scan.fromCamera)return false;
        query=(query??"").Trim();
        return query.Length==0||(scan.Title??"").IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
    }

    public static void Settings(Canvas canvas)
    {
        var page=PurrscanDesign.Page(canvas,"Settings");PurrscanDesign.Header(page.transform,"Settings","Make Purrscan feel like you");
        var content=PurrscanUI.Scroll(page.transform,new Vector2(.02f,.035f),new Vector2(.98f,.82f),3670);
        Toggle(content,0,"Sound effects","Clicks, scan results and celebrations",()=>PurrscanPreferences.Sounds,value=>PurrscanPreferences.Sounds=value);
        Toggle(content,175,"Dark appearance","A softer interface for evening browsing",()=>PurrscanTheme.Night,value=>{if(value!=PurrscanTheme.Night)PurrscanTheme.Toggle();});
        var learn=PurrscanUI.Button(content,"Help Improve Recognition","",Vector2.zero,Vector2.one,()=>PurrscanTrainingUI.Show(canvas),false);PurrscanDesign.Top(learn.GetComponent<RectTransform>(),360,250,26);
        PurrscanDesign.Text(learn.transform,"Learn Title","Help improve recognition  >",new Vector2(.06f,.61f),new Vector2(.94f,.91f),29,true);
        PurrscanDesign.Text(learn.transform,"Learn Note","Add cat photos and choose their known breed. Review and export examples for future model training.",new Vector2(.06f,.10f),new Vector2(.94f,.60f),23);
        Toggle(content,630,"Keep scan history","Save the last 100 scans on this device",()=>PurrscanPreferences.History,value=>PurrscanPreferences.History=value);
        Toggle(content,805,"Save scan feedback","Automatically keep confirmed scans for retraining",()=>PurrscanPreferences.Feedback,value=>PurrscanPreferences.Feedback=value);
        TextCard(content,990,410,"Your privacy","Camera and uploaded photos are identified on your device. Purrscan does not send your photos to a server.\n\nHistory keeps local thumbnails and results. Confirmed camera photos are saved in CatDex. Scan feedback can be switched off above. Manually labelled examples are saved only when you tap Save and shared only when you choose Export.");
        TextCard(content,1420,590,"About Purrscan","Version "+Application.version+"\nDeveloper: Giyu\nCreated as a CSUCC project.\n\nA little journal for curious cat people. Explore "+BreedCatalog.All.Length+" breeds, collect camera discoveries and revisit your scans.\n\nThis app is intended for academic use. There are no plans to publish it online unless Kim approves.\n\nModel scores suggest a possible breed; they cannot prove ancestry.");
        TextCard(content,2030,340,"How discoveries work","Scan Cat opens the camera. Upload Image reads a gallery photo. The top three results are model match scores.\n\nOnly a confirmed camera capture unlocks a breed. Uploaded images can explore the guide.");
        var clear=PurrscanUI.Button(content,"Clear History","Clear scan history",Vector2.zero,Vector2.one,()=>ConfirmClear(canvas),false);PurrscanDesign.Top(clear.GetComponent<RectTransform>(),2390,90,28);
        var note=PurrscanDesign.Text(content,"History Privacy Note","Clearing history does not remove CatDex photos or confirmed feedback. Older collected photos are imported once; older scans have no stored top-three ranking.",Vector2.zero,Vector2.one,21);PurrscanDesign.Top(note.rectTransform,2500,160,34);note.color=PurrscanUI.Muted;
        foreach(RectTransform item in content)if(item.anchoredPosition.y<=-350)item.anchoredPosition+=Vector2.down*700;
        Toggle(content,700,"Larger text","Increase text size where space allows",()=>PurrscanPreferences.LargerText,value=>PurrscanPreferences.LargerText=value);
        Toggle(content,875,"Reduce motion","Pause decorative movement and transitions",()=>PurrscanPreferences.ReducedMotion,value=>PurrscanPreferences.ReducedMotion=value);
        Toggle(content,350,"Companion follows you","Show the floating cat while you browse",()=>PurrscanPreferences.CompanionFollows,value=>
        {
            PurrscanPreferences.CompanionFollows=value;
            PurrscanFloatingCompanion.Show(PurrscanUI.Content(canvas),PurrscanRoutes.Page.Settings);
        });
        Toggle(content,525,"Companion sounds","Meows and reactions (requires Sound effects)",()=>PurrscanPreferences.CompanionSounds,value=>{PurrscanPreferences.CompanionSounds=value;PurrscanAudio.StopCat();});
        var reset=PurrscanUI.Button(content,"Reset Companion Instructions","",Vector2.zero,Vector2.one,()=>{},false);
        PurrscanDesign.Top(reset.GetComponent<RectTransform>(),3380,250,26);
        var resetTitle=PurrscanDesign.Text(reset.transform,"Reset Tour Title","Reset companion instructions",new Vector2(.06f,.61f),new Vector2(.94f,.92f),29,true);
        var resetNote=PurrscanDesign.Text(reset.transform,"Reset Tour Note","Show the welcome instructions again next time you open Purrscan. Your saved cats, history and other settings stay saved.",new Vector2(.06f,.08f),new Vector2(.94f,.60f),23);
        reset.onClick.AddListener(()=>
        {
            PurrscanWelcomeGuide.ResetForNextLaunch();
            resetTitle.text="Instructions reset";
            resetNote.text="Close and reopen Purrscan to see your cat companion's welcome instructions again. Your saved cats and history are unchanged.";
            reset.interactable=false;
        });
    }
    static void Toggle(RectTransform content,float y,string title,string note,Func<bool> get,Action<bool> set)
    {
        var card=PurrscanDesign.Card(content,title,Vector2.zero,Vector2.one);PurrscanDesign.Top(card.GetComponent<RectTransform>(),y+10,155,26);
        PurrscanDesign.Text(card.transform,"Preference Title",title,new Vector2(.06f,.50f),new Vector2(.76f,.90f),28,true);
        PurrscanDesign.Text(card.transform,"Preference Note",note,new Vector2(.06f,.10f),new Vector2(.75f,.52f),21).color=PurrscanUI.Muted;
        var button=PurrscanUI.Button(card.transform,"Toggle",get()?"ON":"OFF",new Vector2(.79f,.28f),new Vector2(.95f,.74f),()=>{},get());button.GetComponentInChildren<Text>().fontSize=23;
        button.onClick.AddListener(()=>{set(!get());bool value=get();button.GetComponentInChildren<Text>().text=value?"ON":"OFF";button.GetComponentInChildren<Text>().color=value?Color.white:PurrscanUI.Ink;button.GetComponent<Image>().color=value?PurrscanUI.Orange:PurrscanUI.Background;});
    }
    static void TextCard(RectTransform content,float y,float height,string title,string body)
    {
        var card=PurrscanDesign.Card(content,title,Vector2.zero,Vector2.one);PurrscanDesign.Top(card.GetComponent<RectTransform>(),y,height,26);
        var heading=PurrscanDesign.Text(card.transform,"Card Heading",title,Vector2.zero,Vector2.one,29,true);PurrscanDesign.Top(heading.rectTransform,18,48,24);
        var text=PurrscanDesign.Text(card.transform,"Card Body",body,Vector2.zero,Vector2.one,23,false,TextAnchor.UpperLeft);text.lineSpacing=1.13f;text.rectTransform.offsetMin=new Vector2(24,20);text.rectTransform.offsetMax=new Vector2(-24,-82);
    }
    static void ConfirmClear(Canvas canvas)
    {
        var root=PurrscanUI.Content(canvas);if(root.Find("Clear History Confirmation"))return;
        var shade=PurrscanUI.Panel(root,"Clear History Confirmation",Vector2.zero,Vector2.one,new Color(0,0,0,.5f));
        var card=PurrscanDesign.Card(shade.transform,"Confirmation",new Vector2(.06f,.30f),new Vector2(.94f,.70f),PurrscanUI.Background);
        PurrscanDesign.Text(card.transform,"Clear Title","Clear scan history?",new Vector2(.07f,.71f),new Vector2(.93f,.94f),34,true);
        var message=PurrscanDesign.Text(card.transform,"Clear Explanation","This removes local history thumbnails and results. Your CatDex photos stay saved.",new Vector2(.07f,.36f),new Vector2(.93f,.71f),25);
        PurrscanUI.Button(card.transform,"Cancel","Cancel",new Vector2(.07f,.08f),new Vector2(.46f,.29f),()=>UnityEngine.Object.Destroy(shade),false);
        var confirm=PurrscanUI.Button(card.transform,"Confirm Clear","Clear history",new Vector2(.54f,.08f),new Vector2(.93f,.29f),()=>{});
        confirm.onClick.AddListener(()=>{try{PurrscanHistory.Clear();UnityEngine.Object.Destroy(shade);}catch(Exception){message.text="Could not clear history. Please try again.";}});
    }
}
