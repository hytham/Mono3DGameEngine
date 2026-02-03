# Platform Build Guide

Complete guide for building your Mono3D Game Engine projects for all major platforms.

## Supported Platforms

- ✅ **Desktop**: Windows, Linux
- ✅ **macOS**: Intel (x64), Apple Silicon (ARM64), Universal
- ✅ **Mobile**: Android, iOS
- ✅ **Embedded**: Raspberry Pi, BeagleBone, Jetson Nano

## Quick Start

### Load the Plugin

```csharp
using Mono3DGameEngine.Plugins.Common;

var pluginManager = new PluginManager();
pluginManager.LoadPlugin(new PlatformBuildPlugin());
pluginManager.Initialize(pluginContext);

var platformBuild = pluginManager.GetService<PlatformBuildPlugin>("PlatformBuild");
```

## Desktop Builds

### Windows

```csharp
// Build for Windows 64-bit
platformBuild.BuildDesktop("Release", "x64", DesktopOS.Windows);

// Output: build/desktop-windows-x64/
// - YourGame.exe
// - Launch.bat
// - All DLLs and dependencies
// - Content/ folder
```

**Distribution:**
```bash
# Creates YourGame-Windows.zip
platformBuild.PackageApplication(BuildPlatform.Desktop);
```

### Linux

```csharp
// Build for Linux 64-bit
platformBuild.BuildDesktop("Release", "x64", DesktopOS.Linux);

// Output: build/desktop-linux-x64/
// - YourGame (executable)
// - Launch.sh
// - All .so libraries
// - Content/ folder
```

**Installation on Linux:**
```bash
chmod +x Launch.sh
./Launch.sh
```

## macOS Builds

### Requirements
- macOS system with Xcode
- Code signing certificate (optional, for distribution)

### Build

```csharp
// Build Universal binary (runs on Intel & Apple Silicon)
platformBuild.BuildMac("Release", MacArchitecture.Universal);

// Build for specific architecture
platformBuild.BuildMac("Release", MacArchitecture.ARM64);  // Apple Silicon
platformBuild.BuildMac("Release", MacArchitecture.x64);    // Intel
```

**Output:**
```
build/macos-universal/
└── YourGame.app/
    └── Contents/
        ├── MacOS/
        │   └── YourGame (executable)
        ├── Resources/
        │   └── Content/
        └── Info.plist
```

### Distribution

```csharp
// Creates .dmg installer
platformBuild.PackageApplication(BuildPlatform.Mac);
```

The DMG file can be distributed via:
- Direct download
- Mac App Store (requires signing & notarization)

### Code Signing (macOS)

```bash
# List available certificates
security find-identity -v -p codesigning

# Sign manually
codesign --force --deep --sign "Developer ID Application: Your Name" YourGame.app

# Notarize for Gatekeeper
xcrun notarytool submit YourGame.dmg --apple-id your@email.com --team-id TEAMID
```

## Mobile Builds

### Android

#### Prerequisites
```bash
# Install Android SDK
export ANDROID_HOME=/path/to/android-sdk
export ANDROID_SDK_ROOT=$ANDROID_HOME

# Install required tools
sdkmanager "platforms;android-33" "build-tools;33.0.0"
```

#### Build

```csharp
// Build APK for ARM64 (most modern devices)
platformBuild.BuildAndroid("Release", AndroidArchitecture.ARM64);

// Build for specific architectures
platformBuild.BuildAndroid("Release", AndroidArchitecture.ARMv7);  // Older devices
platformBuild.BuildAndroid("Release", AndroidArchitecture.x86);    // Emulators
```

**Output:**
```
build/android-arm64/
├── app/
│   └── build/
│       └── outputs/
│           └── apk/
│               └── release/
│                   └── app-release.apk
```

#### Distribution

```csharp
// Create App Bundle for Google Play
platformBuild.PackageApplication(BuildPlatform.Android);
```

**Install APK:**
```bash
adb install app-release.apk
```

**Google Play Store:**
- Upload the .aab (App Bundle) file
- Smaller download size (Google optimizes per-device)

### iOS

#### Prerequisites
- macOS with Xcode
- Apple Developer account
- Provisioning profile

#### Build

