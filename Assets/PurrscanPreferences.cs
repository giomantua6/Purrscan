using UnityEngine;

public static class PurrscanPreferences
{
    public static string UserName=>PlayerPrefs.GetString("Purrscan.UserName","");
    public static bool HasUserName=>!string.IsNullOrWhiteSpace(UserName);
    public static string Address=>HasUserName?UserName:"friend";
    public static void SetUserName(string name)
    {
        name=System.Text.RegularExpressions.Regex.Replace(name??"",@"\s+"," ").Trim().Replace("<","").Replace(">","");
        if(name.Length>24)name=name.Substring(0,24);
        if(string.IsNullOrWhiteSpace(name))return;
        PlayerPrefs.SetString("Purrscan.UserName",name);PlayerPrefs.Save();
    }
    public static bool Sounds { get=>Read("Sounds"); set=>Write("Sounds",value); }
    public static bool History { get=>Read("History"); set=>Write("History",value); }
    public static bool Feedback { get=>Read("Feedback"); set=>Write("Feedback",value); }
    public static bool CompanionFollows { get=>Read("CompanionFollows"); set=>Write("CompanionFollows",value); }
    public static bool CompanionSounds { get=>Read("CompanionSounds"); set=>Write("CompanionSounds",value); }
    public static bool LargerText {get=>PlayerPrefs.GetInt("Purrscan.LargerText",0)==1;set=>Write("LargerText",value);}
    public static bool ReducedMotion {get=>PlayerPrefs.GetInt("Purrscan.ReducedMotion",0)==1;set=>Write("ReducedMotion",value);}
    static bool Read(string key)=>PlayerPrefs.GetInt("Purrscan."+key,1)==1;
    static void Write(string key,bool value){PlayerPrefs.SetInt("Purrscan."+key,value?1:0);PlayerPrefs.Save();}
}
