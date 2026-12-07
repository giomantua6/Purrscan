using UnityEngine;
public class PurrscanAudio : MonoBehaviour
{
    static PurrscanAudio instance;
    AudioSource source;
    AudioSource catSource;
    static float nextCatSound;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){instance=null;nextCatSound=0;}
    static void Ensure()
    {
        if(!instance){var go=new GameObject("Purrscan Sounds");DontDestroyOnLoad(go);instance=go.AddComponent<PurrscanAudio>();instance.source=go.AddComponent<AudioSource>();instance.source.playOnAwake=false;instance.source.spatialBlend=0;}
    }
    static void Play(string name,float volume)
    {
        if(!PurrscanPreferences.Sounds)return;
        Ensure();
        var clip=Resources.Load<AudioClip>("Sounds/"+name);if(clip)instance.source.PlayOneShot(clip,volume);
    }
    public static void Click(){Play("click sound new",.45f);}
    public static void Intro(){Play("intro",.55f);}
    public static void NotCat(){Play("not cat",.65f);}
    public static void Complete(){Play("completed cat checked",.75f);}
    public static void StopCat(){if(instance&&instance.catSource)instance.catSource.Stop();}
    public static void Cat(string expression)
    {
        if(!PurrscanPreferences.Sounds||!PurrscanPreferences.CompanionSounds||Time.unscaledTime<nextCatSound)return;
        string name=expression=="angry"?"cat angry":expression=="sleepy"?"cat sleeping":expression=="talking"?"cat talking":expression=="surprised"||expression=="excited"?"cat surprise":expression=="happy"||expression=="loving"?"cat happy":"normal cat sound";
        var clip=Resources.Load<AudioClip>("Sounds/"+name);if(!clip)return;
        Ensure();
        if(!instance.catSource){instance.catSource=instance.gameObject.AddComponent<AudioSource>();instance.catSource.playOnAwake=false;instance.catSource.spatialBlend=0;}
        instance.catSource.Stop();instance.catSource.clip=clip;instance.catSource.volume=.5f;instance.catSource.Play();
        nextCatSound=Time.unscaledTime+1.5f;
    }
    void Update()
    {
        if(!PurrscanPreferences.Sounds||!PurrscanPreferences.CompanionSounds)StopCat();
        else if(catSource&&catSource.isPlaying&&catSource.time>4)catSource.Stop();
    }
}
