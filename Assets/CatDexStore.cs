using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;

public static class CatDexStore
{
    [Serializable] public class Photo {public string file,capturedUtc;}
    // Keep the original photo field so existing collections retain their first picture.
    [Serializable] public class Entry {public string breed,discoveredUtc,photo;public List<Photo> photos=new List<Photo>();}
    [Serializable] class Collection {public List<Entry> entries=new List<Entry>();}
    public static string Root=>Path.Combine(Application.persistentDataPath,"CatDex");
    static Collection Read()
    {
        var path=Path.Combine(Root,"collection.json");if(!File.Exists(path))return new Collection();
        try {var data=JsonUtility.FromJson<Collection>(File.ReadAllText(path))??new Collection();if(data.entries==null)data.entries=new List<Entry>();return data;}
        catch(Exception e){Debug.LogWarning("CatDex could not read collection: "+e.Message);return new Collection();}
    }
    public static Entry Get(string breed)=>Read().entries.Find(x=>x.breed==breed);
    public static int Count=>Read().entries.Count;
    public static List<Photo> GetPhotos(Entry entry)
    {
        var result=new List<Photo>();if(entry==null)return result;
        if(!string.IsNullOrEmpty(entry.photo))result.Add(new Photo{file=entry.photo,capturedUtc=entry.discoveredUtc});
        if(entry.photos!=null)foreach(var photo in entry.photos)
            if(photo!=null && !string.IsNullOrEmpty(photo.file) && !result.Exists(x=>x.file==photo.file))result.Add(photo);
        return result;
    }
    static string Digest(byte[] bytes)
    {
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
    }
    // Only a confirmed, current camera capture may unlock or add a picture.
    public static bool Unlock(string breed,Texture2D image,bool fromCamera,PurrscanCamera camera)
    {
        if(!fromCamera || !camera || !camera.LastInputWasCamera || camera.CurrentPhoto!=image || !image || !BreedCatalog.Contains(breed))return false;
        var data=Read();var entry=data.entries.Find(x=>x.breed==breed);
        Directory.CreateDirectory(Root);
        var bytes=image.EncodeToPNG();var digest=Digest(bytes);
        if(entry!=null)foreach(var photo in GetPhotos(entry))
        {
            var existing=Path.Combine(Root,photo.file);
            if(File.Exists(existing) && Digest(File.ReadAllBytes(existing))==digest)return true;
        }
        var now=DateTime.UtcNow.ToString("o");
        if(entry==null){entry=new Entry{breed=breed,discoveredUtc=now};data.entries.Add(entry);}
        if(entry.photos==null)entry.photos=new List<Photo>();
        var file=breed+"_"+digest+".png";
        File.WriteAllBytes(Path.Combine(Root,file),bytes);
        entry.photos.Add(new Photo{file=file,capturedUtc=now});
        var temp=Path.Combine(Root,"collection.tmp");var target=Path.Combine(Root,"collection.json");
        File.WriteAllText(temp,JsonUtility.ToJson(data,true));
        if(File.Exists(target))File.Replace(temp,target,null);else File.Move(temp,target);
        return true;
    }
    public static Texture2D LoadPhoto(Entry entry)
    {
        var photos=GetPhotos(entry);return photos.Count>0?LoadPhoto(photos[0]):null;
    }
    public static Texture2D LoadPhoto(Photo photo,int maxSize=0)
    {
        if(photo==null||string.IsNullOrEmpty(photo.file))return null;
        var path=Path.Combine(Root,photo.file);if(!File.Exists(path))return null;
        Texture2D image=null;
        try{if(maxSize>0)return NativeGallery.LoadImageAtPath(path,maxSize,false,false);image=new Texture2D(2,2);if(image.LoadImage(File.ReadAllBytes(path)))return image;}
        catch(Exception e){Debug.LogWarning("CatDex could not load photo: "+e.Message);}
        if(image)UnityEngine.Object.Destroy(image);return null;
    }
}
