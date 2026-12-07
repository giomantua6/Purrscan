using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public static class PurrscanHistory
{
    [Serializable] public class Scan
    {
        public string id,utc,thumbnail,legacyPhoto,legacyBreed,outcome;
        public bool fromCamera,confirmed;
        public float catScore;
        public List<PurrscanPrediction> predictions=new List<PurrscanPrediction>();
        public string Title=>predictions!=null&&predictions.Count>0?predictions[0].Name:
            (!string.IsNullOrEmpty(legacyBreed)?BreedCatalog.Get(legacyBreed)?.name:(outcome=="not_cat"?"No cat detected":"Scan unavailable"));
    }
    [Serializable] class Data {public bool imported;public List<Scan> scans=new List<Scan>();}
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
            return Path.Combine(Application.persistentDataPath,"ScanHistory");
        }
    }
    const int Limit=100;
    static Data Read()
    {
        var path=Path.Combine(Root,"history.json");if(!File.Exists(path))return new Data();
        var data=JsonUtility.FromJson<Data>(File.ReadAllText(path))??new Data();
        if(data.scans==null)data.scans=new List<Scan>();return data;
    }
    static void Save(Data data)
    {
        Directory.CreateDirectory(Root);var temp=Path.Combine(Root,"history.tmp");var target=Path.Combine(Root,"history.json");
        string json=JsonUtility.ToJson(data,true);File.WriteAllText(temp,json);
        for(int attempt=0;;attempt++)
        {
            try{if(File.Exists(target))File.Replace(temp,target,null);else File.Move(temp,target);return;}
            catch(IOException)
            {
                // Windows scanners can briefly hold the destination after a successful replacement.
                if(!File.Exists(temp)&&File.Exists(target)&&File.ReadAllText(target)==json)return;
                if(attempt>=4)throw;System.Threading.Thread.Sleep(15*(attempt+1));
            }
        }
    }
    static Data ReadWithLegacy()
    {
        var data=Read();if(data.imported||!PurrscanPreferences.History)return data;
#if UNITY_EDITOR
        if(!string.IsNullOrEmpty(TestRoot)){data.imported=true;Save(data);return data;}
#endif
        foreach(var breed in BreedCatalog.All)foreach(var photo in CatDexStore.GetPhotos(CatDexStore.Get(breed.id)))
        {
            if(!File.Exists(Path.Combine(CatDexStore.Root,photo.file)))continue;
            data.scans.Add(new Scan{id="legacy-"+photo.file,utc=photo.capturedUtc,legacyPhoto=photo.file,legacyBreed=breed.id,fromCamera=true,confirmed=true,outcome="legacy"});
        }
        data.imported=true;data.scans.Sort((a,b)=>string.CompareOrdinal(b.utc,a.utc));
        if(data.scans.Count>Limit)data.scans.RemoveRange(Limit,data.scans.Count-Limit);
        Save(data);return data;
    }
    public static List<Scan> All()
    {
        try{return ReadWithLegacy().scans.FindAll(scan=>scan.confirmed);}
        catch(Exception e){Debug.LogWarning("Scan history could not be read: "+e.Message);return new List<Scan>();}
    }
    public static string Add(Texture2D image,bool fromCamera,string outcome,float catScore,List<PurrscanPrediction> predictions,bool confirmed=false)
    {
        if(!PurrscanPreferences.History||!confirmed||outcome!="identified")return null;
        Texture2D thumb=null;string pendingThumbnail=null;bool committed=false;
        try
        {
            var data=ReadWithLegacy();string id=Guid.NewGuid().ToString("N");
            var scan=new Scan{id=id,utc=DateTime.UtcNow.ToString("o"),fromCamera=fromCamera,outcome=outcome,confirmed=true,
                catScore=float.IsNaN(catScore)||float.IsInfinity(catScore)?0:Mathf.Clamp01(catScore),predictions=new List<PurrscanPrediction>(predictions??new List<PurrscanPrediction>())};
            Directory.CreateDirectory(Root);
            if(image)
            {
                float scale=Mathf.Min(1,384f/Mathf.Max(image.width,image.height));int w=Mathf.Max(1,Mathf.RoundToInt(image.width*scale)),h=Mathf.Max(1,Mathf.RoundToInt(image.height*scale));
                thumb=new Texture2D(w,h,TextureFormat.RGB24,false);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)thumb.SetPixel(x,y,image.GetPixelBilinear((x+.5f)/w,(y+.5f)/h));
                thumb.Apply();scan.thumbnail=id+".jpg";pendingThumbnail=Path.Combine(Root,scan.thumbnail);File.WriteAllBytes(pendingThumbnail,thumb.EncodeToJPG(82));
            }
            data.scans.Insert(0,scan);var removed=new List<Scan>();
            while(data.scans.Count>Limit){removed.Add(data.scans[data.scans.Count-1]);data.scans.RemoveAt(data.scans.Count-1);}
            Save(data);committed=true;
            foreach(var old in removed)try{DeleteThumbnail(old);}catch(Exception e){Debug.LogWarning("Expired history thumbnail could not be removed: "+e.Message);}
            return id;
        }
        catch(Exception e){Debug.LogWarning("Could not save scan history: "+e.Message);return null;}
        finally
        {
            if(thumb)UnityEngine.Object.Destroy(thumb);
            if(!committed&&pendingThumbnail!=null)try{if(File.Exists(pendingThumbnail))File.Delete(pendingThumbnail);}catch(Exception e){Debug.LogWarning(e.Message);}
        }
    }
    public static void Confirm(string id)
    {
        if(string.IsNullOrEmpty(id))return;
        try{var data=Read();var scan=data.scans.Find(x=>x.id==id);if(scan==null)return;scan.confirmed=true;Save(data);}
        catch(Exception e){Debug.LogWarning("Could not update scan history: "+e.Message);}
    }
    public static void Reject(string id)
    {
        if(string.IsNullOrEmpty(id))return;
        try{var data=Read();var scan=data.scans.Find(x=>x.id==id);if(scan==null)return;scan.outcome="rejected";scan.confirmed=false;Save(data);}
        catch(Exception e){Debug.LogWarning("Could not update scan history: "+e.Message);}
    }
    public static Texture2D Load(Scan scan,int maxSize=768)
    {
        var path=!string.IsNullOrEmpty(scan.legacyPhoto)?Path.Combine(CatDexStore.Root,scan.legacyPhoto):
            (!string.IsNullOrEmpty(scan.thumbnail)?Path.Combine(Root,scan.thumbnail):null);
        try{return path!=null&&File.Exists(path)?NativeGallery.LoadImageAtPath(path,maxSize,true,false):null;}
        catch(Exception e){Debug.LogWarning("History photo unavailable: "+e.Message);return null;}
    }
    static void DeleteThumbnail(Scan scan)
    {
        // Only files created by this history store may be removed. Never touch CatDex/feedback photos.
        if(string.IsNullOrEmpty(scan.thumbnail)||Path.GetFileName(scan.thumbnail)!=scan.thumbnail)return;
        var path=Path.Combine(Root,scan.thumbnail);if(File.Exists(path))File.Delete(path);
    }
    public static void Clear()
    {
        var data=Read();data.scans=new List<Scan>();data.imported=true;Save(data);
        // Also allow a retry to remove an orphan left by an interrupted write or previous clear.
        foreach(var path in Directory.GetFiles(Root,"*.jpg"))
        {Guid id;if(Guid.TryParseExact(Path.GetFileNameWithoutExtension(path),"N",out id))File.Delete(path);}
    }
}
