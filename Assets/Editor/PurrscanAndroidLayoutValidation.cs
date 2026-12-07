using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class PurrscanAndroidLayoutValidation
{
    static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../MLValidation"));
    static string Flag=>Path.Combine(Root,"validate-android-layout.flag");
    [Serializable] class CaseResult {public string name;public int width,height;public bool safeFrameInside,buttonsInside,twoColumns,squareCards,allCardsPresent;public float scale;}
    [Serializable] class Report {public bool passed,portraitBuildConfigured;public int profilesChecked;public string checkedUtc,error;public List<string> textOverflow=new List<string>();public List<CaseResult> cases=new List<CaseResult>();}
    struct Device {public string name;public Vector2 size;public Rect safe;public Device(string n,int w,int h,int left=0,int bottom=0,int right=0,int top=0){name=n;size=new Vector2(w,h);safe=new Rect(left,bottom,w-left-right,h-top-bottom);}}
    static PurrscanAndroidLayoutValidation(){EditorApplication.update+=Update;}
    [MenuItem("Purrscan/Validate Android Screen Layouts")]
    static void Request(){Directory.CreateDirectory(Root);File.WriteAllText(Flag,"run");}
    static void Update()
    {
        if(!File.Exists(Flag)||EditorApplication.isCompiling||EditorApplication.isUpdating||!EditorApplication.isPlaying)return;
        File.Delete(Flag);Run();
    }
    static bool Inside(Rect outer,Rect inner)=>inner.xMin>=outer.xMin-.5f&&inner.yMin>=outer.yMin-.5f&&inner.xMax<=outer.xMax+.5f&&inner.yMax<=outer.yMax+.5f;
    static bool ButtonsInside(Canvas canvas,Rect safe)
    {
        var corners=new Vector3[4];var size=((RectTransform)canvas.transform).rect.size;
        foreach(var button in canvas.GetComponentsInChildren<Button>())
        {
            button.GetComponent<RectTransform>().GetWorldCorners(corners);
            foreach(var corner in corners)
            {
                var p=(Vector2)canvas.transform.InverseTransformPoint(corner)+size*.5f;
                if(p.x<safe.xMin-.5f||p.x>safe.xMax+.5f||p.y<safe.yMin-.5f||p.y>safe.yMax+.5f)return false;
            }
        }
        return true;
    }
    static void Run()
    {
        var report=new Report{checkedUtc=DateTime.UtcNow.ToString("o")};GameObject test=null;
        try
        {
            PurrscanAndroidLayoutSettings.Configure();report.portraitBuildConfigured=PlayerSettings.defaultInterfaceOrientation==UIOrientation.Portrait;
            var devices=new[]{new Device("Small 3:2",320,480),new Device("Compact 16:9",360,640),new Device("WVGA",480,800,0,24,0,24),new Device("HD portrait",720,1280,0,48,0,28),new Device("Full HD",1080,1920,0,96,0,72),new Device("19.5:9 notch",1080,2340,0,100,0,110),new Device("20:9 punch-hole",1080,2400,0,110,0,120),new Device("Tall 21:9",1080,2520,0,100,0,120),new Device("QHD tall",1440,3200,0,120,0,140),new Device("Tablet portrait",1536,2048,0,48,0,64),new Device("Foldable inner",1768,2208,0,90,0,90),new Device("Landscape window fallback",1920,1080,96,72,72,48),new Device("Resized window",600,900,0,40,0,40)};
            foreach(var d in devices)
            {
                test=new GameObject("Hidden Android layout test",typeof(RectTransform),typeof(Canvas));var canvas=test.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.enabled=false;test.GetComponent<RectTransform>().sizeDelta=d.size;
                PurrscanViews.CatDex(canvas);var responsive=test.GetComponent<PurrscanResponsiveCanvas>();var fit=responsive.ApplyLayout(d.size,d.safe,d.size);Canvas.ForceUpdateCanvases();
                var grid=test.GetComponentInChildren<GridLayoutGroup>();
                report.cases.Add(new CaseResult{name=d.name,width=(int)d.size.x,height=(int)d.size.y,safeFrameInside=Inside(d.safe,fit),buttonsInside=ButtonsInside(canvas,d.safe),twoColumns=grid.constraintCount==2,squareCards=Mathf.Abs(grid.cellSize.x-grid.cellSize.y)<.1f,allCardsPresent=grid.transform.childCount==BreedCatalog.All.Length,scale=responsive.Frame.localScale.x});
                UnityEngine.Object.DestroyImmediate(test);test=null;
            }
            test=new GameObject("Hidden profile safe layout test",typeof(RectTransform),typeof(Canvas));var profileCanvas=test.GetComponent<Canvas>();profileCanvas.renderMode=RenderMode.WorldSpace;profileCanvas.enabled=false;test.GetComponent<RectTransform>().sizeDelta=new Vector2(720,1280);
            foreach(var breed in BreedCatalog.All)
            {
                PurrscanViews.Details(profileCanvas,breed.id,null,"Responsive layout check",null,false);Canvas.ForceUpdateCanvases();var page=test.transform.Find("Safe Layout/Breed Details").gameObject;
                foreach(var text in page.GetComponentsInChildren<Text>())if(text.preferredHeight>text.rectTransform.rect.height+5)report.textOverflow.Add(breed.id+" / "+text.name);
                report.profilesChecked++;UnityEngine.Object.DestroyImmediate(page);
            }
            report.passed=report.portraitBuildConfigured&&report.textOverflow.Count==0&&report.cases.All(c=>c.safeFrameInside&&c.buttonsInside&&c.twoColumns&&c.squareCards&&c.allCardsPresent);
        }
        catch(Exception e){report.error=e.ToString();Debug.LogException(e);}
        finally
        {
            if(test)UnityEngine.Object.DestroyImmediate(test);
            Directory.CreateDirectory(Root);File.WriteAllText(Path.Combine(Root,"android-layout-validation.json"),JsonUtility.ToJson(report,true));Debug.Log("Purrscan Android layout checks: "+(report.passed?"passed":"failed"));
        }
    }
}
