using UnityEngine;
using UnityEngine.UI;
public class PurrscanAccessibility : MonoBehaviour
{
    float next;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Launch(){var go=new GameObject("Accessibility");DontDestroyOnLoad(go);go.AddComponent<PurrscanAccessibility>();}
    void Update()
    {
        if(Time.unscaledTime<next)return;next=Time.unscaledTime+.3f;
        foreach(var text in Object.FindObjectsByType<Text>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(!text.GetComponent<PurrscanAccessibleText>())text.gameObject.AddComponent<PurrscanAccessibleText>();
    }
}
public class PurrscanAccessibleText : MonoBehaviour
{
    Text text;int size,min,max;bool fit;bool? applied;
    void Start(){text=GetComponent<Text>();size=text.fontSize;min=text.resizeTextMinSize;max=text.resizeTextMaxSize;fit=text.resizeTextForBestFit;Apply();}
    void Update(){if(text&&applied!=PurrscanPreferences.LargerText)Apply();}
    void Apply()
    {
        bool large=PurrscanPreferences.LargerText;applied=large;
        text.fontSize=large?Mathf.RoundToInt(size*1.2f):size;text.resizeTextForBestFit=large||fit;
        text.resizeTextMinSize=large?(fit?min:size):min;text.resizeTextMaxSize=large?Mathf.RoundToInt((fit?max:size)*1.2f):max;
    }
}
