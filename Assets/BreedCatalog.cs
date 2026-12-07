using System;
using System.Linq;
using UnityEngine;

public static class BreedCatalog
{
    [Serializable] public class Breed {public string rarity,id,name,appearance,description,source,atGlance,temperament,size,lifespan,femaleWeight,maleWeight,colors,similar,contrast,didYouKnow,activity,about,characteristics;}
    [Serializable] class Data {public Breed[] breeds;}
    static Breed[] breeds;
    public static Breed[] All=>breeds??(breeds=JsonUtility.FromJson<Data>(Resources.Load<TextAsset>("PurrscanML/breed_info").text).breeds);
    public static Breed Get(string id)=>All.FirstOrDefault(x=>x.id==id);
    public static bool Contains(string id)=>Get(id)!=null;
    public static Texture2D Photo(string id)=>Resources.Load<Texture2D>("BreedPhotosCustom/"+id)??Resources.Load<Texture2D>("BreedPhotos/"+id);
}
