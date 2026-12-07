using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class PurrscanScanReview : MonoBehaviour
{
    Texture2D source;
    RawImage image;
    RectTransform selection;
    Text status,scanLabel;
    Action<Texture2D> accept;
    Action cancel,back;
    Rect region=new Rect(0,0,1,1);
    bool completed;
    public Rect Region=>region;
    public static PurrscanScanReview Show(Canvas canvas,Texture2D photo,bool fromCamera,Action<Texture2D> scan,Action retry,Action close)
    {
        var root=PurrscanUI.Content(canvas);
        var page=PurrscanUI.Panel(root,"Smart Scan Check",Vector2.zero,Vector2.one,PurrscanUI.Background);
        var review=page.AddComponent<PurrscanScanReview>();
        review.source=photo;review.accept=scan;review.cancel=retry;review.back=close;
        PurrscanDesign.Text(page.transform,"Review Heading","Smart Scan Check",new Vector2(.06f,.90f),new Vector2(.72f,.97f),34,true);
        PurrscanUI.Button(page.transform,"Cancel Review","Cancel",new Vector2(.75f,.91f),new Vector2(.94f,.97f),review.Cancel,false);
        PurrscanDesign.Text(page.transform,"Review Instructions","Drag a box around ONE cat, keeping its face and body visible. Cropping is optional.",new Vector2(.06f,.81f),new Vector2(.94f,.90f),23,false,TextAnchor.MiddleCenter);
        var frame=new GameObject("Review Photo Area",typeof(RectTransform));
        PurrscanUI.Place(frame,page.transform,new Vector2(.06f,.38f),new Vector2(.94f,.80f));
        var photoObject=new GameObject("Crop Photo",typeof(RectTransform),typeof(RawImage));
        PurrscanUI.Place(photoObject,frame.transform,Vector2.zero,Vector2.one);
        review.image=photoObject.GetComponent<RawImage>();review.image.texture=photo;
        var fit=photoObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=(float)photo.width/photo.height;
        var selection=new GameObject("Selected Crop",typeof(RectTransform));
        review.selection=PurrscanUI.Place(selection,photoObject.transform,Vector2.zero,Vector2.one);
        Border(selection.transform,new Vector2(0,0),new Vector2(1,0),new Vector2(0,3));
        Border(selection.transform,new Vector2(0,1),new Vector2(1,1),new Vector2(0,3));
        Border(selection.transform,new Vector2(0,0),new Vector2(0,1),new Vector2(3,0));
        Border(selection.transform,new Vector2(1,0),new Vector2(1,1),new Vector2(3,0));
        photoObject.AddComponent<PurrscanCropGesture>().review=review;
        review.status=PurrscanDesign.Text(page.transform,"Photo Quality","",new Vector2(.06f,.20f),new Vector2(.94f,.37f),23,false,TextAnchor.MiddleCenter);
        var scanButton=PurrscanUI.Button(page.transform,"Scan Selected Photo","Scan photo",new Vector2(.06f,.115f),new Vector2(.94f,.19f),review.Scan);
        review.scanLabel=scanButton.GetComponentInChildren<Text>();
        PurrscanUI.Button(page.transform,"Retake Review",fromCamera?"Retake":"Choose another",new Vector2(.06f,.025f),new Vector2(.48f,.10f),review.Retry,false);
        PurrscanUI.Button(page.transform,"Reset Crop","Use full photo",new Vector2(.52f,.025f),new Vector2(.94f,.10f),()=>review.Select(new Rect(0,0,1,1)),false);
        review.Select(new Rect(0,0,1,1));return review;
    }
    static void Border(Transform parent,Vector2 min,Vector2 max,Vector2 thickness)
    {
        var go=PurrscanUI.Panel(parent,"Crop Border",min,max,PurrscanUI.Orange);
        go.GetComponent<Image>().raycastTarget=false;go.GetComponent<RectTransform>().sizeDelta=thickness;
    }
    public bool Point(PointerEventData e,out Vector2 point)
    {
        Vector2 local;var rect=image.rectTransform;
        point=Vector2.zero;
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,e.position,e.pressEventCamera,out local))return false;
        point=new Vector2(Mathf.Clamp01((local.x-rect.rect.xMin)/rect.rect.width),Mathf.Clamp01((local.y-rect.rect.yMin)/rect.rect.height));
        return true;
    }
    public void Select(Rect value,bool assess=true)
    {
        region=value;selection.anchorMin=value.min;selection.anchorMax=value.max;
        selection.offsetMin=selection.offsetMax=Vector2.zero;
        if(!assess)return;
        var quality=PurrscanPhotoQuality.Assess(source,region);
        status.text=quality.Message;
        scanLabel.text=quality.HasWarning?"Scan anyway":"Scan photo";
    }
    void Scan()
    {
        if(completed)return;
        Texture2D chosen;
        try{chosen=PurrscanPhotoQuality.Crop(source,region);}
        catch(Exception e){status.text="Could not crop this photo. Try Use full photo or choose another.";Debug.LogException(e);return;}
        completed=true;gameObject.SetActive(false);Destroy(gameObject);accept(chosen);
    }
    void Retry()
    {
        if(completed)return;completed=true;gameObject.SetActive(false);Destroy(gameObject);cancel();
    }
    void Cancel()
    {
        if(completed)return;completed=true;gameObject.SetActive(false);Destroy(gameObject);back();
    }
}

public class PurrscanCropGesture : MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler
{
    public PurrscanScanReview review;
    Vector2 start;bool down;
    Rect current;
    public void OnPointerDown(PointerEventData e)
    {
        if(e.button!=PointerEventData.InputButton.Left)return;
        down=review.Point(e,out start);current=review.Region;
    }
    public void OnDrag(PointerEventData e)
    {
        Vector2 end;if(!down||!review.Point(e,out end))return;
        var min=Vector2.Min(start,end);var max=Vector2.Max(start,end);
        if(max.x-min.x<.06f||max.y-min.y<.06f)return;
        current=Rect.MinMaxRect(min.x,min.y,max.x,max.y);review.Select(current,false);
    }
    public void OnPointerUp(PointerEventData e)
    {
        if(!down)return;
        // Capture the final position even for a swipe between two rendered frames.
        OnDrag(e);down=false;review.Select(current);
    }
    void OnDisable(){down=false;}
}
