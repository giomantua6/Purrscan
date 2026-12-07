using UnityEditor;
using UnityEngine;
using System.IO;
using Unity.InferenceEngine;

public static class PurrscanMLValidation
{
    [MenuItem("Purrscan/Validate ML Models")]
    public static void Run()
    {
        var go=new GameObject("ML Validation (temporary)");
        try
        {
            var scanner=go.AddComponent<PurrscanML>();
            var report="Unity ML smoke test\n";
            foreach(var name in new[]{"cat","dog","flower"})
            {
                var path=Path.Combine(Application.dataPath,"../MLValidation/"+name+".jpg");
                if(!File.Exists(path)) continue;
                var tex=new Texture2D(2,2,TextureFormat.RGB24,false);
                try { tex.LoadImage(File.ReadAllBytes(path)); scanner.Evaluate(tex,false); report+=name+": "+scanner.Status+"\n"; }
                finally { Object.DestroyImmediate(tex); }
            }
            File.WriteAllText(Path.Combine(Application.dataPath,"../MLValidation/unity-validation.txt"),report);
            Debug.Log(report); SessionState.SetBool("PurrscanMLValidated",true);
        }
        catch(System.Exception e) { Debug.LogException(e); }
        finally { Object.DestroyImmediate(go); }
    }
}
