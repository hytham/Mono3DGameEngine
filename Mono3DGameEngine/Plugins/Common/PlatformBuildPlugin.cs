using Mono3DGameEngine.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Multi-platform build system for Desktop, Mac, Mobile, and Embedded platforms.
    /// </summary>
    [Plugin("platform-build", "Platform Build System")]
    public class PlatformBuildPlugin : Plugin
    {
        private string projectPath;
        private string outputDirectory = "build";
        private List<string> buildLog;
        private BuildConfiguration config;
        private PluginContext pluginContext;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "platform-build",
                Name = "Platform Build System",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Build games for Desktop, Mac, Mobile, and Embedded platforms",
                MinEngineVersion = new Version(1, 0, 0),
                Priority = 100,
                Tags = { "Build", "Cross-Platform", "Desktop", "Mobile", "Mac", "Embedded" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Platform Build plugin loading...");
            
            pluginContext = context;
            buildLog = new List<string>();
            config = new BuildConfiguration();
            
            context.RegisterService("PlatformBuild", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("Platform Build initialized");
            
            context.Subscribe(OnBuildEvent);
            LoadConfiguration();
        }

        private void LoadConfiguration()
        {
            projectPath = Directory.GetCurrentDirectory();
            config.ProjectName = Path.GetFileName(projectPath);
            config.OutputPath = Path.Combine(projectPath, outputDirectory);
        }

        private void OnBuildEvent(PluginEvent evt)
        {
            var platform = evt.GetData<BuildPlatform>("Platform");
            var configuration = evt.GetData<string>("Configuration") ?? "Release";
            var architecture = evt.GetData<string>("Architecture") ?? "x64";

            switch (evt.EventType)
            {
                case "BuildPlatform":
                    BuildForPlatform(platform, configuration, architecture);
                    break;
                    
                case "BuildAll":
                    BuildAllPlatforms(configuration);
                    break;
                    
                case "PackageApp":
                    PackageApplication(platform);
                    break;
                    
                case "CleanBuilds":
                    CleanAllBuilds();
                    break;
            }
        }

        // ==================== DESKTOP BUILD (Windows/Linux) ====================
        
        public bool BuildDesktop(string configuration = "Release", string architecture = "x64", DesktopOS os = DesktopOS.Windows)
        {
            buildLog.Clear();
            Log($"Building for Desktop {os} ({architecture})...");
            
            try
            {
                string runtime = GetDesktopRuntime(os, architecture);
                string outputPath = Path.Combine(config.OutputPath, $"desktop-{os.ToString().ToLower()}-{architecture}");
                
                // Step 1: Restore packages
                if (!RestorePackages())
                    return false;
                
                // Step 2: Build project
                if (!BuildProject(configuration, runtime, outputPath))
                    return false;
                
                // Step 3: Copy native libraries
                if (!CopyNativeLibraries(outputPath, os))
                    return false;
                
                // Step 4: Copy assets
                if (!CopyAssets(outputPath))
                    return false;
                
                // Step 5: Create launcher scripts
                if (!CreateDesktopLauncher(outputPath, os))
                    return false;
                
                Log($"Desktop build completed: {outputPath}");
                BroadcastBuildComplete(BuildPlatform.Desktop, true);
                return true;
            }
            catch (Exception ex)
            {
                Log($"Desktop build failed: {ex.Message}");
                BroadcastBuildComplete(BuildPlatform.Desktop, false, ex.Message);
                return false;
            }
        }

        private string GetDesktopRuntime(DesktopOS os, string architecture)
        {
            return os switch
            {
                DesktopOS.Windows => architecture == "x64" ? "win-x64" : "win-x86",
                DesktopOS.Linux => architecture == "x64" ? "linux-x64" : "linux-arm64",
                _ => "win-x64"
            };
        }

        private bool CreateDesktopLauncher(string outputPath, DesktopOS os)
        {
            Log("Creating launcher script...");
            
            if (os == DesktopOS.Windows)
            {
                // Create .bat launcher for Windows
                var batContent = $@"@echo off
cd /d ""%~dp0""
start """" ""{config.ProjectName}.exe""
";
                File.WriteAllText(Path.Combine(outputPath, "Launch.bat"), batContent);
            }
            else
            {
                // Create .sh launcher for Linux
                var shContent = $@"#!/bin/bash
cd ""$(dirname ""$0"")""
./{config.ProjectName}
";
                var launcherPath = Path.Combine(outputPath, "Launch.sh");
                File.WriteAllText(launcherPath, shContent);
                
                // Make executable
                RunCommand("chmod", $"+x \"{launcherPath}\"");
            }
            
            return true;
        }

        // ==================== MAC BUILD ====================
        
        public bool BuildMac(string configuration = "Release", MacArchitecture arch = MacArchitecture.Universal)
        {
            buildLog.Clear();
            Log($"Building for macOS ({arch})...");
            
            try
            {
                string runtime = arch == MacArchitecture.ARM64 ? "osx-arm64" : 
                                arch == MacArchitecture.x64 ? "osx-x64" : "osx-arm64";
                
                string outputPath = Path.Combine(config.OutputPath, $"macos-{arch.ToString().ToLower()}");
                
                // Step 1: Build project
                if (!BuildProject(configuration, runtime, outputPath))
                    return false;
                
                // Step 2: Create .app bundle
                if (!CreateMacAppBundle(outputPath, arch))
                    return false;
                
                // Step 3: Copy assets
                string appPath = Path.Combine(outputPath, $"{config.ProjectName}.app");
                if (!CopyAssets(Path.Combine(appPath, "Contents", "Resources")))
                    return false;
                
                // Step 4: Code signing (if certificates available)
                SignMacApplication(appPath);
                
                // Step 5: Create DMG installer (optional)
                CreateDMGInstaller(outputPath);
                
                Log($"macOS build completed: {appPath}");
                BroadcastBuildComplete(BuildPlatform.Mac, true);
                return true;
            }
            catch (Exception ex)
            {
                Log($"macOS build failed: {ex.Message}");
                BroadcastBuildComplete(BuildPlatform.Mac, false, ex.Message);
                return false;
            }
        }

        private bool CreateMacAppBundle(string outputPath, MacArchitecture arch)
        {
            Log("Creating .app bundle...");
            
            string appPath = Path.Combine(outputPath, $"{config.ProjectName}.app");
            string contentsPath = Path.Combine(appPath, "Contents");
            string macosPath = Path.Combine(contentsPath, "MacOS");
            string resourcesPath = Path.Combine(contentsPath, "Resources");
            
            // Create bundle structure
            Directory.CreateDirectory(macosPath);
            Directory.CreateDirectory(resourcesPath);
            
            // Move executable to MacOS folder
            var exePath = Path.Combine(outputPath, config.ProjectName);
            if (File.Exists(exePath))
            {
                File.Move(exePath, Path.Combine(macosPath, config.ProjectName));
            }
            
            // Move libraries to MacOS folder
            foreach (var dll in Directory.GetFiles(outputPath, "*.dll"))
            {
                File.Move(dll, Path.Combine(macosPath, Path.GetFileName(dll)));
            }
            
            // Create Info.plist
            var infoPlist = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE plist PUBLIC ""-//Apple//DTD PLIST 1.0//EN"" ""http://www.apple.com/DTDs/PropertyList-1.0.dtd"">
<plist version=""1.0"">
<dict>
    <key>CFBundleExecutable</key>
    <string>{config.ProjectName}</string>
    <key>CFBundleIdentifier</key>
    <string>com.{config.ProjectName.ToLower()}.game</string>
    <key>CFBundleName</key>
    <string>{config.ProjectName}</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>1.0</string>
    <key>CFBundleVersion</key>
    <string>1</string>
    <key>LSMinimumSystemVersion</key>
    <string>10.15</string>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>";
            
            File.WriteAllText(Path.Combine(contentsPath, "Info.plist"), infoPlist);
            
            // Make executable
            RunCommand("chmod", $"+x \"{Path.Combine(macosPath, config.ProjectName)}\"");
            
            return true;
        }

        private void SignMacApplication(string appPath)
        {
            try
            {
                Log("Attempting to sign macOS application...");
                
                // Check if developer certificate is available
                var result = RunCommand("security", "find-identity -v -p codesigning");
                
                if (!string.IsNullOrEmpty(result) && result.Contains("Developer ID Application"))
                {
                    RunCommand("codesign", $"--force --deep --sign \"Developer ID Application\" \"{appPath}\"");
                    Log("Application signed successfully");
                }
                else
                {
                    Log("No code signing certificate found. App will run but may show security warnings.");
                }
            }
            catch (Exception ex)
            {
                Log($"Code signing skipped: {ex.Message}");
            }
        }

        private void CreateDMGInstaller(string outputPath)
        {
            try
            {
                Log("Creating DMG installer...");
                
                string dmgPath = Path.Combine(outputPath, $"{config.ProjectName}.dmg");
                string appPath = Path.Combine(outputPath, $"{config.ProjectName}.app");
                
                RunCommand("hdiutil", $"create -volname \"{config.ProjectName}\" -srcfolder \"{appPath}\" -ov -format UDZO \"{dmgPath}\"");
                
                Log($"DMG created: {dmgPath}");
            }
            catch (Exception ex)
            {
                Log($"DMG creation skipped: {ex.Message}");
            }
        }

        // ==================== MOBILE BUILD (Android/iOS) ====================
        
        public bool BuildAndroid(string configuration = "Release", AndroidArchitecture arch = AndroidArchitecture.ARM64)
        {
            buildLog.Clear();
            Log($"Building for Android ({arch})...");
            
            try
            {
                string outputPath = Path.Combine(config.OutputPath, $"android-{arch.ToString().ToLower()}");
                
                // Step 1: Check Android SDK
                if (!CheckAndroidSDK())
                    return false;
                
                // Step 2: Create Android project structure
                if (!CreateAndroidProject(outputPath))
                    return false;
                
                // Step 3: Copy game code and compile
                if (!BuildAndroidProject(outputPath, configuration, arch))
                    return false;
                
                // Step 4: Package APK/AAB
                if (!PackageAndroidApp(outputPath))
                    return false;
                
                Log($"Android build completed: {outputPath}");
                BroadcastBuildComplete(BuildPlatform.Android, true);
                return true;
            }
            catch (Exception ex)
            {
                Log($"Android build failed: {ex.Message}");
                BroadcastBuildComplete(BuildPlatform.Android, false, ex.Message);
                return false;
            }
        }

        private bool CheckAndroidSDK()
        {
            var androidHome = Environment.GetEnvironmentVariable("ANDROID_HOME") ?? 
                             Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT");
            
            if (string.IsNullOrEmpty(androidHome))
            {
                Log("ERROR: ANDROID_HOME or ANDROID_SDK_ROOT not set");
                Log("Please install Android SDK and set environment variable");
                return false;
            }
            
            Log($"Android SDK found at: {androidHome}");
            return true;
        }

        private bool CreateAndroidProject(string outputPath)
        {
            Log("Creating Android project structure...");
            
            Directory.CreateDirectory(outputPath);
            Directory.CreateDirectory(Path.Combine(outputPath, "app", "src", "main", "java"));
            Directory.CreateDirectory(Path.Combine(outputPath, "app", "src", "main", "res"));
            Directory.CreateDirectory(Path.Combine(outputPath, "app", "src", "main", "assets"));
            
            // Create AndroidManifest.xml
            var manifestContent = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<manifest xmlns:android=""http://schemas.android.com/apk/res/android""
    package=""com.{config.ProjectName.ToLower()}.game"">
    
    <uses-permission android:name=""android.permission.INTERNET"" />
    <uses-feature android:glEsVersion=""0x00020000"" android:required=""true"" />
    
    <application
        android:label=""{config.ProjectName}""
        android:icon=""@mipmap/ic_launcher"">
        <activity
            android:name="".MainActivity""
            android:screenOrientation=""landscape""
            android:configChanges=""orientation|screenSize"">
            <intent-filter>
                <action android:name=""android.intent.action.MAIN"" />
                <category android:name=""android.intent.category.LAUNCHER"" />
            </intent-filter>
        </activity>
    </application>
</manifest>";
            
            File.WriteAllText(Path.Combine(outputPath, "app", "src", "main", "AndroidManifest.xml"), manifestContent);
            
            // Create build.gradle
            var buildGradleContent = @"plugins {
    id 'com.android.application'
}

android {
    compileSdk 33
    
    defaultConfig {
        applicationId ""com." + config.ProjectName.ToLower() + @".game""
        minSdk 21
        targetSdk 33
        versionCode 1
        versionName ""1.0""
    }
    
    buildTypes {
        release {
            minifyEnabled false
        }
    }
}

dependencies {
    implementation 'androidx.appcompat:appcompat:1.6.1'
}";
            
            File.WriteAllText(Path.Combine(outputPath, "app", "build.gradle"), buildGradleContent);
            
            return true;
        }

        private bool BuildAndroidProject(string outputPath, string configuration, AndroidArchitecture arch)
        {
            Log("Building Android project...");
            
            // Build using Gradle
            string gradleCommand = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "gradlew.bat" : "./gradlew";
            string buildType = configuration.ToLower() == "release" ? "assembleRelease" : "assembleDebug";
            
            RunCommand(gradleCommand, buildType, outputPath);
            
            return true;
        }

        private bool PackageAndroidApp(string outputPath)
        {
            Log("Packaging Android APK...");
            
            // APK will be in app/build/outputs/apk/
            var apkPath = Path.Combine(outputPath, "app", "build", "outputs", "apk");
            
            if (Directory.Exists(apkPath))
            {
                Log($"APK created in: {apkPath}");
                return true;
            }
            
            return false;
        }

        public bool BuildiOS(string configuration = "Release")
        {
            buildLog.Clear();
            Log("Building for iOS...");
            
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                Log("ERROR: iOS builds require macOS with Xcode");
                return false;
            }
            
            try
            {
                string outputPath = Path.Combine(config.OutputPath, "ios");
                
                // Step 1: Check Xcode
                if (!CheckXcode())
                    return false;
                
                // Step 2: Create iOS project
                if (!CreateiOSProject(outputPath))
                    return false;
                
                // Step 3: Build with xcodebuild
                if (!BuildiOSProject(outputPath, configuration))
                    return false;
                
                Log($"iOS build completed: {outputPath}");
                BroadcastBuildComplete(BuildPlatform.iOS, true);
                return true;
            }
            catch (Exception ex)
            {
                Log($"iOS build failed: {ex.Message}");
                BroadcastBuildComplete(BuildPlatform.iOS, false, ex.Message);
                return false;
            }
        }

        private bool CheckXcode()
        {
            try
            {
                var result = RunCommand("xcode-select", "-p");
                if (string.IsNullOrEmpty(result))
                {
                    Log("ERROR: Xcode not found. Please install Xcode from App Store");
                    return false;
                }
                
                Log($"Xcode found at: {result}");
                return true;
            }
            catch
            {
                Log("ERROR: Xcode not installed");
                return false;
            }
        }

        private bool CreateiOSProject(string outputPath)
        {
            Log("Creating iOS project...");
            
            Directory.CreateDirectory(outputPath);
            
            // Create Info.plist
            var infoPlist = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE plist PUBLIC ""-//Apple//DTD PLIST 1.0//EN"" ""http://www.apple.com/DTDs/PropertyList-1.0.dtd"">
<plist version=""1.0"">
<dict>
    <key>CFBundleExecutable</key>
    <string>{config.ProjectName}</string>
    <key>CFBundleIdentifier</key>
    <string>com.{config.ProjectName.ToLower()}.game</string>
    <key>CFBundleName</key>
    <string>{config.ProjectName}</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>MinimumOSVersion</key>
    <string>13.0</string>
    <key>UIRequiredDeviceCapabilities</key>
    <array>
        <string>arm64</string>
        <string>metal</string>
    </array>
</dict>
</plist>";
            
            File.WriteAllText(Path.Combine(outputPath, "Info.plist"), infoPlist);
            
            return true;
        }

        private bool BuildiOSProject(string outputPath, string configuration)
        {
            Log("Building iOS project with xcodebuild...");
            
            // This is a simplified version - real iOS builds need proper Xcode project
            RunCommand("xcodebuild", $"-configuration {configuration} -sdk iphoneos");
            
            return true;
        }

        // ==================== EMBEDDED BUILD (Raspberry Pi, etc.) ====================
        
        public bool BuildEmbedded(string configuration = "Release", EmbeddedPlatform platform = EmbeddedPlatform.RaspberryPi)
        {
            buildLog.Clear();
            Log($"Building for {platform}...");
            
            try
            {
                string runtime = GetEmbeddedRuntime(platform);
                string outputPath = Path.Combine(config.OutputPath, $"embedded-{platform.ToString().ToLower()}");
                
                // Step 1: Build for ARM
                if (!BuildProject(configuration, runtime, outputPath))
                    return false;
                
                // Step 2: Copy assets
                if (!CopyAssets(outputPath))
                    return false;
                
                // Step 3: Create startup script
                if (!CreateEmbeddedStartupScript(outputPath, platform))
                    return false;
                
                // Step 4: Create deployment package
                if (!CreateEmbeddedPackage(outputPath, platform))
                    return false;
                
                Log($"Embedded build completed: {outputPath}");
                BroadcastBuildComplete(BuildPlatform.Embedded, true);
                return true;
            }
            catch (Exception ex)
            {
                Log($"Embedded build failed: {ex.Message}");
                BroadcastBuildComplete(BuildPlatform.Embedded, false, ex.Message);
                return false;
            }
        }

        private string GetEmbeddedRuntime(EmbeddedPlatform platform)
        {
            return platform switch
            {
                EmbeddedPlatform.RaspberryPi => "linux-arm",
                EmbeddedPlatform.RaspberryPi64 => "linux-arm64",
                EmbeddedPlatform.BeagleBone => "linux-arm",
                EmbeddedPlatform.Jetson => "linux-arm64",
                _ => "linux-arm64"
            };
        }

        private bool CreateEmbeddedStartupScript(string outputPath, EmbeddedPlatform platform)
        {
            Log("Creating startup script for embedded system...");
            
            var scriptContent = $@"#!/bin/bash

# Startup script for {config.ProjectName} on {platform}

# Set environment
export DISPLAY=:0
export SDL_VIDEODRIVER=x11

# Check for framebuffer mode
if [ ! -z ""$FRAMEBUFFER"" ]; then
    export SDL_VIDEODRIVER=fbcon
    export SDL_FBDEV=/dev/fb0
fi

# Set library path
export LD_LIBRARY_PATH=$PWD:$LD_LIBRARY_PATH

# Run game
./{config.ProjectName}
";
            
            var scriptPath = Path.Combine(outputPath, "start.sh");
            File.WriteAllText(scriptPath, scriptContent);
            RunCommand("chmod", $"+x \"{scriptPath}\"");
            
            // Create systemd service file
            var serviceContent = $@"[Unit]
Description={config.ProjectName} Game
After=graphical.target

[Service]
Type=simple
User=pi
WorkingDirectory={outputPath}
ExecStart={outputPath}/start.sh
Restart=always

[Install]
WantedBy=graphical.target
";
            
            File.WriteAllText(Path.Combine(outputPath, $"{config.ProjectName.ToLower()}.service"), serviceContent);
            
            return true;
        }

        private bool CreateEmbeddedPackage(string outputPath, EmbeddedPlatform platform)
        {
            Log("Creating deployment package...");
            
            var readmeContent = $@"# {config.ProjectName} - {platform} Build

## Installation

1. Copy this directory to your {platform} device
2. Make the script executable:
   chmod +x start.sh

3. Run the game:
   ./start.sh

## Auto-start on boot (optional)

1. Copy service file:
   sudo cp {config.ProjectName.ToLower()}.service /etc/systemd/system/

2. Enable service:
   sudo systemctl enable {config.ProjectName.ToLower()}.service
   sudo systemctl start {config.ProjectName.ToLower()}.service

## Requirements

- {platform} with OpenGL ES 2.0 or higher
- SDL2 libraries
- At least 512MB RAM

## Troubleshooting

Check logs:
  sudo journalctl -u {config.ProjectName.ToLower()}.service

Test manually:
  DISPLAY=:0 ./{config.ProjectName}
";
            
            File.WriteAllText(Path.Combine(outputPath, "README.md"), readmeContent);
            
            return true;
        }

        // ==================== COMMON BUILD METHODS ====================
        
        private bool RestorePackages()
        {
            Log("Restoring NuGet packages...");
            return RunDotNetCommand("restore") == 0;
        }

        private bool BuildProject(string configuration, string runtime, string outputPath)
        {
            Log($"Building project for {runtime}...");
            
            var args = $"publish -c {configuration} -r {runtime} -o \"{outputPath}\" --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true";
            
            return RunDotNetCommand(args) == 0;
        }

        private bool CopyNativeLibraries(string outputPath, DesktopOS os)
        {
            Log("Copying native libraries...");
            
            // Copy MonoGame native libraries
            var runtimesPath = Path.Combine(projectPath, "runtimes");
            if (Directory.Exists(runtimesPath))
            {
                var targetRuntime = os == DesktopOS.Windows ? "win-x64" : "linux-x64";
                var nativePath = Path.Combine(runtimesPath, targetRuntime, "native");
                
                if (Directory.Exists(nativePath))
                {
                    foreach (var file in Directory.GetFiles(nativePath))
                    {
                        File.Copy(file, Path.Combine(outputPath, Path.GetFileName(file)), true);
                    }
                }
            }
            
            return true;
        }

        private bool CopyAssets(string outputPath)
        {
            Log("Copying game assets...");
            
            var contentPath = Path.Combine(projectPath, "Content");
            var assetsPath = Path.Combine(outputPath, "Content");
            
            if (Directory.Exists(contentPath))
            {
                CopyDirectory(contentPath, assetsPath);
            }
            
            return true;
        }

        private void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            
            foreach (var dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            {
                Directory.CreateDirectory(dir.Replace(source, destination));
            }
            
            foreach (var file in Directory.GetFiles(source, "*.*", SearchOption.AllDirectories))
            {
                File.Copy(file, file.Replace(source, destination), true);
            }
        }

        // ==================== PACKAGING & DISTRIBUTION ====================
        
        public bool PackageApplication(BuildPlatform platform)
        {
            Log($"Packaging application for {platform}...");
            
            switch (platform)
            {
                case BuildPlatform.Desktop:
                    return CreateDesktopInstaller();
                case BuildPlatform.Mac:
                    return CreateMacInstaller();
                case BuildPlatform.Android:
                    return CreateAndroidBundle();
                case BuildPlatform.iOS:
                    return CreateiOSIPA();
                default:
                    Log($"Packaging not implemented for {platform}");
                    return false;
            }
        }

        private bool CreateDesktopInstaller()
        {
            Log("Creating desktop installer...");
            
            // Create ZIP package
            var outputPath = Path.Combine(config.OutputPath, "desktop-win-x64");
            var zipPath = Path.Combine(config.OutputPath, $"{config.ProjectName}-Windows.zip");
            
            if (Directory.Exists(outputPath))
            {
                System.IO.Compression.ZipFile.CreateFromDirectory(outputPath, zipPath, 
                    System.IO.Compression.CompressionLevel.Optimal, false);
                
                Log($"Package created: {zipPath}");
                return true;
            }
            
            return false;
        }

        private bool CreateMacInstaller()
        {
            // DMG already created in BuildMac
            return true;
        }

        private bool CreateAndroidBundle()
        {
            Log("Creating Android App Bundle...");
            
            // Build AAB for Play Store
            var outputPath = Path.Combine(config.OutputPath, "android-arm64");
            RunCommand("./gradlew", "bundleRelease", outputPath);
            
            return true;
        }

        private bool CreateiOSIPA()
        {
            Log("Creating iOS IPA package...");
            
            // Package for App Store
            RunCommand("xcodebuild", "-exportArchive -archivePath build/archive.xcarchive -exportPath build/ipa -exportOptionsPlist exportOptions.plist");
            
            return true;
        }

        // ==================== BUILD ALL PLATFORMS ====================
        
        public void BuildAllPlatforms(string configuration = "Release")
        {
            Log("Building for all platforms...");
            
            BuildDesktop(configuration, "x64", DesktopOS.Windows);
            BuildDesktop(configuration, "x64", DesktopOS.Linux);
            
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                BuildMac(configuration, MacArchitecture.Universal);
                BuildiOS(configuration);
            }
            
            BuildAndroid(configuration, AndroidArchitecture.ARM64);
            BuildEmbedded(configuration, EmbeddedPlatform.RaspberryPi64);
            
            Log("All platform builds completed!");
        }

        public bool BuildForPlatform(BuildPlatform platform, string configuration = "Release", string architecture = "x64")
        {
            return platform switch
            {
                BuildPlatform.Desktop => BuildDesktop(configuration, architecture, DesktopOS.Windows),
                BuildPlatform.Mac => BuildMac(configuration, MacArchitecture.Universal),
                BuildPlatform.Android => BuildAndroid(configuration, AndroidArchitecture.ARM64),
                BuildPlatform.iOS => BuildiOS(configuration),
                BuildPlatform.Embedded => BuildEmbedded(configuration, EmbeddedPlatform.RaspberryPi64),
                _ => false
            };
        }

        // ==================== UTILITY METHODS ====================
        
        private int RunDotNetCommand(string args)
        {
            return RunCommandWithExitCode("dotnet", args, projectPath);
        }

        private string RunCommand(string command, string args, string workingDir = null)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = command,
                    Arguments = args,
                    WorkingDirectory = workingDir ?? projectPath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                
                var process = Process.Start(startInfo);
                var output = process.StandardOutput.ReadToEnd();
                var error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                
                if (!string.IsNullOrEmpty(output))
                    Log(output);
                if (!string.IsNullOrEmpty(error) && process.ExitCode != 0)
                    Log($"Error: {error}");
                
                return output;
            }
            catch (Exception ex)
            {
                Log($"Command failed: {ex.Message}");
                return string.Empty;
            }
        }

        private int RunCommandWithExitCode(string command, string args, string workingDir = null)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = command,
                    Arguments = args,
                    WorkingDirectory = workingDir ?? projectPath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                
                var process = Process.Start(startInfo);
                var output = process.StandardOutput.ReadToEnd();
                var error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                
                if (!string.IsNullOrEmpty(output))
                    Log(output);
                if (!string.IsNullOrEmpty(error))
                    Log(error);
                
                return process.ExitCode;
            }
            catch (Exception ex)
            {
                Log($"Command failed: {ex.Message}");
                return -1;
            }
        }

        private void CleanAllBuilds()
        {
            Log("Cleaning all build directories...");
            
            if (Directory.Exists(config.OutputPath))
            {
                Directory.Delete(config.OutputPath, true);
                Log("Build directories cleaned");
            }
        }

        private void Log(string message)
        {
            buildLog.Add($"[PlatformBuild] {message}");
            Console.WriteLine(message);
        }

        private void BroadcastBuildComplete(BuildPlatform platform, bool success, string error = null)
        {
            var evt = new PluginEvent(success ? "BuildComplete" : "BuildFailed", Metadata.Id);
            evt.SetData("Platform", platform);
            evt.SetData("Success", success);
            evt.SetData("OutputPath", config.OutputPath);
            if (error != null)
                evt.SetData("Error", error);
            
            pluginContext.BroadcastEvent(evt);
        }

        public List<string> GetBuildLog() => new List<string>(buildLog);
        public BuildConfiguration GetConfiguration() => config;

        public override void OnUnload(PluginContext context)
        {
            context.UnregisterService("PlatformBuild");
            context.LogInfo("Platform Build plugin unloaded");
        }
    }

    // ==================== ENUMS & CONFIGURATION ====================
    
    public enum BuildPlatform
    {
        Desktop,
        Mac,
        Android,
        iOS,
        Embedded,
        Web
    }

    public enum DesktopOS
    {
        Windows,
        Linux
    }

    public enum MacArchitecture
    {
        x64,
        ARM64,
        Universal
    }

    public enum AndroidArchitecture
    {
        ARMv7,
        ARM64,
        x86,
        x64
    }

    public enum EmbeddedPlatform
    {
        RaspberryPi,
        RaspberryPi64,
        BeagleBone,
        Jetson
    }

    public class BuildConfiguration
    {
        public string ProjectName { get; set; }
        public string OutputPath { get; set; }
        public bool CreateInstaller { get; set; } = true;
        public bool CompressOutput { get; set; } = true;
        public bool IncludeDebugSymbols { get; set; } = false;
    }
}
