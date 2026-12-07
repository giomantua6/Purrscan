using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;

public class PurrscanFeedback : MonoBehaviour
{
    public bool HasPending { get; private set; }
    public string FeedbackDirectory => Path.Combine(Application.persistentDataPath, "PurrscanFeedback", "confirmed");
    Texture2D pendingImage;
    string pendingBreed;
    float pendingScore;
    bool pendingFromCamera;
    Action confirmed;
    GameObject modal;
    Text question;
    Text consent,rankingTitle;
    Transform card;
    GameObject ranking,preview;
    bool confirming;
    PurrscanCelebration celebration;
    [Serializable] public class Record
    {
        public int schemaVersion = 1;
        public string imageFile = "image.png", breed, confirmedUtc, imageSha256;
        public float predictedScore;
        public bool fromCamera, userConfirmed = true;
        public string modelVersion = "purrscan-breed-2026-11-15-newphotos";
        public string labelSource="scan-confirmation",previousBreed;
    }
    RectTransform Rect(GameObject go, Transform parent, Vector2 min, Vector2 max)
    {
        go.transform.SetParent(parent, false);
        var rt=go.GetComponent<RectTransform>(); rt.anchorMin=min; rt.anchorMax=max;
        rt.offsetMin=rt.offsetMax=Vector2.zero; return rt;
    }
    void Build()
    {
        if (modal) return;
        var canvas=GetComponent<PurrscanCamera>().photoPreview.GetComponentInParent<Canvas>();
        modal=new GameObject("Confirm Breed", typeof(RectTransform), typeof(Image));
        Rect(modal,PurrscanUI.Content(canvas),Vector2.zero,Vector2.one);
        modal.GetComponent<Image>().color=new Color(.22f,.12f,.06f,.65f);
        var panel=new GameObject("Confirmation Card",typeof(RectTransform),typeof(Image));
        Rect(panel,modal.transform,new Vector2(.04f,.10f),new Vector2(.96f,.93f));
        card=panel.transform;
        panel.GetComponent<Image>().color=PurrscanUI.Background;PurrscanUI.Round(panel);
        var label=new GameObject("Question",typeof(RectTransform),typeof(Text));
        Rect(label,panel.transform,new Vector2(.40f,.76f),new Vector2(.94f,.96f));
        question=label.GetComponent<Text>(); question.font=PurrscanUI.BodyFont;
        question.color=PurrscanUI.Ink; question.fontSize=27;question.fontStyle=FontStyle.Bold;question.alignment=TextAnchor.MiddleLeft;question.raycastTarget=false;
        rankingTitle=PurrscanDesign.Text(card,"Prediction Heading","Top 3 predictions",new Vector2(.07f,.66f),new Vector2(.55f,.73f),25,true);
        PurrscanUI.Button(card,"Compare Predictions","Compare traits",new Vector2(.57f,.68f),new Vector2(.93f,.73f),()=>PurrscanCorrections.Compare(GetComponent<PurrscanCamera>().photoPreview.GetComponentInParent<Canvas>(),GetComponent<PurrscanML>().LastPredictions),false).GetComponentInChildren<Text>().fontSize=19;
        consent=PurrscanDesign.Text(card,"Confirmation Privacy","",new Vector2(.07f,.18f),new Vector2(.93f,.27f),20);consent.color=PurrscanUI.Muted;
        MakeButton(panel.transform,"No",new Vector2(.07f,.08f),new Vector2(.46f,.16f),false);
        MakeButton(panel.transform,"Yes, Save",new Vector2(.54f,.08f),new Vector2(.93f,.16f),true);
        var retry=PurrscanUI.Button(panel.transform,"Retry Capture","Try another photo",new Vector2(.07f,.012f),new Vector2(.48f,.06f),()=>{Respond(false);GetComponent<PurrscanCamera>().RetakePhoto();},false);retry.GetComponentInChildren<Text>().fontSize=20;
        PurrscanUI.Button(card,"Correct Prediction","Correct breed",new Vector2(.52f,.012f),new Vector2(.93f,.06f),()=>PurrscanCorrections.Show(GetComponent<PurrscanCamera>().photoPreview.GetComponentInParent<Canvas>(),pendingImage,pendingFromCamera,GetComponent<PurrscanML>().LastPredictions,()=>{Clear();GetComponent<PurrscanML>().ShowMessage("Unverified correction saved separately. CatDex and training data were not changed.");}),false).GetComponentInChildren<Text>().fontSize=20;
    }
    void MakeButton(Transform parent,string title,Vector2 min,Vector2 max,bool yes)
    {
        var go=new GameObject(title,typeof(RectTransform),typeof(Image),typeof(Button));Rect(go,parent,min,max);
        go.GetComponent<Image>().color=yes?PurrscanUI.Orange:PurrscanUI.Cream;
        PurrscanUI.Round(go);go.AddComponent<PurrscanButtonMotion>();
        var button=go.GetComponent<Button>();button.targetGraphic=go.GetComponent<Image>();
        button.onClick.AddListener(()=>Respond(yes));
        var label=new GameObject("Label",typeof(RectTransform),typeof(Text));Rect(label,go.transform,Vector2.zero,Vector2.one);
        var text=label.GetComponent<Text>();text.text=title;text.font=PurrscanUI.BodyFont;
        text.fontSize=28;text.fontStyle=FontStyle.Normal;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
        text.color=yes?Color.white:PurrscanUI.Ink;
    }
    public void Ask(Texture2D image,string breed,float score,bool fromCamera,Action onConfirmed)
    {
        if(HasPending || confirming)return;
        Build();pendingImage=image;pendingBreed=breed;pendingScore=score;pendingFromCamera=fromCamera;confirmed=onConfirmed;
        HasPending=true;question.text="Does this match your cat?\n\n"+(BreedCatalog.Get(breed)?.name??breed);
        consent.text="Model scores do not prove ancestry. "+(PurrscanPreferences.Feedback?"Yes saves a confirmed feedback photo on this device. ":"Feedback saving is off. ")+(fromCamera?"Camera confirmations also unlock CatDex.":"Uploads do not unlock CatDex.");
        if(preview)Destroy(preview);preview=PurrscanDesign.Cover(card,image,new Vector2(.065f,.76f),new Vector2(.355f,.96f)).transform.parent.gameObject;
        if(ranking){ranking.name="Closing ranking";Destroy(ranking);}
        var matches=GetComponent<PurrscanML>().LastPredictions;
        if(matches==null||matches.Count==0)matches=new System.Collections.Generic.List<PurrscanPrediction>{new PurrscanPrediction{breed=breed,score=score}};
        PurrscanResults.Rows(card,matches,new Vector2(.07f,.275f),new Vector2(.93f,.65f));ranking=card.Find("Top Three Predictions").gameObject;
        rankingTitle.text=matches.Count==3?"Top 3 predictions":"Model matches";
        modal.transform.SetAsLastSibling();modal.SetActive(true);PurrscanMotion.Reveal(modal);
    }

