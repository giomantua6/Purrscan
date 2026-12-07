using System;
using UnityEngine;

// Android owns one Camera2 session for both preview and torch. Desktop keeps WebCamTexture.
public sealed class PurrscanCameraFeed : IDisposable
{
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaObject bridge;
    Texture2D frame;
    bool playing, disposed;
    int rotation;
    public Texture texture => frame;
    public bool isPlaying => playing;
    public int width => frame ? frame.width : 0;
    public int height => frame ? frame.height : 0;
    public int videoRotationAngle => rotation;
    public bool videoVerticallyMirrored => false;
    public bool FlashAvailable { get; private set; }
    public bool TorchOn { get; private set; }
    public bool TorchPending { get; private set; }
    public bool Failed { get; private set; }
    public string Message { get; private set; }

    public PurrscanCameraFeed(string device, int requestedWidth, int requestedHeight, int fps)
    {
        try
        {
            using(var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                bridge = new AndroidJavaObject("com.purrscan.camera.PurrscanCameraBridge", activity);
            frame = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bridge.Call("start", requestedWidth, requestedHeight);
        }
        catch(Exception e) { Failed = true; Message = "Camera could not start: " + e.Message; Dispose(); }
    }
    public void Play() { /* The native session starts asynchronously in the constructor. */ }
    public void PollFrame()
    {
        if(disposed || bridge == null) return;
        try
        {
            Failed = bridge.Call<bool>("hasFailed");
            playing = bridge.Call<bool>("isReady");
            FlashAvailable = playing && bridge.Call<bool>("hasFlash");
            TorchOn = playing && bridge.Call<bool>("isTorchOn");
            TorchPending = playing && bridge.Call<bool>("isTorchPending");
            var message = bridge.Call<string>("takeMessage");
            if(!string.IsNullOrEmpty(message)) Message = message;
            var bytes = bridge.Call<byte[]>("takeFrame");
            if(bytes == null || bytes.Length == 0) return;
            int w = bridge.Call<int>("getWidth"), h = bridge.Call<int>("getHeight");
            if(w < 1 || h < 1 || bytes.Length != w * h * 4) return;
            if(frame.width != w || frame.height != h)
            {
                UnityEngine.Object.Destroy(frame);
                frame = new Texture2D(w, h, TextureFormat.RGBA32, false);
            }
            frame.LoadRawTextureData(bytes); frame.Apply(false, false);
            rotation = bridge.Call<int>("getRotation");
        }
        catch(Exception e) { Failed = true; playing = false; Message = "Camera unavailable: " + e.Message; }
    }
    public bool SetTorch(bool enabled)
    {
        if(disposed || bridge == null || !FlashAvailable || TorchPending) return false;
        try { bool accepted = bridge.Call<bool>("setTorch", enabled); if(accepted) TorchPending = true; return accepted; }
        catch(Exception e) { Message = "Flash unavailable: " + e.Message; return false; }
    }
    public Color32[] GetPixels32() => frame.GetPixels32();
    public string TakeMessage() { var result = Message; Message = null; return result; }
    public void Dispose()
    {
        if(disposed) return; disposed = true;
        if(bridge != null)
        {
            try { bridge.Call("stop"); } catch(Exception e) { Debug.LogWarning("Camera shutdown: " + e.Message); }
            bridge.Dispose(); bridge = null;
        }
        if(frame) UnityEngine.Object.Destroy(frame);
        frame = null; playing = false; TorchOn = false; TorchPending = false;
    }
#else
    WebCamTexture webcam;
    public Texture texture => webcam;
    public bool isPlaying => webcam && webcam.isPlaying;
    public int width => webcam ? webcam.width : 0;
    public int height => webcam ? webcam.height : 0;
    public int videoRotationAngle => webcam ? webcam.videoRotationAngle : 0;
    public bool videoVerticallyMirrored => webcam && webcam.videoVerticallyMirrored;
    public bool FlashAvailable => false;
    public bool TorchOn => false;
    public bool TorchPending => false;
    public bool Failed => false;
    public PurrscanCameraFeed(string device, int w, int h, int fps) { webcam = new WebCamTexture(device, w, h, fps); }
    public void Play() { if(webcam) webcam.Play(); }
    public void PollFrame() { }
    public bool SetTorch(bool enabled) => false;
    public Color32[] GetPixels32() => webcam.GetPixels32();
    public string TakeMessage() => null;
    public void Dispose() { if(webcam) { webcam.Stop(); UnityEngine.Object.Destroy(webcam); webcam = null; } }
#endif
}
