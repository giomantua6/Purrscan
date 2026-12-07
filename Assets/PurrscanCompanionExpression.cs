using UnityEngine;

// Reuse each cat's own artwork so all six companions keep their identity.
public static class PurrscanCompanionExpression
{
    public static string Face(string expression,float elapsed)
    {
        switch(expression)
        {
            case "greeting":return elapsed<.25f?"surprised":elapsed<1.1f?"happy":"loving";
            case "shy":return elapsed<.6f?"surprised":elapsed<1.7f?"sleepy":"loving";
            case "proud":return elapsed<.4f?"excited":"happy";
            case "startled":return elapsed<.7f?"surprised":elapsed<1.5f?"curious":"happy";
            case "yawning":return elapsed<.5f?"sleepy":elapsed<1.5f?"talking":"sleepy";
            case "playful":return elapsed%1.3f<.45f?"curious":"excited";
            case "stretching":return elapsed<1.2f?"sleepy":"happy";
            default:return expression;
        }
    }

    public static void Motion(string expression,float elapsed,float duration,bool compact,
        out Vector2 offset,out Vector3 scale,out float tilt)
    {
        offset=Vector2.zero;scale=Vector3.zero;tilt=0;
        float phase=Mathf.Clamp01(elapsed/duration);
        // Zero at both ends: no sudden snap when returning to the idle pose.
        float envelope=Mathf.Sin(phase*Mathf.PI);
        float size=compact?.5f:1f;
        switch(expression)
        {
            case "greeting":
                tilt=Mathf.Sin(phase*Mathf.PI*4)*5*envelope;
                offset.y=Mathf.Abs(Mathf.Sin(phase*Mathf.PI*3))*12*envelope;break;
            case "shy":
                tilt=-7*envelope;offset=new Vector2(-8,-7)*envelope;
                scale=new Vector3(-.025f,-.025f,0)*envelope;break;
            case "proud":
                offset.y=12*envelope;tilt=3*envelope;
                scale=new Vector3(.018f,.04f,0)*envelope;break;
            case "startled":
                float jump=Mathf.Sin(Mathf.Clamp01(elapsed/.9f)*Mathf.PI);
                offset.y=26*jump;scale=new Vector3(-.035f,.055f,0)*jump;
                tilt=Mathf.Sin(elapsed*12)*3*envelope;break;
            case "yawning":
                tilt=-4*envelope;scale=new Vector3(.015f,-.025f,0)*envelope;break;
            case "playful":
                offset=new Vector2(Mathf.Sin(phase*Mathf.PI*4)*22,
                    Mathf.Abs(Mathf.Sin(phase*Mathf.PI*4))*15)*envelope;
                tilt=Mathf.Sin(phase*Mathf.PI*4)*9*envelope;
                scale=new Vector3(.025f,-.025f,0)*Mathf.Sin(phase*Mathf.PI*8)*envelope;break;
            case "stretching":
                scale=new Vector3(.055f,-.045f,0)*envelope;offset.y=-5*envelope;break;
            case "curious":tilt=Mathf.Sin(phase*Mathf.PI*2)*7*envelope;break;
        }
        offset*=size;
    }
}
