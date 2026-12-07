using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PurrscanPrediction
{
    public string breed;
    public float score;
    public string Name=>BreedCatalog.Get(breed)?.name??breed;
    // Keep the original probabilities: do not renormalize the three displayed matches.
    public static List<PurrscanPrediction> Rank(string[] labels,float[] scores,int count=3)
    {
        if(labels==null||scores==null||labels.Length!=scores.Length)throw new ArgumentException("Prediction labels and scores must match.");
        var indices=new List<int>();
        for(int i=0;i<scores.Length;i++)if(!float.IsNaN(scores[i])&&!float.IsInfinity(scores[i])&&BreedCatalog.Contains(labels[i]))indices.Add(i);
        indices.Sort((a,b)=>{int order=scores[b].CompareTo(scores[a]);return order!=0?order:a.CompareTo(b);});
        var result=new List<PurrscanPrediction>();
        for(int i=0;i<Mathf.Min(count,indices.Count);i++){int n=indices[i];result.Add(new PurrscanPrediction{breed=labels[n],score=Mathf.Clamp01(scores[n])});}
        return result;
    }
}
