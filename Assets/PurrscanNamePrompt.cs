using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public static class PurrscanNamePrompt
{
    public static IEnumerator Ask(Transform parent)
    {
        var shade=PurrscanUI.Panel(parent,"Your Name",Vector2.zero,Vector2.one,new Color(0,0,0,.76f));
        PurrscanCompanion.Portrait(shade.transform,PurrscanCompanion.Selected,new Vector2(.10f,.58f),new Vector2(.58f,.87f));
        var speech=PurrscanCompanion.ChatBubble(shade.transform,false,new Vector2(.35f,.68f),new Vector2(.95f,.92f));
        speech.text="Hello, new friend! What should I call you?";
        PurrscanAudio.Cat("talking");
        var card=PurrscanDesign.Card(shade.transform,"Name Card",new Vector2(.07f,.24f),new Vector2(.93f,.59f));
        PurrscanDesign.Text(card.transform,"Name Heading","Your name",new Vector2(.08f,.75f),new Vector2(.92f,.94f),35,true);
        var field=PurrscanUI.Panel(card.transform,"Name Input",new Vector2(.08f,.44f),new Vector2(.92f,.70f),PurrscanUI.Background);
        PurrscanUI.Round(field);
        var input=field.AddComponent<InputField>();input.characterLimit=24;input.lineType=InputField.LineType.SingleLine;
        var text=PurrscanDesign.Text(field.transform,"Input Text","",new Vector2(.06f,.10f),new Vector2(.94f,.90f),29);
        text.supportRichText=false;
        var placeholder=PurrscanDesign.Text(field.transform,"Placeholder","Type your name",new Vector2(.06f,.10f),new Vector2(.94f,.90f),29);placeholder.color=PurrscanUI.Muted;
        input.textComponent=text;input.placeholder=placeholder;input.targetGraphic=field.GetComponent<Image>();
        PurrscanDesign.Text(card.transform,"Name Privacy","Saved on this device for your companion.",new Vector2(.08f,.29f),new Vector2(.92f,.43f),20).color=PurrscanUI.Muted;
        bool done=false;
        var button=PurrscanUI.Button(card.transform,"Save Name","That's me!",new Vector2(.08f,.06f),new Vector2(.92f,.27f),()=>
        {
            PurrscanPreferences.SetUserName(input.text);
            if(PurrscanPreferences.HasUserName){done=true;input.DeactivateInputField();}
        });
        button.interactable=false;
        input.onValueChanged.AddListener(value=>button.interactable=!string.IsNullOrWhiteSpace(value.Replace("<","").Replace(">","")));
        while(!done)yield return null;
        Object.Destroy(shade);
    }
}
