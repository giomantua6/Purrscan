using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class PurrscanPhotoQualityValidation
{
    [MenuItem("Purrscan/Validate Smart Scan Check")]
    public static void Run()
    {
        var dark=new Texture2D(256,256,TextureFormat.RGB24,false);
        var sharp=new Texture2D(256,256,TextureFormat.RGB24,false);
        var small=new Texture2D(8,4,TextureFormat.RGB24,false);
        Texture2D crop=null;
        try
        {
            var pixels=new Color32[256*256];
            for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(12,12,12,255);
            dark.SetPixels32(pixels);dark.Apply();
            var d=PurrscanPhotoQuality.Assess(dark,new Rect(0,0,1,1));
            Check(d.dark&&d.soft&&!d.small,"Dark flat photo warning");
            for(int y=0;y<256;y++)for(int x=0;x<256;x++)
                pixels[y*256+x]=((x/8+y/8)%2==0)?new Color32(240,240,240,255):new Color32(80,80,80,255);
            sharp.SetPixels32(pixels);sharp.Apply();
            var a=PurrscanPhotoQuality.Assess(sharp,new Rect(0,0,1,1));
            Check(!a.dark&&!a.soft&&!a.small,"Bright detailed photo passes advisory checks");
            Check(PurrscanPhotoQuality.Assess(sharp,new Rect(.25f,.25f,.2f,.2f)).small,"Small crop warning");
            for(int y=0;y<4;y++)for(int x=0;x<8;x++)small.SetPixel(x,y,new Color(x/7f,y/3f,0));
            small.Apply();
            crop=PurrscanPhotoQuality.Crop(small,new Rect(.25f,.25f,.5f,.5f));
            Check(crop.width==4&&crop.height==2,"Crop dimensions");
            Check(Vector4.Distance(crop.GetPixel(0,0),small.GetPixel(2,1))<.01f,"Bottom-left pixel/orientation");
            Check(Vector4.Distance(crop.GetPixel(3,1),small.GetPixel(5,2))<.01f,"Top-right pixel/orientation");
            Check(PurrscanPhotoQuality.Crop(small,new Rect(0,0,1,1))==small,"Full photo keeps original ownership");
            var bounds=PurrscanPhotoQuality.PixelBounds(small,new Rect(-1,-1,3,3));
            Check(bounds.x==0&&bounds.y==0&&bounds.width==8&&bounds.height==4,"Crop clamps to source bounds");
            Directory.CreateDirectory("MLValidation");
            File.WriteAllText("MLValidation/smart-scan-validation.txt","PASS: lighting, detail, small crop, crop dimensions and orientation, full photo ownership, boundary clamp.\n");
            Debug.Log("Smart Scan Check validation passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(dark);UnityEngine.Object.DestroyImmediate(sharp);
            UnityEngine.Object.DestroyImmediate(small);if(crop)UnityEngine.Object.DestroyImmediate(crop);
        }
    }
    [MenuItem("Purrscan/Preview Smart Scan Check")]
    public static void Preview()
    {
        if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play mode first.");
        var camera=UnityEngine.Object.FindAnyObjectByType<PurrscanCamera>();
        if(!camera)throw new InvalidOperationException("Open the Camera page first.");
        camera.LoadUploadedPhoto(Path.GetFullPath("MLValidation/cat.jpg"));
    }
    [MenuItem("Purrscan/Validate Review Interaction")]
    public static void Interaction()
    {
        var review=UnityEngine.Object.FindAnyObjectByType<PurrscanScanReview>();
        Check(review,"Open Smart Scan Check first");
        Canvas.ForceUpdateCanvases();
        var gesture=review.GetComponentInChildren<PurrscanCropGesture>();
        var rt=(RectTransform)gesture.transform;
        var events=UnityEngine.EventSystems.EventSystem.current;
        Check(events,"Event system exists");
        Func<float,float,Vector2> point=(x,y)=>RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(new Vector3(rt.rect.xMin+rt.rect.width*x,rt.rect.yMin+rt.rect.height*y)));
        var e=new UnityEngine.EventSystems.PointerEventData(events){position=point(.2f,.25f)};
        var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();events.RaycastAll(e,hits);
        Check(hits.Count>0&&hits[0].gameObject==gesture.gameObject,"Photo receives pointer input");
        gesture.OnPointerDown(e);e.position=point(.8f,.75f);gesture.OnDrag(e);gesture.OnPointerUp(e);
        var region=review.Region;
        Check(Mathf.Abs(region.x-.2f)<.01f&&Mathf.Abs(region.y-.25f)<.01f&&Mathf.Abs(region.width-.6f)<.01f&&Mathf.Abs(region.height-.5f)<.01f,"Pointer coordinates select expected crop");
        Directory.CreateDirectory("MLValidation");
        File.WriteAllText("MLValidation/smart-scan-interaction.txt","PASS: photo raycast and crop pointer mapping.\n");
        Debug.Log("Smart Scan review interaction passed.");
    }
    static void Check(bool condition,string message){if(!condition)throw new Exception("Smart Scan Check: "+message);}
    [MenuItem("Purrscan/Validate Review Scan Handoff")]
    public static void Handoff()
    {
        var review=UnityEngine.Object.FindAnyObjectByType<PurrscanScanReview>();
        var camera=UnityEngine.Object.FindAnyObjectByType<PurrscanCamera>();
        Check(review&&camera,"Open the gallery reference preview first");
        var original=camera.CurrentPhoto;
        review.Select(new Rect(.2f,.25f,.6f,.5f));
        var bounds=PurrscanPhotoQuality.PixelBounds(original,review.Region);
        foreach(var button in review.GetComponentsInChildren<UnityEngine.UI.Button>())
            if(button.name=="Scan Selected Photo"){button.onClick.Invoke();break;}
        Check(!review.gameObject.activeSelf,"Review closes on scan");
        Check(camera.CurrentPhoto.width==bounds.width&&camera.CurrentPhoto.height==bounds.height,"Scanner receives selected crop");
        Check(!camera.LastInputWasCamera,"Gallery crop remains a gallery upload");
        File.WriteAllText("MLValidation/smart-scan-handoff.txt","PASS: scan action closes review, passes cropped texture, and preserves gallery source.\n");
        Debug.Log("Smart Scan review handoff passed.");
    }
}
