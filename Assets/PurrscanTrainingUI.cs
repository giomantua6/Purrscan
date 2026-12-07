using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PurrscanTrainingUI : MonoBehaviour
{
    Canvas canvas; Texture2D photo; string breed,id; Text status,breedLabel; Button save;
    bool busy; int listPage;
    public static void Show(Canvas canvas)
    {
        var page=PurrscanDesign.Page(canvas,"Help improve recognition");
        var ui=page.AddComponent<PurrscanTrainingUI>();ui.canvas=canvas;ui.Form();
    }
    void ResetView()
    {
        foreach(Transform child in transform){child.gameObject.SetActive(false);Destroy(child.gameObject);}
    }
    Text Label(string name,string text,float bottom,float top,int size=24)
    {return PurrscanDesign.Text(transform,name,text,new Vector2(.07f,bottom),new Vector2(.93f,top),size);}
    Button Button(string name,string text,float bottom,float top,Action action,bool primary=false)
    {return PurrscanUI.Button(transform,name,text,new Vector2(.07f,bottom),new Vector2(.93f,top),()=>{if(!busy)action();},primary);}
    void Form()
    {
        ResetView();PurrscanDesign.Header(transform,"Help Purrscan learn","Add a photo. Choose its known breed.");
        Button("Back","<  Settings",.785f,.835f,()=>PurrscanRoutes.Go(PurrscanRoutes.Page.Settings));
        var preview=PurrscanDesign.Card(transform,"Training Photo",new Vector2(.22f,.52f),new Vector2(.78f,.77f));
        if(photo)PurrscanDesign.Cover(preview.transform,photo,Vector2.zero,Vector2.one);
        else PurrscanDesign.Text(preview.transform,"Photo Placeholder","One cat per photo",new Vector2(.05f,.1f),new Vector2(.95f,.9f),24,false,TextAnchor.MiddleCenter);
        Button("Choose Training Photo",photo?"Choose another photo":"Choose photo from gallery",.452f,.51f,PickPhoto);
        var pick=Button("Choose Breed","",.378f,.439f,ChooseBreed);breedLabel=pick.GetComponentInChildren<Text>();breedLabel.text=BreedCatalog.Get(breed)?.name??"Choose known breed  v";
        save=Button("Save Training Example",string.IsNullOrEmpty(id)?"Save labelled photo":"Save corrected label",.303f,.365f,Save,true);save.interactable=photo&&BreedCatalog.Contains(breed);
        status=Label("Training Status","",.233f,.298f,21);
        Button("Saved Examples","Saved examples  ("+PurrscanTrainingStore.All().Count+")",.163f,.222f,()=>List(0));
        Button("Export Training Examples","Export examples for retraining",.092f,.151f,()=>StartCoroutine(Export()));
        var note=Label("Learning Explanation","Only label breeds you know. Photos stay on this device until you export. Saving does not change predictions; a checked model update is needed after retraining.",.007f,.083f,19);note.color=PurrscanUI.Muted;
    }
    void PickPhoto()
    {
        if(NativeGallery.IsMediaPickerBusy())return;
        NativeGallery.GetImageFromGallery(path=>
        {
            if(!this||string.IsNullOrEmpty(path))return;
            try
            {
                var loaded=NativeGallery.LoadImageAtPath(path,1600,false,false);
                if(!loaded)throw new Exception("Could not open this photo. Try a JPG or PNG.");
                if(photo)Destroy(photo);photo=loaded;id=null;breed=null;Form();
            }
            catch(Exception e){if(status)status.text=e.Message;}
        },"Choose a cat photo","image/*");
    }
    void ChooseBreed()
    {
        var overlay=PurrscanUI.Panel(transform,"Breed Picker",Vector2.zero,Vector2.one,PurrscanUI.Background);
        PurrscanDesign.Header(overlay.transform,"Choose the breed","Use a known label, not a guess.");
        var content=PurrscanUI.Scroll(overlay.transform,new Vector2(.03f,.11f),new Vector2(.97f,.83f),BreedCatalog.All.Length*88+12);
        int index=0;foreach(var item in BreedCatalog.All)
        {
            var selected=item;var button=PurrscanUI.Button(content,item.id,item.name,Vector2.zero,Vector2.one,()=>{breed=selected.id;breedLabel.text=selected.name;save.interactable=photo;Destroy(overlay);},breed==item.id);
            PurrscanDesign.Top(button.GetComponent<RectTransform>(),index++*88+6,76,22);
        }
        PurrscanUI.Button(overlay.transform,"Cancel Breed","Cancel",new Vector2(.07f,.025f),new Vector2(.93f,.09f),()=>Destroy(overlay),false);
    }
    void Save()
    {
        try
        {
            bool duplicate=false;
            if(string.IsNullOrEmpty(id))id=PurrscanTrainingStore.Save(photo,breed,out duplicate);else PurrscanTrainingStore.Relabel(id,breed);
            Form();status.text=duplicate?"This labelled photo is already saved.":"Saved for future retraining. Current model unchanged.";
        }
        catch(Exception e){status.text=e.Message;}
    }
    void List(int page)
    {
        ResetView();var examples=PurrscanTrainingStore.All();listPage=Mathf.Clamp(page,0,Mathf.Max(0,(examples.Count-1)/20));
        PurrscanDesign.Header(transform,"Saved examples",examples.Count+" labelled photos • tap to review");
        Button("Back to Add Example","<  Add a labelled photo",.77f,.83f,Form);
        var content=PurrscanUI.Scroll(transform,new Vector2(.03f,.15f),new Vector2(.97f,.755f),Mathf.Max(180,Mathf.Min(20,examples.Count-listPage*20)*125));
        for(int i=listPage*20;i<Mathf.Min(examples.Count,(listPage+1)*20);i++)
        {
            var entry=examples[i];var row=PurrscanUI.Button(content,entry.id,"",Vector2.zero,Vector2.one,()=>Edit(entry.id),false);PurrscanDesign.Top(row.GetComponent<RectTransform>(),(i-listPage*20)*125,112,22);
            PurrscanDesign.Text(row.transform,"Breed",BreedCatalog.Get(entry.record.breed)?.name,new Vector2(.05f,.46f),new Vector2(.95f,.95f),27,true);
            PurrscanDesign.Text(row.transform,"Label Source",(entry.record.labelSource=="scan-confirmation"?"Scan confirmation":"Manually labelled")+" • "+PurrscanDesign.Date(entry.record.confirmedUtc),new Vector2(.05f,.05f),new Vector2(.95f,.46f),19);
        }
        if(examples.Count==0)Label("No Examples","No examples yet. Add a clear photo of a known breed.",.4f,.65f);
        if(listPage>0)PurrscanUI.Button(transform,"Previous","< Previous",new Vector2(.07f,.07f),new Vector2(.47f,.135f),()=>List(listPage-1),false);
        if((listPage+1)*20<examples.Count)PurrscanUI.Button(transform,"Next","Next >",new Vector2(.53f,.07f),new Vector2(.93f,.135f),()=>List(listPage+1),false);
        Label("Review Hint","Review labels before exporting. Incorrect labels can reduce accuracy.",.005f,.065f,20);
    }
    void Edit(string selected)
    {
        try
        {
            var entry=PurrscanTrainingStore.Read(selected);var loaded=PurrscanTrainingStore.Photo(selected,512,true);if(!loaded)throw new Exception("Could not read this photo.");
            if(photo)Destroy(photo);photo=loaded;id=selected;breed=entry.record.breed;Form();
            var remove=Button("Remove Example","Remove this training example",.163f,.222f,()=>{});
            // Replace the saved-list button in this slot with an explicit two-step remove action.
            foreach(Transform child in transform)if(child.name=="Saved Examples")child.gameObject.SetActive(false);
            bool confirm=false;remove.onClick.AddListener(()=>{if(busy)return;if(!confirm){confirm=true;remove.GetComponentInChildren<Text>().text="Confirm remove example";status.text="This removes the training copy. Tap again to confirm.";return;}try{PurrscanTrainingStore.Delete(selected);if(photo)Destroy(photo);photo=null;id=null;breed=null;List(listPage);}catch(Exception e){status.text=e.Message;}});
        }
        catch(Exception e){Form();status.text=e.Message;}
    }
    IEnumerator Export()
    {
        busy=true;status.text="Preparing export…";yield return null;
        try
        {
            string path=PurrscanTrainingStore.Export();
#if UNITY_ANDROID && !UNITY_EDITOR
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var exporter=new AndroidJavaClass("com.purrscan.training.PurrscanTrainingExport"))exporter.CallStatic("share",activity,path);
#elif UNITY_EDITOR
            UnityEditor.EditorUtility.RevealInFinder(path);
#else
            GUIUtility.systemCopyBuffer=path;
#endif
            status.text="Export ready. Copy the ZIP to your PC for retraining.";
        }
        catch(Exception e){status.text="Export failed: "+e.Message;}
        finally{busy=false;}
    }
    void OnDestroy(){if(photo)Destroy(photo);}
}
