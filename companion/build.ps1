param(
 [string] $Tools="$env:ANDROID_HOME\build-tools\35.0.0",
 [string] $AndroidJar="$env:ANDROID_HOME\platforms\android-35\android.jar",
 [string] $KeyStore="$env:LOCALAPPDATA\JarvisDEX-Signing\companion.p12"
)
$ErrorActionPreference='Stop'
$Tools=(Resolve-Path $Tools).Path
$AndroidJar=(Resolve-Path $AndroidJar).Path
if(!$env:JARVISDEX_STORE_PASSWORD){throw 'Provide JARVISDEX_STORE_PASSWORD and your signing keystore.'}
function Check-BuildStep { if($LASTEXITCODE){throw "Android build step failed with code $LASTEXITCODE"} }
Push-Location $PSScriptRoot
try{
 $b=Join-Path $PSScriptRoot "build"
 $stage=Join-Path $b ([guid]::NewGuid().ToString('N'))
 New-Item -Type Directory -Force "$stage\classes","$stage\dex" | Out-Null
 $lib="$b\core-3.5.3.jar"
 if(!(Test-Path $lib)){Invoke-WebRequest -UseBasicParsing 'https://repo.maven.apache.org/maven2/com/google/zxing/core/3.5.3/core-3.5.3.jar' -OutFile $lib}
 if((Get-FileHash $lib).Hash -ne '8D8064C1636FDAEF7189DD9055C7D59950A8940A12F2293956446EC3C109FD82'){throw 'ZXing checksum mismatch'}
 & "$Tools\aapt2.exe" compile --dir res -o "$stage\res.zip"; Check-BuildStep
 & "$Tools\aapt2.exe" link -I $AndroidJar --manifest AndroidManifest.xml -o "$stage\base.apk" "$stage\res.zip"; Check-BuildStep
 javac -encoding UTF-8 -source 8 -target 8 -bootclasspath "$AndroidJar;$Tools\core-lambda-stubs.jar" -classpath $lib -d "$stage\classes" Home.java Link.java Projection.java Catalog.java Session.java Control.java; Check-BuildStep
 jar cf "$stage\code.jar" -C "$stage\classes" .; Check-BuildStep
 & "$Tools\d8.bat" --min-api 29 --lib $AndroidJar --output "$stage\dex" "$stage\code.jar" $lib; Check-BuildStep
 jar uf "$stage\base.apk" -C "$stage\dex" classes.dex; Check-BuildStep
 & "$Tools\zipalign.exe" -f 4 "$stage\base.apk" "$stage\aligned.apk"; Check-BuildStep
 & "$Tools\apksigner.bat" sign --ks $KeyStore --ks-pass env:JARVISDEX_STORE_PASSWORD --out "$b\JarvisDEX.apk" "$stage\aligned.apk"; Check-BuildStep
 & "$Tools\apksigner.bat" verify --print-certs "$b\JarvisDEX.apk"; Check-BuildStep
}finally{Pop-Location}
