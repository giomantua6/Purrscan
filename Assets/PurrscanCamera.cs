using UnityEngine;
using UnityEngine.UI;
using System.Collections;

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

public class PurrscanCamera : MonoBehaviour
{
    [Header("Camera UI")]
    public RawImage cameraPreview;
    public RawImage photoPreview;

    [Header("Buttons")]
    public Button captureButton;
    public Button retakeButton;
    public Button uploadButton;
    private bool pickingPhoto;
    PurrscanScanReview scanReview;
    bool returnToReview;
    private bool uploadEntry;
    private bool flashOn;
    private Text flashLabel;
    private RawImage flashIcon;
    private Button flashButton;
    private Transform navigation;
    private RectTransform previewViewport;
    private Coroutine cameraRoutine;
    private bool dexSelected,appPaused,cameraInitialized;

    [Header("Mobile Controls")]
    [SerializeField] private float zoomSpeed = 0.5f;
    [SerializeField] private float minZoom = 1f;
    [SerializeField] private float maxZoom = 5f;
    [SerializeField] private float panSpeed = 0.01f;

    private PurrscanML scanner;
    private PurrscanCameraFeed webcamTexture;
    private Texture2D capturedPhoto;
    private bool lastInputWasCamera;
    private bool previewVerticallyMirrored;
    private float previewRotationAngle;
    public bool LastInputWasCamera => lastInputWasCamera;
    public Texture2D CurrentPhoto => capturedPhoto;
    
    // Mobile interaction
    private float currentZoom = 1f;
    
    
    

    void Start()
    {
        PurrscanUI.Content(cameraPreview.GetComponentInParent<Canvas>(),null,true);
        scanner = GetComponent<PurrscanML>();
        if (!scanner) scanner = gameObject.AddComponent<PurrscanML>();

        // Button actions
        captureButton.onClick.AddListener(CapturePhoto);
        retakeButton.onClick.AddListener(RetakePhoto);

        if (!uploadButton)
        {
            var canvas = cameraPreview.GetComponentInParent<Canvas>();
            var upload = PurrscanUI.Content(canvas).Find("Upload Photo");
            if (upload) uploadButton = upload.GetComponent<Button>();
        }
        if (uploadButton) uploadButton.onClick.AddListener(UploadPhoto);

        uploadEntry=PurrscanRoutes.ConsumeUpload();
        CreateNavigationBar();
        if(uploadEntry)PurrscanFloatingCompanion.Teach(PurrscanUI.Content(cameraPreview.GetComponentInParent<Canvas>()),PurrscanRoutes.Page.Upload);
        CreatePreviewGrid();
        ApplyScannerTheme();
        // Initial UI
        cameraPreview.gameObject.SetActive(true);
        photoPreview.gameObject.SetActive(false);

        captureButton.gameObject.SetActive(true);
        retakeButton.gameObject.SetActive(false);

        // Start camera
        cameraInitialized=true;
        if(uploadEntry)StartCoroutine(OpenGalleryNextFrame());else RestartCamera();
    }

    IEnumerator OpenGalleryNextFrame(){yield return null;UploadPhoto();}

    void Update()
    {
        if(webcamTexture!=null)
        {
            webcamTexture.PollFrame();
            if(cameraPreview.texture!=webcamTexture.texture)cameraPreview.texture=webcamTexture.texture;
            var message=webcamTexture.TakeMessage();
            if(!string.IsNullOrEmpty(message) && scanner)scanner.ShowMessage(message);
        }
        RefreshFlashState();
        if (uploadButton) uploadButton.interactable = !scanReview && !pickingPhoto && scanner && !scanner.IsBusy && !scanner.IsAwaitingConfirmation;
        retakeButton.interactable = scanner && !scanner.IsBusy && !scanner.IsAwaitingConfirmation && !pickingPhoto && !scanReview;
        captureButton.interactable = scanner && !scanner.IsBusy && !scanner.IsAwaitingConfirmation && !pickingPhoto && !scanReview && webcamTexture!=null && webcamTexture.isPlaying && webcamTexture.width>16 && !webcamTexture.TorchPending;
        if(previewViewport){var grid=previewViewport.Find("Camera Grid");if(grid)grid.gameObject.SetActive(cameraPreview.gameObject.activeSelf);}
        if (webcamTexture==null || !webcamTexture.isPlaying) return;

        ApplyCameraPreviewOrientation();
        HandleMobileInput();
        ApplyZoomAndPan();
    }

