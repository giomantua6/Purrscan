using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.Collections;

public class PurrscanCompanionInteraction : MonoBehaviour
{
    string cat;
    RawImage portrait;
    RectTransform body;
    Text speech;
    readonly Dictionary<string,Texture2D> faces=new Dictionary<string,Texture2D>();
    float clock,until,nextChat,bounce,reactionStarted,lastPet=-10;
    int rapidPets;
    readonly Text[] sparkles=new Text[5];
    bool resting;
    int pets,chat;
    string expression="normal";
    public bool compact;
    public Button feedButton,sleepButton,playButton;
    public Text sleepLabel,careStatus,moodLabel;
    float nextInteraction;
    float fullness=.45f,energy=.6f;
    int blockedTaps;
    bool eating;
    int bond;
    int celebratedBond;
    float trickUntil,stretchUntil,napStarted;
    Coroutine tapRoutine;
    int tapCount;
    int playVariant;
    float reactionDuration=4,nextBlink,blinkUntil,nextIdle;
    bool ambient;
    string[] guideTips;
    int guideTip;
    float nextGuideTap;
    string[] personality;
    public string Mood=>Time.unscaledTime<until&&(expression=="shy"||expression=="proud"||expression=="playful"||expression=="curious")?char.ToUpperInvariant(expression[0])+expression.Substring(1):resting?"Sleepy":expression=="angry"&&Time.unscaledTime<until?"Annoyed":fullness<.25f?"Hungry":energy<.25f?"Tired":bond>=50?"Affectionate":"Content";
    public void Initialize(string name,RawImage image,RectTransform movement,Text bubble)
    {
        cat=PurrscanCompanion.AssetId(name);portrait=image;body=movement;speech=bubble;
        bond=PlayerPrefs.GetInt("Purrscan.Care."+cat+".Bond",0);
        celebratedBond=PlayerPrefs.GetInt("Purrscan.Care."+cat+".Milestone",bond/25);
        fullness=PlayerPrefs.GetFloat("Purrscan.Care."+cat+".Food",.45f);
        energy=PlayerPrefs.GetFloat("Purrscan.Care."+cat+".Energy",.6f);
        celebratedBond=PlayerPrefs.GetInt("Purrscan.Care."+cat+".Milestone",0);
        personality=Lines(cat);
        foreach(var state in new[]{"normal","talking","happy","excited","sleepy","curious","loving","surprised","angry"})
            faces[state]=Resources.Load<Texture2D>("Companions/"+cat+"/"+state);
        for(int i=0;i<sparkles.Length;i++)
        {
            sparkles[i]=PurrscanDesign.Text(body,"Reaction Sparkle "+i,"+",Vector2.zero,Vector2.zero,compact?18:30,true,TextAnchor.MiddleCenter);
            sparkles[i].rectTransform.sizeDelta=new Vector2(36,36);
            sparkles[i].gameObject.SetActive(false);
        }
        nextChat=Time.unscaledTime+14;
        nextBlink=Time.unscaledTime+Random.Range(2f,5f);
        nextIdle=Time.unscaledTime+Random.Range(6f,10f);
        until=Time.unscaledTime+5;
        React("greeting","Hi, "+PurrscanPreferences.Address+"! Tap to pet, double-tap to dance, or try Play.",3);
    }
    public void ConfigureGuide(PurrscanRoutes.Page page)
    {
        guideTips=PurrscanCompanionGuide.Tips(page);guideTip=0;nextGuideTap=0;
        var bubble=speech.transform.parent;
        var art=bubble.GetComponent<RawImage>();art.raycastTarget=true;
        var button=bubble.GetComponent<Button>();if(!button)button=bubble.gameObject.AddComponent<Button>();
        button.onClick.RemoveListener(NextGuideTip);button.targetGraphic=art;
        button.transition=Selectable.Transition.None;button.onClick.AddListener(NextGuideTip);
        NextGuideTip();
    }
    public void NextGuideTip()
    {
        if(guideTips==null||resting||eating||Time.unscaledTime<nextGuideTap)return;
        nextGuideTap=Time.unscaledTime+.35f;
        React(guideTip==0?"greeting":"curious",guideTips[guideTip],12);
        guideTip=(guideTip+1)%guideTips.Length;
        // Page guidance stays available on tap instead of interrupting every few seconds.
        if(compact)nextChat=float.PositiveInfinity;
    }
    static string[] Lines(string id)
    {
        switch(id)
        {
            case "snow":return new[]{"A quiet nap and your company. Perfect.","My fluff is especially soft today.","Shall we have a gentle little adventure?"};
            case "cookie":return new[]{"I inspected this spot. It is mine now.","I'm supervising your discoveries.","A treat for your excellent assistant?"};
            case "pinty":return new[]{"Did something move over there?","So many things to sniff and explore!","I have a very important cat investigation."};
            case "marsh":return new[]{"A tiny head scratch would make my day.","I'm happiest when we're together.","You bring the company. I'll bring the purrs."};
            case "ellie":return new[]{"Race you to the next discovery!","My paws are ready for an adventure.","Two taps and I'll show you my dance!"};
            default:return new[]{"Adventure first. Snacks immediately after.","Orenji reporting for cuddle duty!","I saved my best purr for you."};
        }
    }
    public void Tap()
    {
        tapCount++;
        if(tapRoutine==null)tapRoutine=StartCoroutine(ResolveTap());
    }
    IEnumerator ResolveTap()
    {
        yield return new WaitForSecondsRealtime(.28f);
        int count=tapCount;tapCount=0;tapRoutine=null;
        if(count>=5)
        {
            if(expression!="angry"||Time.unscaledTime>=until){React("angry","Easy, human! My paws need a moment.",3);nextInteraction=Time.unscaledTime+3;}
            yield break;
        }
        if(count>=2)Trick();else Pet();
    }
    public void Trick()
    {
        if(!AcceptInteraction(true))return;
        if(resting){Wake();return;}
        if(energy<.2f){React("sleepy","A nap first, then my best dance!",3);return;}
        energy=Mathf.Max(0,energy-.04f);SaveCare();
        React("excited","Ta-da! That little dance was just for you!",3.5f);
        trickUntil=Time.unscaledTime+1.6f;nextInteraction=Time.unscaledTime+2.5f;
    }
    void Face(string state)
    {
        Texture2D texture;
        if(faces.TryGetValue(state,out texture)&&texture)portrait.texture=texture;
    }
    void React(string face,string words,float duration=4)
    {
        ambient=false;resting=false;eating=false;trickUntil=0;stretchUntil=0;reactionDuration=duration;expression=face;reactionStarted=Time.unscaledTime;until=Time.unscaledTime+duration;
        nextChat=Time.unscaledTime+18;speech.text=words.Replace("You're my favorite human.","You're my favorite, "+PurrscanPreferences.Address+".").Replace("human",PurrscanPreferences.Address);bounce=1;Face(PurrscanCompanionExpression.Face(face,0));
        PurrscanAudio.Cat(PurrscanCompanionExpression.Face(face,1));
    }
    public void Pet()
    {
        if(!AcceptInteraction(true))return;
        if(resting){Wake();return;}
        pets++;
        bond=Mathf.Min(100,bond+1);SaveCare();
        rapidPets=Time.unscaledTime-lastPet<1.25f?rapidPets+1:1;lastPet=Time.unscaledTime;
        if(rapidPets>=5)
        {
            React("angry",rapidPets%2==0?"Hey! Gentle paws, please.":"Mrrp! A little space, human!",4.5f);
            return;
        }
        React(pets%4==0?"shy":"loving",pets%3==0?"You found my favorite spot. Prrrr!":pets%2==0?"More head scratches, please!":"Prrr... that feels lovely.");
    }
    bool AcceptInteraction(bool pet=false)
    {
        if(Time.unscaledTime<nextInteraction)
        {
            if(pet&&++blockedTaps==5&&expression!="angry")
            {React("angry","One at a time, human!",3);nextInteraction=Time.unscaledTime+3;}
            return false;
        }
        blockedTaps=0;nextInteraction=Time.unscaledTime+1.5f;return true;
    }
    void SaveCare()
    {
        PlayerPrefs.SetFloat("Purrscan.Care."+cat+".Food",fullness);
        PlayerPrefs.SetFloat("Purrscan.Care."+cat+".Energy",energy);PlayerPrefs.Save();
        PlayerPrefs.SetInt("Purrscan.Care."+cat+".Bond",bond);PlayerPrefs.Save();
    }
    public void Feed()
    {
        if(!AcceptInteraction())return;
        if(resting){speech.text="Let me finish my nap first...";return;}
        if(fullness>=.95f){React("happy","I'm full! Save some for later.");return;}
        fullness=Mathf.Min(1,fullness+.28f);bond=Mathf.Min(100,bond+3);SaveCare();
        React("happy","Nom nom... thank you for the treat!",3);eating=true;nextInteraction=Time.unscaledTime+3;
    }
    public void Play()
    {
        if(!AcceptInteraction())return;
        if(resting){Wake();return;}
        if(energy<.2f){React("yawning","A little rest, then we can play!",3);return;}
        rapidPets=0;energy=Mathf.Max(0,energy-.025f);bond=Mathf.Min(100,bond+1);SaveCare();
        string[] expressions={"playful","curious","startled","proud","shy"};
        string[] words={"Wiggle... wiggle... pounce!","What's that? My whiskers are investigating!","Oh! You surprised me. Again?","Did you see that? Excellent cat skills.","All this attention... just for me?"};
        int i=playVariant++%expressions.Length;React(expressions[i],words[i],3.2f);
        nextInteraction=Time.unscaledTime+3.2f;
    }
    void Wake()
    {
        energy=Mathf.Min(1,energy+Mathf.Clamp((Time.unscaledTime-napStarted)*.05f,0,.4f));SaveCare();
        React("stretching","Biiig stretch... hello again!",3);
        stretchUntil=Time.unscaledTime+1.8f;
    }
    public void Rest()
    {
        if(!AcceptInteraction())return;
        if(resting){Wake();return;}
        rapidPets=0;React("sleepy","Just a tiny catnap... zzz",8);resting=true;napStarted=Time.unscaledTime;
    }
    void Update()
    {
        if(!body||!speech)return;
        fullness=Mathf.Max(0,fullness-Time.unscaledDeltaTime/900f);
        if(!resting)energy=Mathf.Max(0,energy-Time.unscaledDeltaTime/1800f);
        bool ready=Time.unscaledTime>=nextInteraction;
        if(moodLabel)moodLabel.text=Mood;
        if(feedButton)feedButton.interactable=ready&&!resting;
        if(playButton)playButton.interactable=ready&&!resting;
        if(sleepButton)sleepButton.interactable=ready;
        if(sleepLabel)sleepLabel.text=resting?"Wake":"Sleep";
        if(careStatus)careStatus.text=resting?"Resting...":!ready?(eating?"Enjoying a treat...":"A little moment..."):"Food "+Mathf.RoundToInt(fullness*100)+"%  |  Energy "+Mathf.RoundToInt(energy*100)+"%  |  Bond "+bond;
        if(compact)speech.transform.parent.gameObject.SetActive(!ambient&&Time.unscaledTime<until);
        clock+=Time.unscaledDeltaTime;bounce=Mathf.MoveTowards(bounce,0,Time.unscaledDeltaTime*1.7f);
        float breath=Mathf.Sin(clock*(resting?1.4f:2f));
        body.anchoredPosition=new Vector2(Mathf.Sin(clock*.8f)*2,breath*3+Mathf.Sin(bounce*Mathf.PI)*9);
        body.localScale=new Vector3(1+breath*.004f,1+breath*.008f,1);
        body.localRotation=Quaternion.Euler(0,0,Mathf.Sin(clock*.65f)*.45f);
        float elapsed=Time.unscaledTime-reactionStarted;
        bool active=Time.unscaledTime<until;
        float motionEnergy=active?Mathf.Exp(-elapsed*1.25f):0;
        float hop=active&&expression=="excited"?Mathf.Abs(Mathf.Sin(elapsed*7))*Mathf.Exp(-elapsed*.65f):0;
        float shake=active&&expression=="angry"?Mathf.Sin(elapsed*30)*Mathf.Exp(-elapsed*2):0;
        float nuzzle=active&&expression=="loving"?Mathf.Sin(elapsed*5)*motionEnergy:0;
        body.anchoredPosition+=new Vector2(shake*7+nuzzle*4,hop*(compact?13:28));
        body.localRotation*=Quaternion.Euler(0,0,shake*4+nuzzle*3+hop*Mathf.Sin(elapsed*7)*4);
        body.localScale+=new Vector3(-hop*.025f,hop*.045f,0);
        if(eating&&active)
        {
            body.localScale+=new Vector3(Mathf.Sin(elapsed*17)*.008f,Mathf.Abs(Mathf.Sin(elapsed*17))*.012f,0);
            body.localRotation*=Quaternion.Euler(0,0,Mathf.Sin(elapsed*8)*1.4f);
        }
        if(Time.unscaledTime<trickUntil)
        {
            float phase=(1.6f-(trickUntil-Time.unscaledTime))/1.6f;
            body.localRotation*=Quaternion.Euler(0,0,Mathf.Sin(phase*Mathf.PI*6)*12*Mathf.Sin(phase*Mathf.PI));
            body.anchoredPosition+=new Vector2(Mathf.Sin(phase*Mathf.PI*4)*12,Mathf.Abs(Mathf.Sin(phase*Mathf.PI*4))*(compact?12:30));
        }
        if(Time.unscaledTime<stretchUntil)
        {
            float stretch=Mathf.Sin(Mathf.Clamp01(1-(stretchUntil-Time.unscaledTime)/1.8f)*Mathf.PI);
            body.localScale+=new Vector3(-stretch*.045f,stretch*.075f,0);
        }
        Vector2 extraOffset;Vector3 extraScale;float extraTilt;
        if(active)
        {
            PurrscanCompanionExpression.Motion(expression,elapsed,reactionDuration,compact,out extraOffset,out extraScale,out extraTilt);
            body.anchoredPosition+=extraOffset;body.localScale+=extraScale;
            body.localRotation*=Quaternion.Euler(0,0,extraTilt);
        }
        for(int i=0;i<sparkles.Length;i++)
        {
            var star=sparkles[i];if(!star)continue;bool show=!PurrscanPreferences.ReducedMotion&&active&&(resting||((expression=="excited"||expression=="loving"||expression=="shy"||expression=="proud"||expression=="playful"||eating)&&elapsed<1.6f));
            star.gameObject.SetActive(show);
            if(show)
            {
                float life=resting?(elapsed+i*.38f)%2:elapsed;
                star.text=resting?"z":eating?"*":"+";
                var rt=star.rectTransform;rt.anchorMin=rt.anchorMax=resting?new Vector2(.73f,.67f):new Vector2(.18f+i*.16f,.55f+Mathf.Sin(i*2)*.12f);
                rt.anchoredPosition=new Vector2(resting?life*12:Mathf.Sin(i*3)*life*12,life*30);
                rt.localRotation=resting?Quaternion.identity:Quaternion.Euler(0,0,life*50+i*25);
                star.color=resting?new Color(.55f,.65f,.85f,Mathf.Clamp01(1-life/2)):new Color(1,.57f,.28f,Mathf.Clamp01(1-life/1.6f));
            }
        }
        if(PurrscanPreferences.ReducedMotion){body.anchoredPosition=Vector2.zero;body.localScale=Vector3.one;body.localRotation=Quaternion.identity;}
        if(Time.unscaledTime<until)
        {
            Face(eating?(Mathf.Sin(clock*13)>0?"talking":"happy"):expression=="talking"?(Mathf.Sin(clock*9)>0?"talking":"normal"):PurrscanCompanionExpression.Face(expression,elapsed));
            return;
        }
        eating=false;
        if(resting){Wake();return;}
        if(bond/25>celebratedBond)
        {
            celebratedBond=bond/25;PlayerPrefs.SetInt("Purrscan.Care."+cat+".Milestone",celebratedBond);SaveCare();
            React("excited",bond>=100?"Best friends forever, human!":"Our bond reached "+(celebratedBond*25)+"! You're special to me.",4);
            trickUntil=Time.unscaledTime+1.6f;return;
        }
        // Brief blinks and occasional attentive glances make idle feel alive.
        if(Time.unscaledTime>=nextBlink)
        {blinkUntil=Time.unscaledTime+.13f;nextBlink=Time.unscaledTime+Random.Range(2.8f,6f);}
        Face(Time.unscaledTime<blinkUntil?"sleepy":"normal");
        if(Time.unscaledTime>=nextIdle&&Time.unscaledTime<nextChat)
        {
            nextIdle=Time.unscaledTime+Random.Range(10f,17f);
            // Ambient gestures do not interrupt chats or play sounds.
            ambient=true;expression=energy<.3f?"yawning":Random.value<.5f?"curious":"stretching";
            reactionStarted=Time.unscaledTime;reactionDuration=2.4f;until=Time.unscaledTime+reactionDuration;
            return;
        }
        if(Time.unscaledTime>=nextChat)
        {
            string words=fullness<.25f?"A little snack would be lovely!":energy<.25f?"My paws could use a little rest.":bond>=25&&chat%4==3?"You're my favorite human.":personality[chat%personality.Length];chat++;
            React("talking",words,3.5f);
        }
    }
    void OnDisable()
    {
        if(tapRoutine!=null)StopCoroutine(tapRoutine);tapRoutine=null;tapCount=0;
        if(!string.IsNullOrEmpty(cat))SaveCare();
    }
}

public class PurrscanCatTouch : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IDragHandler
{
    public PurrscanCompanionInteraction companion;
    Vector2 start;
    float pressed;
    bool down,dragged;
    public void OnPointerDown(PointerEventData e){if(e.button!=PointerEventData.InputButton.Left)return;start=e.position;pressed=Time.unscaledTime;down=true;dragged=false;}
    public void OnDrag(PointerEventData e){if(down&&Vector2.Distance(start,e.position)>30)dragged=true;}
    public void OnPointerUp(PointerEventData e)
    {
        if(!down)return;down=false;
        if(dragged)companion.Play();else if(Time.unscaledTime-pressed>.7f)companion.Rest();else companion.Tap();
    }
    void OnDisable(){down=false;}
}

