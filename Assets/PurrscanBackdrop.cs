using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class PurrscanBackdrop : MonoBehaviour
{
    Vector2 lastSize;
    bool lastNight;
    void OnEnable(){var raw=GetComponent<RawImage>();raw.texture=Resources.Load<Texture2D>("Navigation/background back");raw.raycastTarget=false;Tint();Fit();}
    void OnRectTransformDimensionsChange(){Fit();}
    void LateUpdate(){if(lastSize!=((RectTransform)transform).rect.size)Fit();if(lastNight!=PurrscanTheme.Night)Tint();}
    void Tint(){lastNight=PurrscanTheme.Night;GetComponent<RawImage>().color=new Color(1,1,1,lastNight?.07f:.28f);}
    void Fit()
    {
        var raw=GetComponent<RawImage>();if(!raw||!raw.texture)return;
        var size=((RectTransform)transform).rect.size;lastSize=size;if(size.x<=0||size.y<=0)return;
        float textureAspect=(float)raw.texture.width/raw.texture.height,viewAspect=size.x/size.y;
        float w=Mathf.Min(1,viewAspect/textureAspect),h=Mathf.Min(1,textureAspect/viewAspect);
        raw.uvRect=new Rect((1-w)*.5f,(1-h)*.5f,w,h);
    }
}
