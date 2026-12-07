using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class PurrscanIOSBuild : IPreprocessBuildWithReport
{
    public int callbackOrder=>10;

    [MenuItem("Purrscan/iOS/Configure iPhone")]
    public static void Configure()
    {
        PlayerSettings.iOS.cameraUsageDescription="Purrscan uses your camera to photograph a cat and suggest possible breeds.";
        PlayerSettings.iOS.applicationDisplayName="Purrscan";
        PlayerSettings.iOS.targetDevice=iOSTargetDevice.iPhoneOnly;
        PlayerSettings.iOS.sdkVersion=iOSSdkVersion.DeviceSDK;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS,ScriptingImplementation.IL2CPP);
        string identifier=PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS);
        if(string.IsNullOrEmpty(identifier)||identifier.Contains("DefaultCompany"))
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS,"com.purrscan.app");
        if(string.IsNullOrEmpty(PlayerSettings.iOS.buildNumber)||PlayerSettings.iOS.buildNumber=="0")
            PlayerSettings.iOS.buildNumber="1";
        Debug.Log("Purrscan iPhone settings configured. Set your own unique bundle ID and Apple signing team before distribution.");
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        if(report.summary.platform==BuildTarget.iOS)Configure();
    }

    [MenuItem("Purrscan/iOS/Export Xcode Project")]
    public static void Export()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play mode before exporting.");
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS,BuildTarget.iOS))
            throw new BuildFailedException("Install iOS Build Support for Unity 6000.4.5f1 in Unity Hub. Final compilation and signing require Xcode on macOS, or a macOS cloud build.");
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.iOS)
            throw new BuildFailedException("In File > Build Profiles, switch the active platform to iOS and wait for importing to finish, then export again.");
        Configure();
        string output=Path.GetFullPath("build/iOS-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        if(Directory.Exists(output))throw new BuildFailedException("Export folder already exists: "+output);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes=new[]{"Assets/Scenes/MainMenu.unity","Assets/Scenes/SampleScene.unity"},
            locationPathName=output,target=BuildTarget.iOS,options=BuildOptions.StrictMode
        });
        if(report.summary.result!=BuildResult.Succeeded)
            throw new BuildFailedException("iOS export failed: "+report.summary.result);
        Debug.Log("Xcode project exported to "+output+". Compile, sign, and test on a Mac before distributing.");
    }
}
