using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.InferenceEngine;

// Both exported models accept NHWC RGB pixels in [0,255]; normalization is in the models.
public class PurrscanML : MonoBehaviour
{
    [Tooltip("True for training labels [cat, notcat]. Change if your training used the reverse order.")]
    public bool sigmoidMeansNotCat = true;
    [Range(0.5f,1f)] public float catThreshold = 0.65f;
    [Range(0f,1f)] public float breedThreshold = 0.55f;
    public string Status { get; private set; } = "Capture a cat to scan";
    public bool IsBusy { get; private set; }
    public List<PurrscanPrediction> LastPredictions {get;private set;}=new List<PurrscanPrediction>();
    public string LastScanId {get;private set;}
    public string LastOutcome {get;private set;}="error";
    public float LastCatScore {get;private set;}
    public event Action<string,float,bool> BreedRecognized;
    PurrscanFeedback feedback;
    public bool IsAwaitingConfirmation => feedback && feedback.HasPending;
    Worker detector, classifier;
    string[] labels;
    Text statusText;
    [Serializable] class LabelList { public string[] labels; }

    void EnsureReady()
    {
        if (detector != null && classifier != null) return;
        var cat = Resources.Load<ModelAsset>("PurrscanML/cat_detector");
        var breed = Resources.Load<ModelAsset>("PurrscanML/cat_breed");
        var names = Resources.Load<TextAsset>("PurrscanML/breed_labels");
        if (!cat || !breed || !names) throw new InvalidOperationException("ML models are missing. Export both ONNX models first.");
        labels = JsonUtility.FromJson<LabelList>(names.text).labels;
        detector = new Worker(ModelLoader.Load(cat), BackendType.CPU);
        classifier = new Worker(ModelLoader.Load(breed), BackendType.CPU);
    }
    void Start()
    {
        var camera = GetComponent<PurrscanCamera>();
        if (camera && camera.photoPreview)
        {
            var canvas = camera.photoPreview.GetComponentInParent<Canvas>();
            var go = new GameObject("Scan Result", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(PurrscanUI.Content(canvas), false);
            statusText = go.GetComponent<Text>();
            statusText.font = PurrscanUI.BodyFont;
            statusText.fontSize = 22; statusText.alignment = TextAnchor.MiddleCenter;
            statusText.color = PurrscanUI.Ink; statusText.raycastTarget = false;

            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = new Vector2(.04f,.105f);
            rt.anchorMax = new Vector2(.96f,.145f); rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
        feedback = GetComponent<PurrscanFeedback>();
        if (!feedback) feedback = gameObject.AddComponent<PurrscanFeedback>();
        SetStatus(Status);
    }
    void SetStatus(string message) { Status = message; if (statusText) statusText.text = message; Debug.Log("Purrscan: " + message); }
    public void ShowMessage(string message) { SetStatus(message); }
    public void ClearResult() { if (!IsBusy && !IsAwaitingConfirmation) SetStatus("Capture a cat to scan"); }
    // Gallery callers must pass false; camera captures pass true.
    public void Scan(Texture2D image, bool fromCamera)
    {
        if (!IsBusy && !IsAwaitingConfirmation && image) StartCoroutine(ScanRoutine(image, fromCamera));
    }
    IEnumerator ScanRoutine(Texture2D image, bool fromCamera)
    {
        IsBusy = true;LastScanId=null; SetStatus("Scanning...");
        yield return null;
        try { Evaluate(image, fromCamera); }
        catch (Exception e) { SetStatus("Scan unavailable. Please try again."); Debug.LogException(e); }
        finally { IsBusy = false; }
    }
    public void SaveConfirmedHistory(Texture2D image,bool fromCamera)
    {
        if(!string.IsNullOrEmpty(LastScanId))return;
        LastScanId=PurrscanHistory.Add(image,fromCamera,LastOutcome,LastCatScore,LastPredictions,true);
    }
    public void Evaluate(Texture2D image, bool fromCamera)
    {
        if (IsAwaitingConfirmation) return;
        LastPredictions=new List<PurrscanPrediction>();LastOutcome="error";LastCatScore=0;
        EnsureReady();
        var pixels = new float[224*224*3];
        // Unity texture rows start at the bottom; Keras image rows start at the top.
        for (int y=0;y<224;y++) for (int x=0;x<224;x++)
        {
            var c = image.GetPixelBilinear((x+.5f)/224f, 1f-(y+.5f)/224f);
            int i=(y*224+x)*3; pixels[i]=c.r*255; pixels[i+1]=c.g*255; pixels[i+2]=c.b*255;
        }
        using var input = new Tensor<float>(new TensorShape(1,224,224,3), pixels);
        detector.Schedule(input);
        var scores = ((Tensor<float>)detector.PeekOutput()).DownloadToArray();
        if (scores.Length != 1) throw new InvalidOperationException("Expected one detector output.");
        float catScore = sigmoidMeansNotCat ? 1f-scores[0] : scores[0];
        LastCatScore=catScore;
        if (float.IsNaN(catScore) || float.IsInfinity(catScore) || catScore < catThreshold) { LastOutcome="not_cat";PurrscanAudio.NotCat();SetStatus("No cat confidently detected. Try a clearer photo of one cat.");Unconfirmed(image,fromCamera,"No cat confidently detected. Try a clearer photo of one cat."); return; }
        classifier.Schedule(input);
        var breeds = ((Tensor<float>)classifier.PeekOutput()).DownloadToArray();
        if (breeds.Length != labels.Length) throw new InvalidOperationException("Breed labels do not match model outputs.");
        LastPredictions=PurrscanPrediction.Rank(labels,breeds);
        if(LastPredictions.Count==0){LastOutcome="uncertain";SetStatus("Cat detected, but no reliable breed scores are available.");Unconfirmed(image,fromCamera,Status);return;}
        int best=Array.IndexOf(labels,LastPredictions[0].breed);
        if (breeds[best]<breedThreshold) { LastOutcome="uncertain";SetStatus("Cat detected! Unable to confidently identify the breed.");Unconfirmed(image,fromCamera,"These matches are below the confirmation threshold. Try another photo."); return; }
        LastOutcome="identified";
        string name = labels[best].Replace("_cat", "").Replace('_',' ');
        SetStatus($"Possible breed: {name}\nModel score: {breeds[best]:P0}");
        if(!GetComponent<PurrscanCamera>())return;
        if (!feedback) feedback = gameObject.AddComponent<PurrscanFeedback>();
        feedback.Ask(image, labels[best], breeds[best], fromCamera,
            () => {
                GetComponent<PurrscanCamera>().ShowBreedDetails(labels[best], breeds[best], fromCamera, image);
                BreedRecognized?.Invoke(labels[best], breeds[best], fromCamera);
            });
    }
    void Unconfirmed(Texture2D image,bool fromCamera,string note)
    {
        var camera=GetComponent<PurrscanCamera>();if(!camera||!Application.isPlaying)return;
        var page=PurrscanResults.Show(camera.photoPreview.GetComponentInParent<Canvas>(),image,LastPredictions,"Scan results",fromCamera?"Camera scan":"Uploaded image",note);
        PurrscanUI.Button(page.transform,"Try Again","Try another photo",new Vector2(.06f,.025f),new Vector2(.94f,.08f),()=>{Destroy(page);camera.RetakePhoto();});
        PurrscanUI.Button(page.transform,"Correct Breed","Correct breed",new Vector2(.06f,.09f),new Vector2(.48f,.15f),()=>PurrscanCorrections.Show(camera.photoPreview.GetComponentInParent<Canvas>(),image,fromCamera,LastPredictions,()=>{ShowMessage("Unverified correction saved separately.");Destroy(page);}),false).GetComponentInChildren<UnityEngine.UI.Text>().fontSize=22;
        if(LastPredictions.Count>0)PurrscanUI.Button(page.transform,"Compare Breeds","Compare traits",new Vector2(.52f,.09f),new Vector2(.94f,.15f),()=>PurrscanCorrections.Compare(camera.photoPreview.GetComponentInParent<Canvas>(),LastPredictions),false).GetComponentInChildren<UnityEngine.UI.Text>().fontSize=22;
    }
    void OnDestroy() { StopAllCoroutines(); detector?.Dispose(); classifier?.Dispose(); }
}
