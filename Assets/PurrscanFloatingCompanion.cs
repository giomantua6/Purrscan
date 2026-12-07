using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Recreated by the shared navigation in each scene, so it uses the current safe layout
// without adding another Canvas that could interfere with the app's canvas lookups.
public class PurrscanFloatingCompanion : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IDragHandler
{
    static Vector2 position=new Vector2(.76f,.26f);
    RectTransform dock,area;
    PurrscanCompanionInteraction interaction;
    Vector2 pressedAt;
    bool dragging,pressed;
    public static void Show(Transform root,PurrscanRoutes.Page page)
    {
        var old=root.Find("Floating Companion");
        if(old){old.gameObject.SetActive(false);Destroy(old.gameObject);}
        if(page==PurrscanRoutes.Page.Companion||!PurrscanPreferences.CompanionFollows)return;
        var go=new GameObject("Floating Companion",typeof(RectTransform));
        var dock=PurrscanUI.Place(go,root,position,position);
        dock.sizeDelta=new Vector2(250,270);
        ClampDock(dock,root as RectTransform);
        var speech=PurrscanCompanion.ChatBubble(dock,true,new Vector2(-.10f,.47f),new Vector2(1.10f,1.04f));
        
        var body=new GameObject("Floating Cat Body",typeof(RectTransform));
        PurrscanUI.Place(body,dock,new Vector2(.08f,-.06f),new Vector2(.92f,.66f));
        var image=PurrscanCompanion.Portrait(body.transform,PurrscanCompanion.Selected,Vector2.zero,Vector2.one);
        var interaction=go.AddComponent<PurrscanCompanionInteraction>();
        interaction.compact=true;interaction.Initialize(PurrscanCompanion.Selected,image,body.GetComponent<RectTransform>(),speech);
        interaction.ConfigureGuide(page);
        image.raycastTarget=true;
        var touch=image.gameObject.AddComponent<PurrscanFloatingCompanion>();
        touch.dock=dock;touch.area=root as RectTransform;touch.interaction=interaction;
    }
    public static void Teach(Transform root,PurrscanRoutes.Page page)
    {
        var dock=root.Find("Floating Companion");
        if(!dock||!dock.gameObject.activeInHierarchy)return;
        var guide=dock.GetComponent<PurrscanCompanionInteraction>();
        if(guide)guide.ConfigureGuide(page);
    }
    public void OnPointerDown(PointerEventData e)
    {
        if(e.button!=PointerEventData.InputButton.Left)return;
        pressed=true;dragging=false;pressedAt=e.position;
    }
    public void OnDrag(PointerEventData e)
    {
        if(!pressed)return;
        if(Vector2.Distance(pressedAt,e.position)>12)dragging=true;
        if(!dragging)return;
        Vector2 local;
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(area,e.position,e.pressEventCamera,out local))return;
        var rect=area.rect;
        position=new Vector2((local.x-rect.xMin)/rect.width,(local.y-rect.yMin)/rect.height);
        ClampDock(dock,area);
    }
    public void OnPointerUp(PointerEventData e)
    {
        if(!pressed)return;pressed=false;
        if(!dragging)interaction.NextGuideTip();
    }
    static void ClampDock(RectTransform target,RectTransform bounds)
    {
        if(!bounds||bounds.rect.width<=0||bounds.rect.height<=0)return;
        float x=Mathf.Min(.5f,155/bounds.rect.width);
        float bottom=Mathf.Min(.5f,.10f+145/bounds.rect.height);
        float top=Mathf.Max(bottom,1-150/bounds.rect.height);
        position=new Vector2(Mathf.Clamp(position.x,x,1-x),Mathf.Clamp(position.y,bottom,top));
        target.anchorMin=target.anchorMax=position;target.anchoredPosition=Vector2.zero;
    }
    void OnDisable(){pressed=false;}
}
