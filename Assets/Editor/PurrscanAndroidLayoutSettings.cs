using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class PurrscanAndroidLayoutSettings : IPreprocessBuildWithReport
{
    public int callbackOrder=>0;
    [InitializeOnLoadMethod]
    static void Initialize(){EditorApplication.delayCall+=Configure;}
    [MenuItem("Purrscan/Configure Android Portrait Layout")]
    public static void Configure()
    {
        if(PlayerSettings.defaultInterfaceOrientation!=UIOrientation.Portrait)PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        if(!PlayerSettings.allowedAutorotateToPortrait)PlayerSettings.allowedAutorotateToPortrait=true;
        if(PlayerSettings.allowedAutorotateToPortraitUpsideDown)PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        if(PlayerSettings.allowedAutorotateToLandscapeLeft)PlayerSettings.allowedAutorotateToLandscapeLeft=false;
        if(PlayerSettings.allowedAutorotateToLandscapeRight)PlayerSettings.allowedAutorotateToLandscapeRight=false;
        if(!PlayerSettings.Android.renderOutsideSafeArea)PlayerSettings.Android.renderOutsideSafeArea=true;
    }
    public void OnPreprocessBuild(BuildReport report){if(report.summary.platform==BuildTarget.Android)Configure();}
}
