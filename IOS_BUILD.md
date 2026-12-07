# Purrscan for iPhone

For installation on a phone, see [IOS_INSTALL.md](IOS_INSTALL.md). The final device build requires Apple signing through Xcode or a configured macOS build service.

Status: Xcode project export succeeded on November 17, 2026, using Unity 6000.4.5f1. iOS Build Support is now installed.
Output: `build/Purrscan-iOS-Xcode`. The export reported 0 errors and 363 warnings, including inference-package Metal compute shader variant warnings.
No signed IPA, Xcode compilation, or iPhone device validation has been produced. The Windows export must still be compiled and signed on a Mac.

## Build

1. Use Unity 6000.4.5f1 with iOS Build Support. For a local end-to-end build, use a Mac with a compatible Xcode installation.
2. Copy Assets, Packages, and ProjectSettings to the Mac (omit Library, Temp, Logs, and existing builds), or open the project from source control.
3. Run **Purrscan > iOS > Configure iPhone**. The initial bundle ID is `com.purrscan.app`; change it to your own unique ID in iOS Player Settings. Set the signing team and build number for your Apple account.
4. In **File > Build Profiles**, select iOS and switch to that platform. Wait for importing/compilation to finish, then run **Purrscan > iOS > Export Xcode Project**. This includes MainMenu and SampleScene and exports into a new timestamped build/iOS folder.
5. Open the exported Xcode project (or workspace if native dependencies create one), select your signing team and connected iPhone, then build and run.
6. For distribution, archive and distribute through Xcode using the appropriate Apple account and provisioning. Unity Build Automation on macOS is an alternative to a local Mac; it still requires signing configuration for distribution.

## Included compatibility work

- Explicit iOS camera authorization and denial handling.
- Camera usage description, iPhone target, device SDK, IL2CPP, and repeatable export command.
- iOS uses the existing Unity WebCamTexture camera path. Android Camera2 bridge stays Android-only.
- NativeGallery already includes an iOS implementation; verify its generated photo usage descriptions and picker on device.
- Existing CPU ML models remain unchanged and require on-device validation.

## Known limitations and device checks

- iOS torch control is not implemented; the existing fallback disables the flash button.
- Training ZIP export has no iOS share sheet yet; the current fallback only copies its sandbox path. This requires further work before offering the training-export feature on iPhone.
- Verify camera permission allow/deny, rear-camera selection, portrait orientation, photo picker/cancel, retake, background/resume, and repeated scans.
- Compare ML results using the same reference images in Unity Editor and on iPhone. Check scan time, memory use, and app responsiveness.
- Check notched-screen safe areas, keyboard, companion dragging, audio, and saved history/care after relaunch.
- Review app icons, launch presentation, privacy disclosures, signing, and store metadata before release.

No device compatibility or App Store acceptance is claimed by Editor compilation alone.
