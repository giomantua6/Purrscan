using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;

// Uses the same records as MLTraining/train_feedback.py. Saving data does not update ONNX weights.
public static class PurrscanTrainingStore
{
    public class Example {public string id;public PurrscanFeedback.Record record;}
#if UNITY_EDITOR
    public static string TestRoot;
#endif
    public static string Root
    {
        get
        {
#if UNITY_EDITOR
            if(!string.IsNullOrEmpty(TestRoot))return TestRoot;
#endif
            return Path.Combine(Application.persistentDataPath,"PurrscanFeedback","confirmed");
        }
    }
    public static bool ValidId(string id)
    {
        if(id==null||id.Length!=64)return false;
        foreach(char c in id)if(!(c>='0'&&c<='9'||c>='a'&&c<='f'))return false;return true;
    }
    static string Folder(string id){if(!ValidId(id))throw new ArgumentException("Invalid example ID.");return Path.Combine(Root,id);}
    static string Digest(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    public static List<Example> All()
    {
        var result=new List<Example>();if(!Directory.Exists(Root))return result;
        foreach(var folder in Directory.GetDirectories(Root))
        {
            string id=Path.GetFileName(folder);if(!ValidId(id))continue;
            try
            {
                var entry=Read(id);
                if(entry.record.userConfirmed && BreedCatalog.Contains(entry.record.breed))result.Add(entry);
            }
            catch(Exception e){Debug.LogWarning("Training example unavailable: "+e.Message);}
        }
        result.Sort((a,b)=>string.CompareOrdinal(b.record.confirmedUtc,a.record.confirmedUtc));return result;
    }
    public static Example Read(string id)
    {
        var folder=Folder(id);var record=JsonUtility.FromJson<PurrscanFeedback.Record>(File.ReadAllText(Path.Combine(folder,"metadata.json")));
        if(record==null||record.imageSha256!=id||record.imageFile!="image.png"||!File.Exists(Path.Combine(folder,"image.png")))throw new InvalidDataException("Incomplete training example.");
        return new Example{id=id,record=record};
    }
    public static string Save(Texture2D image,string breed,out bool duplicate)
    {
        if(!image||!BreedCatalog.Contains(breed))throw new ArgumentException("Choose a photo and a supported breed first.");
        Texture2D resized=null;byte[] bytes;
        try
        {
            resized=new Texture2D(224,224,TextureFormat.RGB24,false);var pixels=new Color[224*224];
            for(int y=0;y<224;y++)for(int x=0;x<224;x++)pixels[y*224+x]=image.GetPixelBilinear((x+.5f)/224,(y+.5f)/224);
            resized.SetPixels(pixels);resized.Apply();bytes=resized.EncodeToPNG();
        }
        finally{if(resized)UnityEngine.Object.Destroy(resized);}
        string hash=Digest(bytes);var destination=Folder(hash);duplicate=false;
        if(Directory.Exists(destination))
        {
            var existing=Read(hash);
            if(existing.record.breed!=breed)throw new InvalidOperationException("This photo is already labelled "+BreedCatalog.Get(existing.record.breed)?.name+". Open Saved examples to review its label.");
            duplicate=true;return hash;
        }
        Directory.CreateDirectory(Root);string temp=Path.Combine(Root,".manual-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
        try
        {
            var record=new PurrscanFeedback.Record{schemaVersion=2,breed=breed,confirmedUtc=DateTime.UtcNow.ToString("o"),imageSha256=hash,
                predictedScore=-1,fromCamera=false,userConfirmed=true,labelSource="manual"};
            File.WriteAllBytes(Path.Combine(temp,"image.png"),bytes);File.WriteAllText(Path.Combine(temp,"metadata.json"),JsonUtility.ToJson(record,true));
            Directory.Move(temp,destination);return hash;
        }
        finally
        {
            if(Directory.Exists(temp)){foreach(var file in Directory.GetFiles(temp))File.Delete(file);Directory.Delete(temp);}
        }
    }
    public static void Relabel(string id,string breed)
    {
        if(!BreedCatalog.Contains(breed))throw new ArgumentException("Choose a supported breed.");
        var example=Read(id);if(example.record.breed==breed)return;
        if(string.IsNullOrEmpty(example.record.previousBreed))example.record.previousBreed=example.record.breed;
        example.record.breed=breed;example.record.labelSource="manual-correction";example.record.schemaVersion=2;
        example.record.confirmedUtc=DateTime.UtcNow.ToString("o");
        var folder=Folder(id);string temp=Path.Combine(folder,"metadata.tmp"),target=Path.Combine(folder,"metadata.json");
        File.WriteAllText(temp,JsonUtility.ToJson(example.record,true));File.Replace(temp,target,null);
    }
    public static Texture2D Photo(string id,int maxSize=512,bool readable=false)
    {return NativeGallery.LoadImageAtPath(Path.Combine(Folder(id),"image.png"),maxSize,!readable,false);}
    public static void Delete(string id)
    {
        var folder=Folder(id);
        foreach(string name in new[]{"image.png","metadata.json","metadata.tmp"}){var file=Path.Combine(folder,name);if(File.Exists(file))File.Delete(file);}
        if(Directory.Exists(folder)&&Directory.GetFileSystemEntries(folder).Length==0)Directory.Delete(folder);
    }
    public static string Export(string destinationDirectory=null)
    {
        var examples=All();if(examples.Count==0)throw new InvalidOperationException("Add at least one labelled photo before exporting.");
        destinationDirectory=destinationDirectory??Path.Combine(Application.persistentDataPath,"TrainingExports");Directory.CreateDirectory(destinationDirectory);
        var output=Path.Combine(destinationDirectory,"Purrscan-training-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6)+".zip");
        var temp=output+".tmp";
        try
        {
            using(var stream=File.Create(temp))using(var archive=new ZipArchive(stream,ZipArchiveMode.Create))
            {
                foreach(var example in examples)
                {
                    var folder=Folder(example.id);var bytes=File.ReadAllBytes(Path.Combine(folder,"image.png"));
                    if(Digest(bytes)!=example.id)throw new InvalidDataException("A saved photo has changed. Review or remove that example before exporting.");
                    Put(archive,"confirmed/"+example.id+"/image.png",bytes);
                    Put(archive,"confirmed/"+example.id+"/metadata.json",System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(example.record,true)));
                }
                Put(archive,"breed_labels.json",System.Text.Encoding.UTF8.GetBytes(Resources.Load<TextAsset>("PurrscanML/breed_labels").text));
                Put(archive,"README.txt",System.Text.Encoding.UTF8.GetBytes("Purrscan labelled training examples\n\nThis ZIP contains data, not a newly trained model.\nReview every breed label and exclude validation/test photos or duplicates of the same cat from evaluation.\n\nOn the Purrscan development computer:\n1. Copy this ZIP to the computer.\n2. Run: python MLTraining/import_examples.py path/to/this.zip\n3. Run: python MLTraining/retrain_local.py\n4. Review candidate evaluation and independent test results, test the ONNX model in Unity/Android, then release a model update.\n\nThe current app keeps its installed ONNX model until a validated update is released. These examples train the breed model, not the cat/not-cat detector. No automatic accuracy improvement is claimed.\n"));
            }
            File.Move(temp,output);return output;
        }
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    static void Put(ZipArchive archive,string path,byte[] bytes)
    {var entry=archive.CreateEntry(path,System.IO.Compression.CompressionLevel.NoCompression);using(var stream=entry.Open())stream.Write(bytes,0,bytes.Length);}
}
