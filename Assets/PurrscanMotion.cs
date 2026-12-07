using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class PurrscanMotion : MonoBehaviour
{
    public static void Reveal(GameObject page,float delay=0)
    {
        if(PurrscanPreferences.ReducedMotion)return;
        var motion=page.GetComponent<PurrscanMotion>();if(!motion)motion=page.AddComponent<PurrscanMotion>();
        motion.StartCoroutine(motion.Enter(delay));
    }
    IEnumerator Enter(float delay)
    {
        var group=GetComponent<CanvasGroup>();if(!group)group=gameObject.AddComponent<CanvasGroup>();
        group.alpha=0;group.interactable=false;group.blocksRaycasts=true;
        if(delay>0)yield return new WaitForSecondsRealtime(delay);
        float t=0;var end=Vector3.one;
        while(t<.26f)
        {
            t+=Time.unscaledDeltaTime;float k=1-Mathf.Pow(1-Mathf.Clamp01(t/.26f),3);
            group.alpha=k;transform.localScale=end*Mathf.Lerp(.975f,1,k);yield return null;
        }
        group.alpha=1;transform.localScale=end;group.interactable=true;
    }
}
public class PurrscanButtonMotion : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerEnterHandler,IPointerExitHandler
{
    Vector3 basis;float target=1;bool pressed;
    void Awake(){basis=transform.localScale;}
    void Start(){var button=GetComponent<UnityEngine.UI.Button>();if(button)button.onClick.AddListener(PurrscanAudio.Click);}
    void Update(){transform.localScale=PurrscanPreferences.ReducedMotion?basis:Vector3.Lerp(transform.localScale,basis*target,1-Mathf.Exp(-22*Time.unscaledDeltaTime));}
    public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left){pressed=true;target=.965f;}}
    public void OnPointerUp(PointerEventData e){pressed=false;target=1;}
    public void OnPointerEnter(PointerEventData e){if(!pressed)target=1.012f;}
    public void OnPointerExit(PointerEventData e){pressed=false;target=1;}
    void OnDisable(){pressed=false;target=1;transform.localScale=basis;}
}