    public void Respond(bool yes)
    {
        if(!HasPending || confirming)return;
        if(!yes){PurrscanAudio.NotCat();Clear();GetComponent<PurrscanML>().ShowMessage("Prediction rejected. No history, confirmed feedback or CatDex photo saved.");return;}
        confirming=true;StartCoroutine(ConfirmRoutine());
    }
    System.Collections.IEnumerator ConfirmRoutine()
    {
        modal.SetActive(false);
        var info=BreedCatalog.Get(pendingBreed);
        celebration=PurrscanCelebration.Show(info!=null?info.name:pendingBreed);
        float began=Time.realtimeSinceStartup;
        yield return null;
        if(!SaveConfirmed())
        {
            if(celebration)Destroy(celebration.gameObject);
            celebration=null;confirming=false;modal.SetActive(true);yield break;
        }
        GetComponent<PurrscanML>().SaveConfirmedHistory(pendingImage,pendingFromCamera);
        PurrscanAudio.Complete();celebration.Saved();
        while(Time.realtimeSinceStartup-began<celebration.Duration)yield return null;
        var callback=confirmed;
        Clear();
        if(celebration)Destroy(celebration.gameObject);
        celebration=null;confirming=false;
        callback?.Invoke();
    }

    bool SaveConfirmed()
    {
        if(!PurrscanPreferences.Feedback){GetComponent<PurrscanML>().ShowMessage("Cat confirmed. Feedback saving is off.");return true;}
        string temporary=null;
        try
        {
            // Store exactly the resized pixels used for inference, with a stable content hash.
            var resized=new Texture2D(224,224,TextureFormat.RGB24,false);
            byte[] bytes;
            try
            {
                for(int y=0;y<224;y++)for(int x=0;x<224;x++)resized.SetPixel(x,y,pendingImage.GetPixelBilinear((x+.5f)/224f,(y+.5f)/224f));
                resized.Apply();bytes=resized.EncodeToPNG();
            }
            finally { Destroy(resized); }
            string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
            Directory.CreateDirectory(FeedbackDirectory);var destination=Path.Combine(FeedbackDirectory,hash);
            bool duplicate=Directory.Exists(destination);
            if(duplicate)
            {
                var old=JsonUtility.FromJson<Record>(File.ReadAllText(Path.Combine(destination,"metadata.json")));
                if(old.breed!=pendingBreed)throw new InvalidOperationException("This photo already has a different confirmed label.");
            }
            else
            {
                temporary=Path.Combine(FeedbackDirectory,".pending-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temporary);
                var record=new Record{breed=pendingBreed,predictedScore=pendingScore,fromCamera=pendingFromCamera,confirmedUtc=DateTime.UtcNow.ToString("o"),imageSha256=hash};
                File.WriteAllBytes(Path.Combine(temporary,"image.png"),bytes);
                File.WriteAllText(Path.Combine(temporary,"metadata.json"),JsonUtility.ToJson(record,true));
                Directory.Move(temporary,destination);temporary=null;
            }
            string name=pendingBreed.Replace("_cat","").Replace('_',' ');
            GetComponent<PurrscanML>().ShowMessage(name+" confirmed.\n"+(duplicate?"Photo already saved.":"Saved for future model training."));
            return true;
        }
        catch(Exception e)
        {
            question.text="Could not save the photo. Check device storage and try Yes again, or choose No.";
            Debug.LogException(e);return false;
        }
        finally
        {
            // Only remove files created by this attempt; never erase confirmed feedback.
            if(temporary!=null && Directory.Exists(temporary))
            {
                foreach(var file in Directory.GetFiles(temporary))File.Delete(file);
                Directory.Delete(temporary);
            }
        }
    }
    void Clear(){HasPending=false;pendingImage=null;confirmed=null;if(modal)modal.SetActive(false);}
    void OnDestroy(){if(modal)Destroy(modal);if(celebration)Destroy(celebration.gameObject);}
}
