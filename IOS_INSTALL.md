# Install Purrscan on an iPhone

An exported Unity/Xcode project is source for building the app. It cannot be installed by tapping it on an iPhone. A signed iPhone app must be built first.

## Install on your own iPhone using a Mac

You need a Mac with Xcode, an Apple Account, an iPhone, and a USB cable. A personal Apple Account can be used for development testing subject to Apple's provisioning limits; TestFlight distribution requires Apple Developer Program membership.

1. Transfer the exported Xcode project folder to the Mac and unzip it if necessary.
2. Open `Unity-iPhone.xcodeproj`. If a build dependency generated an `.xcworkspace`, open the workspace instead.
3. In Xcode Settings, add your Apple Account under Accounts / Apple Accounts.
4. Select the `Unity-iPhone` application target, open **Signing & Capabilities**, enable **Automatically manage signing**, and choose your team. Use a bundle identifier you control, for example `com.yourname.purrscan`.
5. Connect and unlock your iPhone. Accept **Trust This Computer** if asked. Select the iPhone as the run destination, rather than an iPhone simulator.
6. If Xcode asks, enable **Settings > Privacy & Security > Developer Mode** on the iPhone, restart it, and confirm Developer Mode. If the option is missing, pair it with Xcode and attempt to run first.
7. Click Xcode's **Run** button. Xcode compiles, signs, installs, and launches Purrscan. Follow any device trust or signing prompts it displays.
8. Open Camera in Purrscan and grant camera access. Test gallery upload, scanning, CatDex, history, and companion interactions.

Personal-team builds are temporary; when signing expires, reconnect to Xcode and build/run again. An unsigned IPA is not directly installable through Safari, Files, or AirDrop.

## Install without connecting your iPhone to Xcode: TestFlight

The developer needs a paid Apple Developer Program membership and App Store Connect setup.

1. In Xcode, configure signing and the app's bundle ID/version/build number.
2. Choose a device build destination, then **Product > Archive**.
3. In Organizer, choose **Distribute App** and upload to App Store Connect using the appropriate distribution workflow.
4. After processing, configure the build in **App Store Connect > TestFlight**. Complete required export-compliance information. External testing may require Apple's beta review.
5. Invite testers through TestFlight. On the iPhone, install Apple's **TestFlight** app, accept the invitation, and tap **Install**.

## If you only have Windows

Windows can prepare/export the Unity iOS project when iOS Build Support is installed. Final compilation, signing, and archiving need macOS/Xcode or a configured macOS cloud build with the appropriate signing credentials. A Windows export alone does not create an installable iPhone app.

## Troubleshooting

- **Signing error:** choose your team, use a unique bundle ID, and follow Xcode's provisioning guidance.
- **Permission denied for an exported tool:** Windows exports can lose executable permissions. In Terminal inside the exported folder, run `chmod +x process_symbols.sh process_symbols_il2cpp.sh usymtool usymtoolarm64`; if Xcode names a different tool, grant execute permission to that exact tool too.
- **Device unavailable:** unlock the phone, accept trust, enable Developer Mode, and ensure your Xcode supports the phone's iOS version.
- **Camera denied:** enable Purrscan's camera access in iPhone Settings; gallery upload remains available.
- **App stopped opening after a few days:** development signing may have expired; rebuild through Xcode or use a valid TestFlight distribution.
- **Scanning differs from Editor:** capture the reference image/result and validate the ML pipeline on the actual phone before release.

## Official instructions

- Unity iOS setup: https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/iphone/getting-started/ios-environment-setup
- Apple build and run: https://developer.apple.com/documentation/xcode/building-and-running-an-app
- Apple Developer Mode: https://developer.apple.com/documentation/xcode/enabling-developer-mode-on-a-device
- Apple TestFlight: https://developer.apple.com/testflight/