```csharp
// Build for iOS
platformBuild.BuildiOS("Release");
```

**Output:**
```
build/ios/
├── YourGame.app
└── Info.plist
```

#### Distribution

```csharp
// Create IPA for App Store
platformBuild.PackageApplication(BuildPlatform.iOS);
```

**TestFlight/App Store:**
```bash
# Archive for submission
xcodebuild -exportArchive \
  -archivePath build/archive.xcarchive \
  -exportPath build/ipa \
  -exportOptionsPlist exportOptions.plist
```

## Embedded Systems

### Raspberry Pi

```csharp
// Build for Raspberry Pi 4/5 (64-bit)
platformBuild.BuildEmbedded("Release", EmbeddedPlatform.RaspberryPi64);

// Build for older Pi models (32-bit)
platformBuild.BuildEmbedded("Release", EmbeddedPlatform.RaspberryPi);
```

**Output:**
```
build/embedded-raspberrypi64/
├── YourGame (ARM executable)
├── start.sh
├── yourgame.service
├── Content/
└── README.md
```

#### Installation on Raspberry Pi

```bash
# Copy build folder to Pi
scp -r build/embedded-raspberrypi64 pi@raspberrypi.local:~/

# SSH into Pi
ssh pi@raspberrypi.local

# Run game
cd embedded-raspberrypi64
./start.sh
```

#### Auto-start on Boot

```bash
# Install as systemd service
sudo cp yourgame.service /etc/systemd/system/
sudo systemctl enable yourgame.service
sudo systemctl start yourgame.service

# Check status
sudo systemctl status yourgame.service
```

### Other Embedded Platforms

```csharp
// BeagleBone Black
platformBuild.BuildEmbedded("Release", EmbeddedPlatform.BeagleBone);

// NVIDIA Jetson Nano
platformBuild.BuildEmbedded("Release", EmbeddedPlatform.Jetson);
```

## Build All Platforms

```csharp
// Build for all platforms at once
platformBuild.BuildAllPlatforms("Release");

// Builds:
// - Windows desktop
// - Linux desktop
// - macOS (if on Mac)
// - Android
// - iOS (if on Mac)
// - Raspberry Pi
```

## Event-Based Building

```csharp
// Subscribe to build events
pluginContext.Subscribe((PluginEvent evt) =>
{
    if (evt.EventType == "BuildComplete")
    {
        var platform = evt.GetData<BuildPlatform>("Platform");
        var outputPath = evt.GetData<string>("OutputPath");
        Console.WriteLine($"{platform} build completed: {outputPath}");
    }
    else if (evt.EventType == "BuildFailed")
    {
        var error = evt.GetData<string>("Error");
        Console.WriteLine($"Build failed: {error}");
    }
});

// Trigger builds via events
pluginContext.BroadcastEvent(new PluginEvent("BuildPlatform", "game")
{
    ["Platform"] = BuildPlatform.Desktop,
    ["Configuration"] = "Release",
    ["Architecture"] = "x64"
});
```

## Configuration

```csharp
var config = platformBuild.GetConfiguration();

// Project name (auto-detected from folder)
config.ProjectName = "MyGame";

// Output directory
config.OutputPath = "builds";

// Create installer packages
config.CreateInstaller = true;

// Compress output
config.CompressOutput = true;

// Include debug symbols
config.IncludeDebugSymbols = false;
```

## Build Outputs

### Directory Structure

```
build/
├── desktop-windows-x64/
│   ├── YourGame.exe
│   ├── Launch.bat
│   └── Content/
├── desktop-linux-x64/
│   ├── YourGame
│   ├── Launch.sh
│   └── Content/
├── macos-universal/
│   ├── YourGame.app
│   └── YourGame.dmg
├── android-arm64/
│   └── app/build/outputs/apk/
├── ios/
│   └── YourGame.app
└── embedded-raspberrypi64/
    ├── YourGame
    ├── start.sh
    └── Content/
```

## Performance Optimization

### Release Builds

```csharp
// Always use Release for distribution
platformBuild.BuildDesktop("Release", "x64", DesktopOS.Windows);
```

### Single File Deployment

The plugin uses `PublishSingleFile=true` by default:
- All DLLs embedded in executable
- Faster startup
- Easier distribution

