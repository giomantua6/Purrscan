using UnityEngine;
using UnityEngine.UI;
public class MenuManager:MonoBehaviour
{
    public Button startButton,settingsButton,exitButton;
    public string cameraSceneName="SampleScene";
    Canvas canvas;
    void Awake()
    {
        canvas=startButton?startButton.GetComponentInParent<Canvas>():FindAnyObjectByType<Canvas>();
        if(!canvas)return;
        foreach(Transform child in canvas.transform)child.gameObject.SetActive(false);
        PurrscanUI.Content(canvas,PurrscanUI.Background);
        canvas.GetComponent<PurrscanResponsiveCanvas>().fillAvailable=true;
        ShowPage(PurrscanRoutes.ConsumePage());
    }
    public void ShowPage(PurrscanRoutes.Page page)
    {
        if(!canvas)canvas=FindAnyObjectByType<Canvas>();if(!canvas)return;
        var root=PurrscanUI.Content(canvas);
        for(int i=root.childCount-1;i>=0;i--){var child=root.GetChild(i);child.name="Closing "+child.name;child.gameObject.SetActive(false);Destroy(child.gameObject);}
        switch(page)
        {
            case PurrscanRoutes.Page.Companion:PurrscanCompanion.Show(canvas);break;
            case PurrscanRoutes.Page.CatDex:PurrscanAppUI.CatDex(canvas);break;
            case PurrscanRoutes.Page.History:PurrscanAppUI.History(canvas);break;
            case PurrscanRoutes.Page.Settings:PurrscanAppUI.Settings(canvas);break;
            default:page=PurrscanRoutes.Page.Home;PurrscanAppUI.Home(canvas);break;
        }
        PurrscanRoutes.Navigation(canvas,page);
    }
    public void StartCamera()=>PurrscanRoutes.Go(PurrscanRoutes.Page.Camera);
    public void OpenCatDex()=>PurrscanRoutes.Go(PurrscanRoutes.Page.CatDex);
    public void OpenSettings()=>PurrscanRoutes.Go(PurrscanRoutes.Page.Settings);
    public void RefreshThemeIcon(){}
    public void ExitApp(){Application.Quit();}
}
