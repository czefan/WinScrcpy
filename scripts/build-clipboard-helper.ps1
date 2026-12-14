param([switch]$Check)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$out = Join-Path $root 'obj/clipboard'
$jar = Join-Path $root 'android/ClipboardHelper.jar'
$api = Join-Path $env:ANDROID_HOME 'platforms/android-37.0/android.jar'
$d8 = Join-Path $env:ANDROID_HOME 'build-tools/36.0.0/d8.bat'
New-Item -ItemType Directory -Force $out | Out-Null
& javac -Xlint:-options --release 8 -encoding UTF-8 -g:none -classpath $api -d $out "$root/android/ClipboardHelper.java"
if ($LASTEXITCODE) { throw 'javac failed' }
& $d8 --release --min-api 23 --lib $api --output "$out/helper.jar" "$out/ClipboardHelper.class"
if ($LASTEXITCODE) { throw 'D8 failed' }
if ($Check) {
    if ((Get-FileHash "$out/helper.jar").Hash -ne (Get-FileHash $jar).Hash) { throw 'Rebuild ClipboardHelper.jar' }
} else {
    Copy-Item "$out/helper.jar" $jar -Force
}
