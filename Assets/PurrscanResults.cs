using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class PurrscanResults
{
    public static void Rows(Transform parent,List<PurrscanPrediction> predictions,Vector2 min,Vector2 max)
    {
        var box=new GameObject("Top Three Predictions",typeof(RectTransform));PurrscanUI.Place(box,parent,min,max);
        for(int i=0;i<Mathf.Min(3,predictions.Count);i++)
        {
            var p=predictions[i];float top=1-i/3f;
            var row=PurrscanDesign.Card(box.transform,"Prediction "+(i+1),new Vector2(0,top-.30f),new Vector2(1,top-.015f),i==0?(PurrscanTheme.Night?new Color(.28f,.20f,.14f):new Color(1,.88f,.74f)):PurrscanUI.Cream);
            PurrscanDesign.Text(row.transform,"Rank",(i+1).ToString("D2"),new Vector2(.035f,.29f),new Vector2(.12f,.89f),23,true).color=PurrscanUI.Orange;
            var title=PurrscanDesign.Text(row.transform,"Match Breed",p.Name,new Vector2(.15f,.40f),new Vector2(.79f,.94f),27,true);title.resizeTextForBestFit=true;title.resizeTextMinSize=19;title.resizeTextMaxSize=27;
            PurrscanDesign.Text(row.transform,"Match Score",p.score.ToString("P1"),new Vector2(.78f,.40f),new Vector2(.965f,.94f),24,true,TextAnchor.MiddleRight);
            var track=PurrscanDesign.Card(row.transform,"Score Track",new Vector2(.15f,.19f),new Vector2(.96f,.25f),new Color(.87f,.81f,.73f));
            PurrscanDesign.Card(track.transform,"Model Score",Vector2.zero,new Vector2(Mathf.Max(.002f,p.score),1),PurrscanUI.Orange);
        }
    }
    public static void History(Canvas canvas,PurrscanHistory.Scan scan)
    {
        var image=PurrscanHistory.Load(scan);var page=Show(canvas,image,scan.predictions,scan.Title,
            PurrscanDesign.Date(scan.utc)+" • "+(scan.fromCamera?"Camera":"Upload"),scan.outcome=="not_cat"?"No cat was confidently detected in this scan.":scan.outcome=="uncertain"?"Low-confidence matches. This scan did not unlock a breed.":scan.outcome=="legacy"?"Earlier confirmed discovery. Top-three scores were not stored for this scan.":"Saved model results. Scores do not prove ancestry.");
        if(image)page.AddComponent<PurrscanOwnedTextures>().images.Add(image);
        string breed=scan.predictions!=null&&scan.predictions.Count>0?scan.predictions[0].breed:scan.legacyBreed;
        if(!string.IsNullOrEmpty(breed))PurrscanUI.Button(page.transform,"View Result Breed","Explore breed profile",new Vector2(.06f,.07f),new Vector2(.94f,.15f),()=>PurrscanDexProfile.Show(canvas,breed));
    }
    public static GameObject Show(Canvas canvas,Texture2D image,List<PurrscanPrediction> predictions,string title,string subtitle,string note)
    {
        var root=PurrscanUI.Content(canvas);var old=root.Find("Scan Matches");if(old){old.name="Closing matches";old.gameObject.SetActive(false);Object.Destroy(old.gameObject);}
        var page=PurrscanDesign.Page(canvas,"Scan Matches");
        PurrscanUI.Button(page.transform,"Back","Back",new Vector2(.04f,.915f),new Vector2(.23f,.98f),()=>Object.Destroy(page),false);
        PurrscanDesign.Text(page.transform,"Result Heading",title??"Scan results",new Vector2(.27f,.915f),new Vector2(.96f,.985f),31,true);
        PurrscanDesign.Text(page.transform,"Result Subtitle",subtitle,new Vector2(.06f,.85f),new Vector2(.94f,.91f),21).color=PurrscanUI.Muted;
        if(image)PurrscanDesign.Cover(page.transform,image,new Vector2(.06f,.59f),new Vector2(.94f,.84f));
        PurrscanDesign.Text(page.transform,"Ranking Heading","Top 3 predictions",new Vector2(.06f,.53f),new Vector2(.94f,.59f),29,true);
        if(predictions!=null&&predictions.Count>0)Rows(page.transform,predictions,new Vector2(.06f,.23f),new Vector2(.94f,.52f));
        else PurrscanDesign.Text(page.transform,"No Ranking","No breed ranking is available for this scan.",new Vector2(.08f,.30f),new Vector2(.92f,.49f),26,false,TextAnchor.MiddleCenter).color=PurrscanUI.Muted;
        var explanation=PurrscanDesign.Text(page.transform,"Result Note",note+" A photo cannot confirm breed ancestry.",new Vector2(.06f,.155f),new Vector2(.94f,.23f),20);
        explanation.color=PurrscanUI.Muted;explanation.resizeTextForBestFit=true;explanation.resizeTextMinSize=17;explanation.resizeTextMaxSize=20;
        var nav=root.Find("Bottom Navigation");if(nav)nav.SetAsLastSibling();return page;
    }
}
