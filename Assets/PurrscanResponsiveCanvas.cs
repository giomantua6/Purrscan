using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public class PurrscanResponsiveCanvas : MonoBehaviour
{
    public static readonly Vector2 DesignSize=new Vector2(720,1280);
    public bool fillAvailable;
    RectTransform frame;
    Image background;
    Vector2 lastScreen,lastCanvas;
    Rect lastSafe;
    public RectTransform Frame {get{Ensure();return frame;}}
    void OnEnable(){Ensure();Refit();}
    void LateUpdate()
    {
        var size=new Vector2(Screen.width,Screen.height);var canvas=((RectTransform)transform).rect.size;
        if(size!=lastScreen || canvas!=lastCanvas || Screen.safeArea!=lastSafe)Refit();
    }
    void Ensure()
    {
        if(!background)
        {
            var go=new GameObject("Full Bleed Background",typeof(RectTransform),typeof(Image));go.transform.SetParent(transform,false);
            var rt=go.GetComponent<RectTransform>();rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
            background=go.GetComponent<Image>();background.color=PurrscanUI.Background;background.raycastTarget=false;PurrscanUI.Backdrop(go);go.transform.SetAsFirstSibling();
        }
        if(!frame)
        {
            var go=new GameObject("Safe Layout",typeof(RectTransform));go.transform.SetParent(transform,false);frame=go.GetComponent<RectTransform>();
            frame.anchorMin=frame.anchorMax=Vector2.zero;frame.pivot=new Vector2(.5f,.5f);frame.sizeDelta=DesignSize;
        }
        frame.gameObject.SetActive(true);background.gameObject.SetActive(true);
    }
    public void SetBackground(Color color){Ensure();background.color=color;}
    public void MigrateExistingChildren()
    {
        Ensure();
        for(int i=transform.childCount-1;i>=0;i--)
        {
            var child=transform.GetChild(i);if(child==frame || child==background.transform)continue;
            child.SetParent(frame,false);
        }
        background.transform.SetAsFirstSibling();frame.SetAsLastSibling();Refit();
    }
    public static Rect SafeRect(Vector2 screen,Rect safe)
    {
        if(screen.x<=0||screen.y<=0)return new Rect(0,0,1,1);
        if(safe.width<=0||safe.height<=0)safe=new Rect(Vector2.zero,screen);
        float x0=Mathf.Clamp(safe.xMin,0,screen.x),y0=Mathf.Clamp(safe.yMin,0,screen.y);
        float x1=Mathf.Clamp(safe.xMax,x0,screen.x),y1=Mathf.Clamp(safe.yMax,y0,screen.y);
        return new Rect(x0/screen.x,y0/screen.y,(x1-x0)/screen.x,(y1-y0)/screen.y);
    }
    public static Rect FitRect(Rect available)
    {
        float scale=Mathf.Max(0,Mathf.Min(available.width/DesignSize.x,available.height/DesignSize.y));
        var size=DesignSize*scale;return new Rect(available.center-size*.5f,size);
    }
    public void Refit()
    {
        Ensure();lastScreen=new Vector2(Screen.width,Screen.height);lastCanvas=((RectTransform)transform).rect.size;lastSafe=Screen.safeArea;
        ApplyLayout(lastScreen,lastSafe,lastCanvas);
    }
    // Also used by Editor layout checks with simulated screen/cutout dimensions.
    public Rect ApplyLayout(Vector2 screen,Rect safe,Vector2 canvasSize)
    {
        Ensure();var normalized=SafeRect(screen,safe);
        var available=new Rect(Vector2.Scale(normalized.position,canvasSize),Vector2.Scale(normalized.size,canvasSize));
        var target=fillAvailable?available:FitRect(available);frame.anchoredPosition=target.center;frame.sizeDelta=fillAvailable?new Vector2(DesignSize.x,DesignSize.x*available.height/Mathf.Max(1,available.width)):DesignSize;
        frame.localScale=Vector3.one*(target.width/DesignSize.x);return target;
    }
}
