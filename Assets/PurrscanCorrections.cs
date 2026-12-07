using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public static class PurrscanCorrections
{
#if UNITY_EDITOR
    public static string TestRoot;
#endif
    public static string Root
    {
        get
        {
#if UNITY_EDITOR
            if(!string.IsNullOrEmpty(TestRoot))return TestRoot;
#endif
            return Path.Combine(Application.persistentDataPath,"UserCorrections");
        }
    }
    [Serializable] public class Record
    {
        public string id,utc,label,imageFile="photo.png",labelSource="user-correction";
        public bool verified=false,eligibleForTraining=false,fromCamera;
        public List<PurrscanPrediction> modelPredictions;
    }
    public static void Show(Canvas canvas,Texture2D image,bool fromCamera,List<PurrscanPrediction> predictions,Action saved=null)
    {
        var root=PurrscanUI.Content(canvas);if(root.Find("Correct Prediction"))return;
        var shade=PurrscanUI.Panel(root,"Correct Prediction",Vector2.zero,Vector2.one,new Color(0,0,0,.75f));
        var card=PurrscanDesign.Card(shade.transform,"Correction Picker",new Vector2(.04f,.11f),new Vector2(.96f,.95f));
        PurrscanDesign.Text(card.transform,"Heading","Correct this prediction",new Vector2(.06f,.90f),new Vector2(.94f,.98f),32,true);
        var note=PurrscanDesign.Text(card.transform,"Correction Note","Choose a breed or Mixed / Unknown. This unverified label stays separate from training data and won't unlock CatDex.",new Vector2(.06f,.76f),new Vector2(.94f,.90f),22);
        var options=PurrscanUI.Scroll(card.transform,new Vector2(.03f,.20f),new Vector2(.97f,.75f),(BreedCatalog.All.Length+1)*78+12);
        string choice=null;bool saving=false;
        var selected=PurrscanDesign.Text(card.transform,"Selected Label","No correction selected",new Vector2(.06f,.13f),new Vector2(.94f,.20f),22,true);
        var save=PurrscanUI.Button(card.transform,"Save Correction","Save correction",new Vector2(.43f,.025f),new Vector2(.94f,.12f),()=>{});save.interactable=false;
        PurrscanUI.Button(card.transform,"Cancel Correction","Cancel",new Vector2(.06f,.025f),new Vector2(.39f,.12f),()=>UnityEngine.Object.Destroy(shade),false);
        for(int i=0;i<=BreedCatalog.All.Length;i++)
        {
            string id=i==0?"mixed_unknown":BreedCatalog.All[i-1].id,name=i==0?"Mixed / Unknown":BreedCatalog.All[i-1].name;
            var button=PurrscanUI.Button(options,"Choose "+id,name,Vector2.zero,Vector2.one,()=>{choice=id;selected.text=name;save.interactable=true;},false);
            PurrscanDesign.Top(button.GetComponent<RectTransform>(),i*78+6,68,16);
        }
        save.onClick.AddListener(()=>
        {
            if(choice==null||!image||saving)return;saving=true;save.interactable=false;
            string folder=null;
            try
            {
                var r=new Record{id=Guid.NewGuid().ToString("N"),utc=DateTime.UtcNow.ToString("o"),label=choice,fromCamera=fromCamera,modelPredictions=new List<PurrscanPrediction>(predictions??new List<PurrscanPrediction>())};
                folder=Path.Combine(Root,r.id);Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder,r.imageFile),image.EncodeToPNG());File.WriteAllText(Path.Combine(folder,"record.json"),JsonUtility.ToJson(r,true));
            }
            catch(Exception e)
            {
                if(folder!=null)foreach(var file in new[]{"photo.png","record.json"}){var path=Path.Combine(folder,file);if(File.Exists(path))File.Delete(path);}
                saving=false;save.interactable=true;note.text="Could not save. Please try again.";Debug.LogWarning(e.Message);return;
            }
            UnityEngine.Object.Destroy(shade);saved?.Invoke();
        });
    }
    public static void Compare(Canvas canvas,List<PurrscanPrediction> predictions)
    {
        var root=PurrscanUI.Content(canvas);if(root.Find("Compare Matches")||predictions==null)return;
        var page=PurrscanDesign.Page(canvas,"Compare Matches");
        PurrscanDesign.Header(page.transform,"Compare possible breeds","A photo cannot confirm breed ancestry.");
        var content=PurrscanUI.Scroll(page.transform,new Vector2(.02f,.14f),new Vector2(.98f,.83f),Mathf.Min(3,predictions.Count)*570+20);
        for(int i=0;i<Mathf.Min(3,predictions.Count);i++)
        {
            var p=predictions[i];var info=BreedCatalog.Get(p.breed);if(info==null)continue;
            var card=PurrscanDesign.Card(content,"Compare "+info.id,Vector2.zero,Vector2.one);PurrscanDesign.Top(card.GetComponent<RectTransform>(),i*570+10,550,26);
            PurrscanDesign.Cover(card.transform,BreedCatalog.Photo(info.id),new Vector2(.05f,.60f),new Vector2(.35f,.96f));
            PurrscanDesign.Text(card.transform,"Breed",info.name+"\nModel score: "+p.score.ToString("P1"),new Vector2(.40f,.63f),new Vector2(.95f,.96f),27,true);
            var t=PurrscanDesign.Text(card.transform,"Visible Traits","Look & coat: "+(info.characteristics??info.appearance)+"\n\nSize: "+info.size+"\nColors: "+info.colors,new Vector2(.06f,.05f),new Vector2(.94f,.59f),23,false,TextAnchor.UpperLeft);
            t.resizeTextForBestFit=true;t.resizeTextMinSize=19;t.resizeTextMaxSize=23;
        }
        PurrscanUI.Button(page.transform,"Close Comparison","Back to results",new Vector2(.06f,.03f),new Vector2(.94f,.115f),()=>UnityEngine.Object.Destroy(page),false);
    }
}