    void HandleMobileInput()
    {
#if ENABLE_INPUT_SYSTEM
        // Preview gestures never run on top of UI buttons.
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse != null && RectTransformUtility.RectangleContainsScreenPoint(cameraPreview.rectTransform, mouse.position.ReadValue()))
        {
            float scroll = mouse.scroll.ReadValue().y;
            currentZoom = Mathf.Clamp(currentZoom + scroll * 0.002f, minZoom, maxZoom);
        }
        var screen = UnityEngine.InputSystem.Touchscreen.current;
        if (screen != null && screen.touches.Count >= 2)
        {
            var a = screen.touches[0]; var b = screen.touches[1];
            if (a.press.isPressed && b.press.isPressed &&
                RectTransformUtility.RectangleContainsScreenPoint(cameraPreview.rectTransform, a.position.ReadValue()) &&
                RectTransformUtility.RectangleContainsScreenPoint(cameraPreview.rectTransform, b.position.ReadValue()))
            {
                float now = Vector2.Distance(a.position.ReadValue(), b.position.ReadValue());
                float before = Vector2.Distance(a.position.ReadValue()-a.delta.ReadValue(), b.position.ReadValue()-b.delta.ReadValue());
                currentZoom = Mathf.Clamp(currentZoom+(now-before)*0.005f, minZoom, maxZoom);
            }
        }
#endif
    }

    void ApplyZoomAndPan()
    {
        // Zoom inside the preview; never enlarge its UI rectangle over the controls.
        float size = 1f/currentZoom;
        float x = (1f-size)*0.5f;
        float y = previewVerticallyMirrored ? (1f+size)*0.5f : (1f-size)*0.5f;
        cameraPreview.uvRect = new Rect(x,y,size,previewVerticallyMirrored ? -size : size);
    }

    void ApplyCameraPreviewOrientation()
    {
        if(previewViewport){var grid=previewViewport.Find("Camera Grid");if(grid)grid.gameObject.SetActive(cameraPreview.gameObject.activeSelf);}
        if (webcamTexture==null || !webcamTexture.isPlaying) return;

        // Android camera sensors commonly report a 90 or 270 degree correction.
        // Rotate the UI image so the live preview is upright on the phone.
        previewRotationAngle = webcamTexture.videoRotationAngle;
        previewVerticallyMirrored = webcamTexture.videoVerticallyMirrored;
        cameraPreview.rectTransform.localEulerAngles = new Vector3(0f, 0f, -previewRotationAngle);
        if(previewViewport && webcamTexture.width>16){bool swap=previewRotationAngle==90||previewRotationAngle==270;var area=previewViewport.rect.size;float w=swap?webcamTexture.height:webcamTexture.width;float h=swap?webcamTexture.width:webcamTexture.height;float scale=Mathf.Max(area.x/w,area.y/h);var rt=cameraPreview.rectTransform;rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.anchoredPosition=Vector2.zero;rt.sizeDelta=new Vector2(webcamTexture.width,webcamTexture.height)*scale;}
    }


    void RestartCamera()
    {
        StopCamera();
        if(!dexSelected && !appPaused)cameraRoutine=StartCoroutine(StartCamera());
    }
    void StopCamera()
    {
        if(cameraRoutine!=null){StopCoroutine(cameraRoutine);cameraRoutine=null;}
        if(webcamTexture!=null){webcamTexture.Dispose();webcamTexture=null;}
        if(cameraPreview)cameraPreview.texture=null;
        RefreshFlashState();
    }
    void OnApplicationPause(bool paused)
    {
        bool wasPaused=appPaused;
        appPaused=paused;
        if(!cameraInitialized)return;
        if(paused)StopCamera();
        else if(wasPaused && !pickingPhoto && !dexSelected && cameraPreview && cameraPreview.gameObject.activeSelf)RestartCamera();
    }
    public bool CanNavigate=>!scanReview&&!pickingPhoto && (!scanner || (!scanner.IsBusy && !scanner.IsAwaitingConfirmation));
    public void PrepareToLeave(){if(CanNavigate)StopCamera();}
    public void OpenCameraTab()
    {
        if(!CanNavigate)return;
        var root=PurrscanUI.Content(cameraPreview.GetComponentInParent<Canvas>());
        foreach(var name in new[]{"Breed Details","Breed Gallery","Saved Photo","Dex Profile","Scan Matches"})
        {var overlay=root.Find(name);if(overlay){overlay.name="Closing "+name;overlay.gameObject.SetActive(false);Destroy(overlay.gameObject);}}
        PurrscanFloatingCompanion.Teach(root,PurrscanRoutes.Page.Camera);
        dexSelected=false;if(previewViewport)previewViewport.gameObject.SetActive(true);RetakePhoto();
    }
    public void OpenCatDexTab(){PurrscanRoutes.Go(PurrscanRoutes.Page.CatDex);}

    IEnumerator StartCamera()
    {
        // Let the previous native camera release before opening a replacement.
        yield return null;
#if UNITY_ANDROID && !UNITY_EDITOR

        // Request camera permission
        if (!Permission.HasUserAuthorizedPermission(
            Permission.Camera))
        {
            int response=0;var callbacks=new PermissionCallbacks();
            callbacks.PermissionGranted+=permission=>response=1;
            callbacks.PermissionDenied+=permission=>response=-1;
            Permission.RequestUserPermission(Permission.Camera,callbacks);
            while(response==0)yield return null;
        }

        // Check permission
        if (!Permission.HasUserAuthorizedPermission(
            Permission.Camera))
        {
            scanner.ShowMessage("Allow camera access in Settings to take a photo.");
            yield break;
        }

#endif
#if UNITY_IOS && !UNITY_EDITOR
        if(!Application.HasUserAuthorization(UserAuthorization.WebCam))
            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        if(!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            scanner.ShowMessage("Allow camera access in iPhone Settings to scan. You can still upload a photo.");
            cameraRoutine=null;
            yield break;
        }
#endif

        string cameraName="";
#if !UNITY_ANDROID || UNITY_EDITOR
        // Desktop continues to use Unity's webcam preview.
        WebCamDevice[] devices = WebCamTexture.devices;

        if (devices.Length == 0)
        {
            scanner.ShowMessage("No camera detected. You can still upload a photo.");
            yield break;
        }

        // Prefer the rear camera
        cameraName = devices[0].name;

        for (int i = 0; i < devices.Length; i++)
        {
            if (!devices[i].isFrontFacing)
            {
                cameraName = devices[i].name;
                break;
            }
        }
#endif

        // Create camera texture
        webcamTexture = new PurrscanCameraFeed(
            cameraName,
            1280,
            720,
            30
        );

        // Display live camera feed
        cameraPreview.texture = webcamTexture.texture;

        // Start camera
        try { webcamTexture.Play(); }
        catch(System.Exception e)
        {
            webcamTexture.Dispose();webcamTexture=null;
            scanner.ShowMessage("Could not start the camera. Return to Camera to retry.");
            Debug.LogWarning(e.Message);cameraRoutine=null;yield break;
        }

        float deadline=Time.realtimeSinceStartup+12f;
        while(webcamTexture!=null && !webcamTexture.Failed &&
              (!webcamTexture.isPlaying || webcamTexture.width<32) && Time.realtimeSinceStartup<deadline)
            yield return null;
        if(webcamTexture==null){cameraRoutine=null;yield break;}
        if(webcamTexture.Failed || !webcamTexture.isPlaying || webcamTexture.width<32)
        {
            var message=webcamTexture.TakeMessage();
            scanner.ShowMessage(string.IsNullOrEmpty(message)?"Camera unavailable. Close other camera apps, then return to Camera.":message);
            webcamTexture.Dispose();webcamTexture=null;RefreshFlashState();cameraRoutine=null;yield break;
        }

        Debug.Log("Camera started!");
        // Let the device camera initialize its orientation metadata before the first draw.
        yield return null;
        ApplyCameraPreviewOrientation();
        ApplyZoomAndPan();
        cameraRoutine=null;
    }


    void CreateNavigationBar()
    {
        var canvas=cameraPreview.GetComponentInParent<Canvas>();
        canvas.GetComponent<PurrscanResponsiveCanvas>().fillAvailable=true;
        var root=PurrscanUI.Content(canvas);
        navigation=PurrscanRoutes.Navigation(canvas,PurrscanRoutes.Page.Camera);
        var flash=PurrscanUI.Button(root,"Flash Toggle","",new Vector2(.80f,.91f),new Vector2(.96f,.99f),ToggleFlash,false);
        flashButton=flash;flash.interactable=false;
        flashIcon=AddIcon(flash.transform,"no-flash",new Vector2(.25f,.34f),new Vector2(.75f,.90f));
        flashLabel=PurrscanUI.Label(flash.transform,"State","OFF",new Vector2(0,.02f),new Vector2(1,.31f),17);
        var title=root.Find("Scanner Title") as RectTransform;
        if(title)SetBounds(title,new Vector2(.23f,.92f),new Vector2(.77f,.985f));
        PurrscanUI.Logo(root,new Vector2(.04f,.915f),new Vector2(.22f,.995f));
        SetBounds(captureButton.GetComponent<RectTransform>(),new Vector2(.40f,.145f),new Vector2(.60f,.245f));
        foreach(var label in captureButton.GetComponentsInChildren<Text>(true))label.text=string.Empty;
        AddIcon(captureButton.transform,"capture",new Vector2(.15f,.15f),new Vector2(.85f,.85f));
        SetBounds(retakeButton.GetComponent<RectTransform>(),new Vector2(.40f,.145f),new Vector2(.60f,.245f));
        foreach(var label in retakeButton.GetComponentsInChildren<Text>(true))label.text=string.Empty;
        AddIcon(retakeButton.transform,"capture",new Vector2(.15f,.15f),new Vector2(.85f,.85f));
        if(uploadButton){SetBounds(uploadButton.GetComponent<RectTransform>(),new Vector2(.74f,.155f),new Vector2(.91f,.235f));
            foreach(var label in uploadButton.GetComponentsInChildren<Text>(true))label.text=string.Empty;
            AddIcon(uploadButton.transform,"upload image",new Vector2(.16f,.16f),new Vector2(.84f,.84f));}
        var viewport=PurrscanUI.Panel(root,"Camera Viewport",new Vector2(0,.26f),new Vector2(1,.90f),Color.black);
        previewViewport=viewport.GetComponent<RectTransform>();viewport.AddComponent<RectMask2D>();
        cameraPreview.transform.SetParent(viewport.transform,false);
        photoPreview.transform.SetParent(viewport.transform,false);
        SetBounds(cameraPreview.rectTransform,Vector2.zero,Vector2.one);
        SetBounds(photoPreview.rectTransform,Vector2.zero,Vector2.one);
        var tips=PurrscanDesign.Card(root,"Before Scanning Tips",new Vector2(.04f,.80f),new Vector2(.96f,.89f),new Color(0,0,0,.65f));
        tips.GetComponent<Image>().raycastTarget=false;
        var tipText=PurrscanDesign.Text(tips.transform,"Photo Tips","Use bright, even light. One cat per photo.\nMove closer so the cat fills the frame.",new Vector2(.04f,.08f),new Vector2(.96f,.92f),23,false,TextAnchor.MiddleCenter);
        tipText.color=Color.white;tipText.resizeTextForBestFit=true;tipText.resizeTextMinSize=18;tipText.resizeTextMaxSize=23;
        // Navigation creates the companion before the preview. Keep it above
        // the live/photo viewport; later review dialogs still appear over it.
        var companion=root.Find("Floating Companion");
        if(companion)companion.SetAsLastSibling();
    }
    static void SetBounds(RectTransform rt,Vector2 min,Vector2 max)
    {
        rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=rt.offsetMax=Vector2.zero;
    }
    RawImage AddIcon(Transform parent,string asset,Vector2 min,Vector2 max)
    {return PurrscanDesign.Icon(parent,asset,min,max);}
    void CreatePreviewGrid()
    {
        var grid=new GameObject("Camera Grid",typeof(RectTransform));grid.transform.SetParent(previewViewport,false);
        var root=grid.GetComponent<RectTransform>();root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        for(int i=1;i<=2;i++)
        {
            var v=NewGridLine(grid.transform,"Vertical Grid "+i);v.anchorMin=new Vector2(i/3f,0);v.anchorMax=new Vector2(i/3f,1);v.sizeDelta=new Vector2(2,0);
            var h=NewGridLine(grid.transform,"Horizontal Grid "+i);h.anchorMin=new Vector2(0,i/3f);h.anchorMax=new Vector2(1,i/3f);h.sizeDelta=new Vector2(0,2);
        }
    }
    RectTransform NewGridLine(Transform parent,string name)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var rt=go.GetComponent<RectTransform>();
        var image=go.GetComponent<Image>();image.color=new Color(1,1,1,.55f);image.raycastTarget=false;return rt;
    }
    void ToggleFlash()
    {
        if(webcamTexture==null || !webcamTexture.isPlaying || webcamTexture.TorchPending ||
           dexSelected || appPaused || pickingPhoto || !cameraPreview.gameObject.activeSelf ||
           !scanner || scanner.IsBusy || scanner.IsAwaitingConfirmation)return;
        if(!webcamTexture.SetTorch(!webcamTexture.TorchOn))
            scanner.ShowMessage("Flash is unavailable on this camera.");
        RefreshFlashState();
    }
    void RefreshFlashState()
    {
        bool running=webcamTexture!=null && webcamTexture.isPlaying;
        bool available=running && webcamTexture.FlashAvailable;
        bool enabled=available && webcamTexture.TorchOn;
        if(flashIcon && (flashOn!=enabled || !flashIcon.texture))
            flashIcon.texture=Resources.Load<Texture2D>(enabled?"Navigation/flash":"Navigation/no-flash");
        flashOn=enabled;
        if(flashLabel)flashLabel.text=running && !available?"N/A":(enabled?"ON":"OFF");
        if(flashButton)flashButton.interactable=available && !webcamTexture.TorchPending && !dexSelected && !appPaused &&
            !pickingPhoto && cameraPreview.gameObject.activeSelf && scanner && !scanner.IsBusy && !scanner.IsAwaitingConfirmation;
    }
    void ApplyScannerTheme()
    {
        var canvas=cameraPreview.GetComponentInParent<Canvas>();
        if (Camera.main) Camera.main.backgroundColor=PurrscanUI.Background;
        foreach(var button in canvas.GetComponentsInChildren<Button>(true))
        {
            if(navigation && button.transform.IsChildOf(navigation))continue;
            // Companion speech buttons use a RawImage and keep their own artwork.
            if(!button.GetComponent<Image>())continue;
            PurrscanUI.Round(button.gameObject);if(!button.GetComponent<PurrscanButtonMotion>())button.gameObject.AddComponent<PurrscanButtonMotion>();
            bool main=false;
            var image=button.GetComponent<Image>();if(image)image.color=main?PurrscanUI.Orange:PurrscanUI.Cream;
            foreach(var text in button.GetComponentsInChildren<Text>(true)){text.font=PurrscanUI.BodyFont;text.color=main?Color.white:PurrscanUI.Ink;}
        }
        var title=PurrscanUI.Content(canvas).Find("Scanner Title");if(title){title.GetComponent<Text>().font=PurrscanUI.TitleFont;title.GetComponent<Text>().color=PurrscanUI.Orange;}
    }
    public void ShowBreedDetails(string breed, float score, bool fromCamera, Texture2D image)
    {
        bool eligible=fromCamera && lastInputWasCamera && image==capturedPhoto;
        string status=eligible?"Camera capture confirmed":"Upload preview / CatDex stays locked";
        if(eligible)
        {
            try { if(CatDexStore.Unlock(breed,image,true,this))status="Discovered in your CatDex"; }
            catch(System.Exception e){status="Could not save CatDex entry. Please try again.";Debug.LogException(e);}
        }
        PurrscanDexProfile.Show(photoPreview.GetComponentInParent<Canvas>(),breed,status);
    }

    public void ReturnToMenu()
    {
        if(!CanNavigate)return;
        PurrscanRoutes.Go(PurrscanRoutes.Page.Home);
    }

    public void CapturePhoto()
    {
        if (webcamTexture == null ||
            !webcamTexture.isPlaying)
        {
            Debug.Log("Camera is not running!");
            return;
        }

        if (scanReview || pickingPhoto || scanner.IsBusy || scanner.IsAwaitingConfirmation || webcamTexture.width < 32 || webcamTexture.TorchPending) return;
        if (capturedPhoto) Destroy(capturedPhoto);

        // Create a texture from the camera image
        capturedPhoto = new Texture2D(
            webcamTexture.width,
            webcamTexture.height,
            TextureFormat.RGB24,
            false
        );

        // Copy camera pixels
        capturedPhoto.SetPixels32(
            webcamTexture.GetPixels32()
        );

        // Apply the captured image
        capturedPhoto.Apply();

        capturedPhoto = OrientPhoto(capturedPhoto, webcamTexture.videoRotationAngle, webcamTexture.videoVerticallyMirrored);

        var label = retakeButton.GetComponentInChildren<Text>();
        if (label) label.text = string.Empty;
        // Display captured photo
        photoPreview.texture = capturedPhoto;

        // Switch UI
        cameraPreview.gameObject.SetActive(false);
        photoPreview.gameObject.SetActive(true);

        captureButton.gameObject.SetActive(false);
        retakeButton.gameObject.SetActive(true);

        // Stop camera
        StopCamera();

        lastInputWasCamera = true;
        ReviewPhoto();
        Debug.Log("Photo captured!");
    }

    public void UploadPhoto()
    {
        if (scanReview || !scanner || scanner.IsBusy || scanner.IsAwaitingConfirmation || pickingPhoto || NativeGallery.IsMediaPickerBusy()) return;
        PurrscanFloatingCompanion.Teach(PurrscanUI.Content(cameraPreview.GetComponentInParent<Canvas>()),PurrscanRoutes.Page.Upload);
        pickingPhoto = true;
        try
        {
            NativeGallery.GetImageFromGallery(path =>
            {
                if (!this) return;
                pickingPhoto = false;
                if (!string.IsNullOrEmpty(path)){returnToReview=false;uploadEntry=false;LoadUploadedPhoto(path);}
                else if(returnToReview){returnToReview=false;ReviewPhoto();}
                else if(uploadEntry){uploadEntry=false;PurrscanRoutes.Go(PurrscanRoutes.Page.Home);}
                else if(webcamTexture==null && cameraPreview.gameObject.activeSelf)RestartCamera();
            }, "Choose a cat photo", "image/*");
        }
        catch (System.Exception e)
        {
            pickingPhoto = false;
            scanner.ShowMessage("Could not open photos. Please try again.");
            if(returnToReview){returnToReview=false;ReviewPhoto();}
            Debug.LogException(e);
        }
    }

    // Shared entry point for the native gallery and editor image checks.
    public void LoadUploadedPhoto(string path)
    {
        if (scanReview || !scanner || scanner.IsBusy || scanner.IsAwaitingConfirmation || string.IsNullOrEmpty(path)) return;
        Texture2D image = null;
        try
        {
            // Keep CPU pixels readable for inference. NativeGallery also handles EXIF rotation.
            image = NativeGallery.LoadImageAtPath(path, 1600, false, false);
            if (!image) { scanner.ShowMessage("Could not read this photo. Try a JPG or PNG."); return; }
            if (capturedPhoto) Destroy(capturedPhoto);
            capturedPhoto = image;
            photoPreview.texture = capturedPhoto;
            photoPreview.uvRect = new Rect(0,0,1,1);
            cameraPreview.gameObject.SetActive(false);
            photoPreview.gameObject.SetActive(true);
            captureButton.gameObject.SetActive(false);
            retakeButton.gameObject.SetActive(true);
            var label = retakeButton.GetComponentInChildren<Text>();
            if (label) label.text = string.Empty;
            StopCamera();
            lastInputWasCamera = false;
            ReviewPhoto();
        }
        catch (System.Exception e)
        {
            if (image && image != capturedPhoto) Destroy(image);
            scanner.ShowMessage("Could not load this photo. Please try another.");
            Debug.LogException(e);
        }
    }


    void ReviewPhoto()
    {
        if(!capturedPhoto||scanReview)return;
        bool fromCamera=lastInputWasCamera;
        scanReview=PurrscanScanReview.Show(photoPreview.GetComponentInParent<Canvas>(),capturedPhoto,fromCamera,
            chosen=>
            {
                scanReview=null;
                if(chosen!=capturedPhoto){var old=capturedPhoto;capturedPhoto=chosen;if(old)Destroy(old);}
                photoPreview.texture=capturedPhoto;photoPreview.uvRect=new Rect(0,0,1,1);
                scanner.Scan(capturedPhoto,fromCamera);
            },
            ()=>
            {
                scanReview=null;
                if(fromCamera)RetakePhoto();
                else{returnToReview=true;UploadPhoto();if(!pickingPhoto&&returnToReview){returnToReview=false;ReviewPhoto();}}
            },()=>{scanReview=null;PurrscanRoutes.Go(PurrscanRoutes.Page.Home);});
    }

    public void RetakePhoto()
    {
        if(scanReview || !scanner || scanner.IsBusy || scanner.IsAwaitingConfirmation)return;
        lastInputWasCamera=false;currentZoom=1f;
        scanner.ClearResult();
        photoPreview.gameObject.SetActive(false);cameraPreview.gameObject.SetActive(true);
        captureButton.gameObject.SetActive(true);retakeButton.gameObject.SetActive(false);
        RestartCamera();
    }

    static Texture2D OrientPhoto(Texture2D source, int angle, bool mirrored)
    {
        int w=source.width,h=source.height;
        bool swap=angle==90 || angle==270;
        var result=new Texture2D(swap?h:w,swap?w:h,TextureFormat.RGB24,false);
        var src=source.GetPixels32(); var dst=new Color32[src.Length];
        for(int y=0;y<h;y++) for(int x=0;x<w;x++)
        {
            int sy=mirrored?h-1-y:y;
            int dx=x,dy=y;
            if(angle==90) {dx=y;dy=w-1-x;}
            else if(angle==180) {dx=w-1-x;dy=h-1-y;}
            else if(angle==270) {dx=h-1-y;dy=x;}
            dst[dy*result.width+dx]=src[sy*w+x];
        }
        result.SetPixels32(dst);result.Apply();Destroy(source);return result;
    }

    void OnDestroy(){StopCamera();if(capturedPhoto)Destroy(capturedPhoto);}
}
