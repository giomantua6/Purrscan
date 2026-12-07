using UnityEngine;

// Advisory heuristics, not a cat detector or a prediction of breed accuracy.
public static class PurrscanPhotoQuality
{
    public struct Result
    {
        public bool dark,soft,small;
        public float brightness,detail;
        public bool HasWarning=>dark||soft||small;
        public string Message
        {
            get
            {
                string text="";
                if(dark)text+="Photo looks dark. Try brighter, even lighting.\n";
                if(soft)text+="Photo may be blurry or low-detail. Hold steady and focus on the cat.\n";
                if(small)text+="Selected area is small. A closer, higher-resolution photo may help.\n";
                return text.Length>0?text.TrimEnd():"No obvious lighting or sharpness issues. This does not guarantee a correct breed match.";
            }
        }
    }
    public static RectInt PixelBounds(Texture2D source,Rect region)
    {
        int x=Mathf.Clamp(Mathf.FloorToInt(region.xMin*source.width),0,source.width-1);
        int y=Mathf.Clamp(Mathf.FloorToInt(region.yMin*source.height),0,source.height-1);
        int right=Mathf.Clamp(Mathf.CeilToInt(region.xMax*source.width),x+1,source.width);
        int top=Mathf.Clamp(Mathf.CeilToInt(region.yMax*source.height),y+1,source.height);
        return new RectInt(x,y,right-x,top-y);
    }
    public static Result Assess(Texture2D source,Rect region)
    {
        var bounds=PixelBounds(source,region);
        const int size=96;
        var gray=new float[size*size];float sum=0;int darkPixels=0;
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            var c=source.GetPixelBilinear((bounds.x+(x+.5f)*bounds.width/size)/source.width,
                (bounds.y+(y+.5f)*bounds.height/size)/source.height);
            float l=.299f*c.r+.587f*c.g+.114f*c.b;gray[y*size+x]=l;sum+=l;
            if(l<.12f)darkPixels++;
        }
        float lapSum=0,lapSquared=0;int count=0;
        for(int y=1;y<size-1;y++)for(int x=1;x<size-1;x++)
        {
            int i=y*size+x;
            float lap=gray[i-1]+gray[i+1]+gray[i-size]+gray[i+size]-4*gray[i];
            lapSum+=lap;lapSquared+=lap*lap;count++;
        }
        float mean=sum/gray.Length,detail=Mathf.Max(0,lapSquared/count-Mathf.Pow(lapSum/count,2));
        return new Result{brightness=mean,detail=detail,dark=mean<.18f||darkPixels>gray.Length*.65f,
            soft=detail<.00045f,small=bounds.width<224||bounds.height<224};
    }
    // Caller owns a new crop; a full-image selection returns the original texture.
    public static Texture2D Crop(Texture2D source,Rect region)
    {
        var r=PixelBounds(source,region);
        if(r.x==0&&r.y==0&&r.width==source.width&&r.height==source.height)return source;
        var pixels=source.GetPixels32();var cropped=new Color32[r.width*r.height];
        for(int y=0;y<r.height;y++)System.Array.Copy(pixels,(r.y+y)*source.width+r.x,cropped,y*r.width,r.width);
        var result=new Texture2D(r.width,r.height,TextureFormat.RGB24,false);
        result.SetPixels32(cropped);result.Apply();return result;
    }
}
