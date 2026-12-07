using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(GridLayoutGroup))]
public class PurrscanDexGrid : MonoBehaviour
{
    public int itemCount;
    public float heightRatio=1;
    bool resizing;
    void OnEnable(){Refresh();}
    void OnRectTransformDimensionsChange(){Refresh();}
    public void Refresh()
    {
        if(resizing)return;var rt=GetComponent<RectTransform>();var grid=GetComponent<GridLayoutGroup>();if(!rt||!grid||rt.rect.width<1)return;
        resizing=true;
        try
        {
            float side=Mathf.Max(1,(rt.rect.width-grid.padding.horizontal-grid.spacing.x)*.5f);
            var size=new Vector2(side,side*heightRatio);if((grid.cellSize-size).sqrMagnitude>.1f)grid.cellSize=size;
            int rows=Mathf.CeilToInt(itemCount/2f);float height=grid.padding.vertical+rows*size.y+Mathf.Max(0,rows-1)*grid.spacing.y;
            if(Mathf.Abs(rt.sizeDelta.y-height)>.1f)rt.sizeDelta=new Vector2(rt.sizeDelta.x,height);
        }
        finally{resizing=false;}
    }
}
