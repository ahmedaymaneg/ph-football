# PH FOOTBALL build notes

Godot 4.7.2 .NET, C# only, GL Compatibility, landscape 1280x720.
Sources: src/ (Data, Engine, Rig, Stadium, MatchView, Hud, Audio, Main), Main.tscn, project.godot, PHFootball.csproj, export_presets.cfg, assets/Cairo.ttf.
The workspace box /tmp is per-container and resets between calls; /workspace persists but is a slow s3 mount (~1.7 MB/s). Keep toolchain in /tmp.

## Desktop build + screenshots (works)
1. Install toolchain in /tmp: dotnet 9 SDK (builds.dotnet.microsoft.com/dotnet/Sdk/9.0.321/dotnet-sdk-9.0.321-linux-x64.tar.gz), Godot 4.7.2 mono linux x86_64 zip, JDK 17 (adoptium), Android cmdline-tools + platforms;android-34 + build-tools;34.0.0, Godot mono export templates tpz to ~/.local/share/godot/export_templates/4.7.2.stable.mono, `dotnet workload install android --skip-sign-check`, debug keystore at /tmp/debug.keystore (android/androiddebugkey/android), editor settings at ~/.config/godot/editor_settings-4.7.tres.
2. cp -r /workspace/ph /tmp/ph ; cd /tmp/ph ; DOTNET_ROOT=/tmp/tc/dotnet PATH=/tmp/tc/dotnet:$PATH dotnet build
3. G=/tmp/tc/godot/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64
   xvfb-run -a $G --headless --path /tmp/ph --import
   xvfb-run -a -s "-screen 0 1280x720x24" $G --path /tmp/ph --resolution 1280x720 -- --shot=match --sim=40 --out=/tmp/match.png
   Shot targets: title, menu, select, match, fulltime. Copy PNG to /downloads/shots and inspect with tools read.

## Android export (BLOCKED)
unzip ~/.local/share/godot/export_templates/4.7.2.stable.mono/android_source.zip into /tmp/ph/android, then move its contents into /tmp/ph/android/build/ and add android/.gdignore.
Export: $G --headless --path /tmp/ph --export-debug "Android" /tmp/ph/build/PH-FOOTBALL.apk with JAVA_HOME=/tmp/jdk ANDROID_HOME=/tmp/sdk.
Fails: "Trying to build from a gradle built template, but no version info for it exists."
Godot wants res://android/build/.build_version matching an internal version string; tried 4.7.2.stable, 4.7.2.stable.mono, 4.7.2.stable.mono.official, 4.7.2.
--install-android-build-template did not install it (headless and xvfb editor).
Next: get the exact expected string from Godot source (editor/export/editor_export_platform_android.cpp), or install the template via the editor GUI under xvfb.

## Delivery
APK ~35-40 MB > 20 MB attachment cap. Publish a public direct-download URL and report it to main.

## Progress on the export blocker (28 Dec, run 1)
Fixed, in order:
1. "no version info" -> Godot needs BOTH res://android/build/.build_version and res://android/.build_version containing 4.7.2.stable.mono.
2. "no solution file" -> the project needs PHFootball.sln (`dotnet new sln -n PHFootball && dotnet sln add PHFootball.csproj`); it is now in the repo.
3. compileSdk 36 -> the template needs platforms;android-36 and build-tools;36.0.0 installed in the SDK.
Now the export reaches the Gradle step and dies with "Gradle build daemon disappeared unexpectedly". dmesg shows the kernel OOM killer killing the gradle JVM (RSS ~925 MB) in this 2 GB / 1 CPU container.
Tried: ~/.gradle/gradle.properties with -Xmx640m -XX:MaxMetaspaceSize=256m -XX:+UseSerialGC, org.gradle.daemon=false, org.gradle.workers.max=1, kotlin.compiler.execution.strategy=in-process, android.suppressUnsupportedCompileSdk=36. Still OOM.
Next ideas: -Xmx384m, drop the Kotlin plugin if unused, run gradle assembleDebug by hand outside Godot with --no-daemon, or build the APK on a machine/CI with more RAM.
