using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

public static class PurrscanTrainingValidation
{
    public static string Run()
    {
        string previous=PurrscanTrainingStore.TestRoot;
        string scratch=Path.GetFullPath(".utmp/training-validation-"+Guid.NewGuid().ToString("N"));
        var texture=new Texture2D(224,224,TextureFormat.RGB24,false);int count=CatDexStore.Count;
        try
        {
            PurrscanTrainingStore.TestRoot=Path.Combine(scratch,"confirmed");
            var pixels=new Color[224*224];for(int i=0;i<pixels.Length;i++)pixels[i]=new Color((i%224)/224f,.4f,(i/224)/224f);texture.SetPixels(pixels);texture.Apply();
            bool duplicate;var id=PurrscanTrainingStore.Save(texture,BreedCatalog.All[0].id,out duplicate);
            Check(!duplicate && PurrscanTrainingStore.All().Count==1,"Save");
            Check(PurrscanTrainingStore.Save(texture,BreedCatalog.All[0].id,out duplicate)==id&&duplicate,"Deduplication");
            bool rejected=false;try{PurrscanTrainingStore.Save(texture,BreedCatalog.All[1].id,out duplicate);}catch(InvalidOperationException){rejected=true;}Check(rejected,"Conflicting label rejected");
            PurrscanTrainingStore.Relabel(id,BreedCatalog.All[1].id);
            Check(PurrscanTrainingStore.Read(id).record.previousBreed==BreedCatalog.All[0].id,"Correction audit");
            var zip=PurrscanTrainingStore.Export(scratch);
            using(var stream=File.OpenRead(zip))using(var archive=new ZipArchive(stream,ZipArchiveMode.Read))Check(archive.GetEntry("confirmed/"+id+"/image.png")!=null&&archive.GetEntry("breed_labels.json")!=null,"Export");
            Check(CatDexStore.Count==count,"No CatDex unlock");
            PurrscanTrainingStore.Delete(id);Check(PurrscanTrainingStore.All().Count==0,"Delete");
            File.WriteAllText(".utmp/training-validation.txt","PASS: save, deduplication, conflicting labels, correction audit, export, removal and no CatDex unlock.\nFixture: "+zip);
            return "PASS. Export fixture: "+zip;
        }
        finally{PurrscanTrainingStore.TestRoot=previous;UnityEngine.Object.Destroy(texture);}
    }
    static void Check(bool value,string step){if(!value)throw new Exception("Training validation failed: "+step);}
}
