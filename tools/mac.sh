#!/bin/bash
# Builds and checks the game on a Mac, for Mac, iPhone and Android. Everything it downloads goes into .tools and is pinned to one checksum.
#   tools/mac.sh setup    gets the engine and the art. Needs the .NET 10 SDK: https://dotnet.microsoft.com/download
#   tools/mac.sh test     compiles the code and runs every automatic check
#   tools/mac.sh mac      builds build/mac/Verdanthold.app
#   tools/mac.sh ios      builds the Xcode project build/ios/Verdanthold.xcodeproj. Needs Xcode. Choose your own team in Xcode to sign it
#   tools/mac.sh android  builds build/android/Verdanthold.apk. Needs Java 17 in JAVA_HOME, and the Android SDK in ANDROID_HOME
#                         with platforms;android-36, build-tools;36.1.0, ndk;29.0.14206865 and cmake;3.22.1. Signed for testing unless
#                         GODOT_ANDROID_KEYSTORE_RELEASE_PATH, _USER and _PASSWORD name a key of your own
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd); cd "$root"
tools=$root/.tools; dl=$tools/dl; godot=$tools/godot/Godot_mono.app/Contents/MacOS/Godot
export NUGET_PACKAGES=$tools/nuget DOTNET_CLI_TELEMETRY_OPTOUT=1
version=4.8-stable; engine=https://github.com/godotengine/godot/releases/download/$version
fail() { echo "$*" >&2; exit 1; }
sum() { [ -f "$1" ] && [ "$(shasum -a $((${#2} * 4)) "$1" | cut -d' ' -f1)" = "$2" ]; }
get() { # url checksum name
    sum "$dl/$3" "$2" && return
    echo "Downloading $3"; rm -f "$dl/$3"
    curl --fail --location --silent --show-error --proto '=https' --proto-redir '=https' --retry 6 --output "$dl/$3" "$1"
    sum "$dl/$3" "$2" || { rm -f "$dl/$3"; fail "$3 does not have the expected checksum"; }
}
setup() {
    mkdir -p "$dl" "$tools/godot" build; touch build/.gdignore
    dotnet --list-sdks | grep -q '^10\.' || fail 'Install the .NET 10 SDK first: https://dotnet.microsoft.com/download'
    if [ ! -x "$godot" ] || [ "$(cat "$tools/godot/version" 2>/dev/null)" != $version ]; then
        case $(uname -m) in
            arm64) n=arm64 s=bc0f45b37ae5ba971d2d679f6094801ed7dce044e8fe83d09079fc2d4ab5b0263a22b642e5a55c57ba5922b18028d0e52f60c13b9355bbcd8de11cf65961ef11 ;;
            *) n=x86_64 s=8ccd66d914261b497b1c8d763cac8e622ff9acf8731c470d6160e2c56c8b960449df8b710374200084f2cfd4424c1f63d87183e7919709c2a4df825a7e48c496 ;;
        esac
        get "$engine/Godot_v4.8-stable_mono_macos.$n.zip" $s "godot-$n.zip"; rm -rf "$tools/godot/Godot_mono.app"; ditto -xk "$dl/godot-$n.zip" "$tools/godot"; echo $version > "$tools/godot/version"
    fi
    touch "$tools/godot/_sc_" # keeps the engine's own files in this folder
    # NuGet.config names the folder that the Windows engine has
    mkdir -p "$tools/godot/Godot_v4.8-stable_mono_win64"; ln -sfn "$tools/godot/Godot_mono.app/Contents/Resources/GodotSharp" "$tools/godot/Godot_v4.8-stable_mono_win64/GodotSharp"
    local to=$tools/godot/editor_data/export_templates/4.8.stable.mono
    if [ ! -f "$to/version.txt" ]; then
        get "$engine/Godot_v4.8-stable_mono_export_templates.tpz" 50110c0834c8a5bd183aba85842d6836798084f22f25874d8289f2a4605e2192b732aba35d9298deb46314765f36f8461526fa655f0660fc58495535b130992c templates.tpz
        mkdir -p "$to"; unzip -qoj "$dl/templates.tpz" 'templates/macos.zip' 'templates/ios.zip' 'templates/android*' 'templates/icudt*' 'templates/version.txt' -d "$to"
    fi
    local art; art=$(tr -d '\r\n ' < tools/art.sha256); get "https://github.com/Shmehade321/verdanthold/releases/download/art-${art:0:8}/Art.pck" "$art" Art.pck
    ln -sf "$dl/Art.pck" "$(dirname "$godot")/Art.pck"
}
code() {
    [ -x "$godot" ] || fail 'Run tools/mac.sh setup first.'
    dotnet build Verdanthold.csproj -v q --nologo
    [ -d .godot/imported ] || "$godot" --path . --headless --import > "$tools/import.log" 2>&1 || true
    [ -d .godot/imported ] || { tail -20 "$tools/import.log"; fail 'The assets could not be prepared.'; }
}
checks() {
    code; mkdir -p build/checks; local parts p i=0 bad=0 pids=()
    # the same groups as in test.ps1. 'leave' closes the world, so only groups that need none may come after it
    parts=(move,nature,signals,fluids shapes,furniture,edit,save build,ride,screens,commands,leave,update facing,touch)
    [ "$(grep -oE 'await T\("[a-z]+"' src/Dev/ProbeTests.cs | cut -d'"' -f2 | sort)" = "$(tr ' ,' '\n\n' <<< "${parts[*]}" | sort)" ] || fail 'The groups in mac.sh and ProbeTests.cs differ.'
    for p in "${parts[@]}"; do i=$((i + 1)); "$godot" --path . --headless -- "--probe=new:7,flat;tests:$p" "--out=$root/build/checks/$i" --quality=0 --viewdist=3 > "build/checks/$i.log" 2>&1 & pids+=($!); done
    ( sleep 600; kill "${pids[@]}" ) > /dev/null 2>&1 & local timer=$! # its output is closed so that nothing waits for it
    wait "${pids[@]}" || true; kill $timer 2>/dev/null || true; i=0
    for p in "${parts[@]}"; do i=$((i + 1)); if grep -E '^PROBE [1-9][0-9]* ok, 0 failed' "build/checks/$i.log"; then :; else bad=$((bad + 1)); echo "FAILED: $p"; grep -E '^FAIL|threw|^PROBE' "build/checks/$i.log" || true; fi; done
    [ $bad = 0 ] || fail "$bad of ${#parts[@]} parts failed"
}
export_to() { # preset file proof
    mkdir -p "$(dirname "$2")"; rm -rf "$3"; "$godot" --path . --headless --export-release "$1" "$2" > "$tools/export-$1.log" 2>&1 || true
    [ -e "$3" ] && ! grep -q 'Failed to build project' "$tools/export-$1.log" || { grep -E 'ERROR|error' "$tools/export-$1.log" | tail -20 || true; fail 'The export did not finish.'; }
}
phone_art() { # few phones read the computer's texture format, so they get their own copy. Takes about seven minutes, once for each version of the art
    local want; want=$(cat tools/art.sha256 src/Dev/MobileArt.cs | shasum | cut -d' ' -f1)
    if [ ! -f "$dl/Art-phone.pck" ] || [ "$(cat "$dl/Art-phone.txt" 2>/dev/null)" != "$want" ]; then
        echo 'Making the textures for phones'; "$godot" --path . --headless -- "--phoneart=$dl/Art-phone.pck" > "$tools/phoneart.log" 2>&1 || true
        grep -q 'phone art written' "$tools/phoneart.log" || { tail -20 "$tools/phoneart.log"; fail 'The phone art was not made.'; }
        echo "$want" > "$dl/Art-phone.txt"
    fi
    cp -c "$dl/Art-phone.pck" Art.pck
}
android_project() {
    [ -x "${JAVA_HOME:-}/bin/java" ] || fail 'JAVA_HOME has to name Java 17.'
    [ -d "${ANDROID_HOME:-}/ndk/29.0.14206865" ] || fail 'ANDROID_HOME has to name an Android SDK with the parts listed at the top of this script.'
    local set=$tools/godot/editor_data/editor_settings-4.8.tres from=$tools/godot/editor_data/export_templates/4.8.stable.mono/android_source.zip
    J=$JAVA_HOME A=$ANDROID_HOME perl -pi -e 's#^(export/android/java_sdk_path = ).*#$1"$ENV{J}"#; s#^(export/android/android_sdk_path = ).*#$1"$ENV{A}"#' "$set"
    if [ ! -f android/build/build.gradle ] || ! cmp -s "$(dirname "$from")/version.txt" android/.build_version; then rm -rf android/build; mkdir -p android/build; unzip -qo "$from" -d android/build; touch android/build/.gdignore; cp "$(dirname "$from")/version.txt" android/.build_version; chmod +x android/build/gradlew; fi
    # the game reads the art in small pieces from the middle of the file, which only works well when the APK does not compress it
    grep -q noCompress android/build/build.gradle || perl -pi -e "s/^( *)aaptOptions \\{\$/\$1aaptOptions {\n\$1    noCompress 'pck'/" android/build/build.gradle
    grep -q noCompress android/build/build.gradle || fail 'The Android project looks different from what this script expects.'
    export GRADLE_USER_HOME=${GRADLE_USER_HOME:-$tools/gradle}
    if [ -z "${GODOT_ANDROID_KEYSTORE_RELEASE_PATH:-}" ]; then export GODOT_ANDROID_KEYSTORE_RELEASE_PATH=$tools/godot/editor_data/keystores/debug.keystore GODOT_ANDROID_KEYSTORE_RELEASE_USER=androiddebugkey GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD=android; fi
}
case ${1:-} in
    setup) setup ;;
    test) checks ;;
    mac)
        code; app=build/mac/Verdanthold.app; export_to macOS $app $app/Contents/MacOS/Verdanthold
        cp -c "$dl/Art.pck" $app/Contents/Resources/; cp LICENSE THIRD_PARTY.txt LIBRARIES.txt $app/Contents/Resources/
        codesign --force --sign - --options runtime --entitlements tools/mac.entitlements $app; codesign --verify --deep --strict $app; du -sh $app ;;
    ios) code; phone_art; export_to iOS build/ios/Verdanthold.xcodeproj build/ios/Verdanthold.xcodeproj/project.pbxproj; echo build/ios/Verdanthold.xcodeproj ;;
    android) code; android_project; phone_art; export_to Android build/android/Verdanthold.apk build/android/Verdanthold.apk; du -sh build/android/Verdanthold.apk ;;
    *) sed -n '2,9s/^# *//p' "$0"; exit 1 ;;
esac
