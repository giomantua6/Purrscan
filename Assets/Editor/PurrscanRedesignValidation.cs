using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class PurrscanRedesignValidation
{
    [MenuItem("Purrscan/Validate Redesign Data")]
    public static void Run()
    {
        if(!EditorApplication.isPlaying)throw new InvalidOperationException("Run the validation in Play mode.");
        bool history=PurrscanPreferences.History;string previous=PurrscanHistory.TestRoot;
        var parent=Path.GetFullPath(Path.Combine(Application.dataPath,"../.utmp"));
        var folder=Path.Combine(parent,"history-check-"+Guid.NewGuid().ToString("N"));
        var image=new Texture2D(4,4,TextureFormat.RGB24,false);image.SetPixels(new Color[16]);image.Apply();
        try
        {
            var names=new[]{"bengal_cat","persian_cat","puspin_cat","sphynx_cat","birman_cat"};
            var values=new[]{.48f,.21f,.21f,float.NaN,float.PositiveInfinity};
            var top=PurrscanPrediction.Rank(names,values);
            Check(top.Count==3 && top[0].breed==names[0] && top[1].breed==names[1] && top[2].breed==names[2],"Stable top-three ranking and non-finite filtering");
            Check(Mathf.Approximately(top[0].score,.48f),"Original model score preserved");
            PurrscanHistory.TestRoot=folder;PurrscanPreferences.History=true;
            foreach(var outcome in new[]{"identified","not_cat","uncertain","error","rejected"})
                Check(PurrscanHistory.Add(image,true,outcome,.95f,top)==null,"Unconfirmed "+outcome+" is not saved");
            Check(!Directory.Exists(folder),"Unconfirmed scans create no history files or thumbnails");
            Check(PurrscanHistory.Add(image,true,"uncertain",.95f,top,true)==null,"Uncertain scan cannot be confirmed into history");
            var id=PurrscanHistory.Add(image,true,"identified",.95f,top,true);
            var stored=PurrscanHistory.All();Check(stored.Count==1 && stored[0].id==id && stored[0].predictions.Count==3,"History JSON round trip");
            var thumb=PurrscanHistory.Load(stored[0]);Check(thumb!=null,"History thumbnail reload");if(thumb)UnityEngine.Object.Destroy(thumb);
            PurrscanHistory.Confirm(id);Check(PurrscanHistory.All()[0].confirmed,"Confirmation status persisted");
            PurrscanPreferences.History=false;Check(PurrscanHistory.Add(image,false,"identified",.95f,top,true)==null && PurrscanHistory.All().Count==1,"History opt-out prevents confirmed storage");
            PurrscanPreferences.History=true;
            for(int i=0;i<101;i++)PurrscanHistory.Add(image,false,"identified",.9f,top,true);
            Check(PurrscanHistory.All().Count==100 && Directory.GetFiles(folder,"*.jpg").Length==100,"100-scan retention removes only expired thumbnails");
            PurrscanHistory.Clear();Check(PurrscanHistory.All().Count==0 && Directory.GetFiles(folder,"*.jpg").Length==0,"Clear history retains import marker and removes owned thumbnails");
            File.WriteAllText(Path.Combine(parent,"redesign-validation.txt"),"PASS: ranking, unchanged scores, history persistence, thumbnails, confirmation, privacy opt-out, retention and clear.\n");
            Debug.Log("Purrscan redesign data checks passed.");
        }
        finally
        {
            PurrscanHistory.TestRoot=previous;PurrscanPreferences.History=history;UnityEngine.Object.Destroy(image);
            // This unique directory is created by this validation only, inside the project scratch folder.
            if(Path.GetFullPath(folder).StartsWith(parent+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&Directory.Exists(folder))
            {foreach(var file in Directory.GetFiles(folder))File.Delete(file);Directory.Delete(folder);}
        }
    }
    static void Check(bool condition,string label){if(!condition)throw new Exception("Redesign check failed: "+label);}
}