### Ahead-of-Time Compilation

```bash
# For faster startup (requires .NET 7+)
dotnet publish -c Release -r win-x64 /p:PublishAot=true
```

### Size Optimization

```bash
# Trim unused code
dotnet publish -c Release -r win-x64 /p:PublishTrimmed=true

# Enable compression
dotnet publish -c Release -r win-x64 /p:EnableCompressionInSingleFile=true
```

## Platform-Specific Features

### Windows
- DirectX graphics
- Xbox controller support
- Windows Store distribution

### macOS
- Metal graphics
- Retina display support
- Mac App Store distribution
- Gatekeeper compatibility

### Linux
- Vulkan/OpenGL support
- Steam distribution
- Flatpak/Snap packaging

### Android
- Touch input
- Accelerometer
- Google Play Services
- In-app purchases

### iOS
- Touch input
- ARKit support
- Game Center
- In-app purchases

### Embedded
- GPIO control
- Framebuffer mode
- Headless operation
- Low power consumption

## Troubleshooting

### Windows Build Issues

**Problem:** Missing DLL errors
```bash
# Include all dependencies
dotnet publish --self-contained true
```

**Problem:** Antivirus false positives
- Sign your executable with a code signing certificate

### macOS Build Issues

**Problem:** "App is damaged" error
```bash
# Remove quarantine flag
xattr -cr YourGame.app
```

**Problem:** Code signing failed
```bash
# Check certificates
security find-identity -v -p codesigning

# Sign manually
codesign --force --deep --sign "Developer ID" YourGame.app
```

### Android Build Issues

**Problem:** ANDROID_HOME not set
```bash
export ANDROID_HOME=~/Android/Sdk
export PATH=$PATH:$ANDROID_HOME/tools:$ANDROID_HOME/platform-tools
```

**Problem:** Gradle build fails
```bash
# Update Gradle
./gradlew wrapper --gradle-version 8.0
```

### iOS Build Issues

**Problem:** Xcode not found
```bash
# Install Xcode command line tools
xcode-select --install
```

**Problem:** Provisioning profile errors
- Download provisioning profile from Apple Developer
- Install in Xcode

### Embedded Build Issues

**Problem:** OpenGL not available
```bash
# Install Mesa drivers
sudo apt-get install libgl1-mesa-dev
```

**Problem:** Performance issues
- Reduce graphics quality
- Lower resolution
- Disable post-processing
- Use framebuffer mode

## Distribution Checklist

### Desktop
- [ ] Test on clean machine
- [ ] Include all dependencies
- [ ] Create installer (optional)
- [ ] Sign executable
- [ ] Test with antivirus
- [ ] Create README
- [ ] Prepare screenshots

### macOS
- [ ] Code sign application
- [ ] Notarize for Gatekeeper
- [ ] Create DMG
- [ ] Test on different macOS versions
- [ ] Prepare App Store metadata

### Android
- [ ] Sign APK/AAB
- [ ] Test on different devices
- [ ] Prepare Play Store listing
- [ ] Create privacy policy
- [ ] Add screenshots

### iOS
- [ ] Configure provisioning
- [ ] Build for App Store
- [ ] Test on devices
- [ ] Prepare App Store metadata
- [ ] Submit for review

### Embedded
- [ ] Test on target hardware
- [ ] Document GPIO requirements
- [ ] Create installation guide
- [ ] Test auto-start
- [ ] Verify performance

## Best Practices

1. **Version Control** - Tag releases
2. **Automated Builds** - Use CI/CD pipelines
3. **Testing** - Test on target platforms
4. **Documentation** - Include README files
5. **Signing** - Sign all executables
6. **Updates** - Plan update mechanism
7. **Analytics** - Track usage and crashes
8. **Licensing** - Include license files

## Examples

See complete build pipeline examples in [BUILD_EXAMPLES.md](BUILD_EXAMPLES.md)

## Resources

- [.NET Publishing Docs](https://docs.microsoft.com/dotnet/core/deploying/)
- [Android Developer Guide](https://developer.android.com/studio/build)
- [iOS Distribution Guide](https://developer.apple.com/distribution/)
- [Raspberry Pi Setup](https://www.raspberrypi.org/documentation/)
