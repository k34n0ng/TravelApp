<#
.SYNOPSIS
    Verifies the signing certificate and key properties of a built TravelApp Android APK.

.DESCRIPTION
    Read-only. Inspects an existing APK with apksigner and aapt2 and compares it with the approved,
    public certificate fingerprints. Contains no secrets and never reads keystores or passwords.

    Release checks:
      - apksigner verification succeeds with exactly one signer
      - certificate SHA-1 and SHA-256 equal the approved Merbyte release certificate
      - the APK is NOT signed with the Android debug certificate
      - package name is com.merbyte.travelapp
      - the APK is not debuggable

    Debug checks:
      - apksigner verification succeeds with exactly one signer
      - certificate SHA-1 and SHA-256 equal the expected Android debug certificate
      - package name is com.merbyte.travelapp

    Exit code 0 when every check passes, 1 when any check fails. See AGENTS.md section 8.1.

.EXAMPLE
    .\scripts\Verify-AndroidApkSigning.ps1 -Configuration Release -ApkPath .\TravelApp\bin\Release\net10.0-android\com.merbyte.travelapp-Signed.apk

.EXAMPLE
    .\scripts\Verify-AndroidApkSigning.ps1 -Configuration Debug -ApkPath .\TravelApp\bin\Debug\net10.0-android\com.merbyte.travelapp-Signed.apk
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$ApkPath,

    [Parameter(Mandatory = $true)]
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration,

    # Optional: Android SDK build-tools directory containing apksigner.bat and aapt2.exe.
    [string]$BuildToolsDir,

    # Optional: JDK directory used to run apksigner.
    [string]$JavaHome
)

$ErrorActionPreference = 'Stop'

# Approved public certificate fingerprints (not secrets).
$ExpectedPackageName = 'com.merbyte.travelapp'
$Certificates = @{
    Debug   = @{
        Name   = 'Android debug certificate'
        Sha1   = '739be621b466286719826d6f1bedc90b33af18a1'
        Sha256 = '0deaccf34b6170404a70a3f502cb308ae64e2a6a5d53b091f381abd322085b46'
    }
    Release = @{
        Name   = 'Merbyte release certificate (alias travelapp)'
        Sha1   = 'ce04de56c091614a5fc51d8303d43576806241ad'
        Sha256 = '5edb1e05051ff42e9edf6ce6c280ae46a46d7b4bbab2d5af679cda67c1445c55'
    }
}

function ConvertTo-NormalizedDigest([string]$Digest) {
    return ($Digest -replace '[:\s]', '').ToLowerInvariant()
}

function Get-VersionKey([string]$Name) {
    $clean = $Name -replace '[^\d\.].*$', ''
    try { return [version]$clean } catch { return [version]'0.0' }
}

$results = New-Object System.Collections.Generic.List[object]
function Add-Check([string]$Check, [bool]$Passed, [string]$Detail) {
    $results.Add([pscustomobject]@{ Check = $Check; Result = $(if ($Passed) { 'PASS' } else { 'FAIL' }); Detail = $Detail })
}

if (-not (Test-Path -LiteralPath $ApkPath -PathType Leaf)) {
    Write-Error "APK not found: $ApkPath"
    exit 1
}
$ApkPath = (Resolve-Path -LiteralPath $ApkPath).Path

# Locate Android SDK build-tools (latest version containing apksigner).
if (-not $BuildToolsDir) {
    $sdkCandidates = @($env:ANDROID_HOME, $env:ANDROID_SDK_ROOT, (Join-Path $env:LOCALAPPDATA 'Android\Sdk'), 'C:\Program Files (x86)\Android\android-sdk')
    $sdk = $sdkCandidates | Where-Object { $_ -and (Test-Path (Join-Path $_ 'build-tools')) } | Select-Object -First 1
    if (-not $sdk) { Write-Error 'Android SDK not found. Pass -BuildToolsDir.'; exit 1 }
    $BuildToolsDir = Get-ChildItem (Join-Path $sdk 'build-tools') -Directory |
        Where-Object { Test-Path (Join-Path $_.FullName 'apksigner.bat') } |
        Sort-Object { Get-VersionKey $_.Name } |
        Select-Object -Last 1 -ExpandProperty FullName
    if (-not $BuildToolsDir) { Write-Error "No build-tools with apksigner found under $sdk. Pass -BuildToolsDir."; exit 1 }
}
$apksigner = Join-Path $BuildToolsDir 'apksigner.bat'
$aapt2 = Join-Path $BuildToolsDir 'aapt2.exe'
foreach ($tool in @($apksigner, $aapt2)) {
    if (-not (Test-Path $tool)) { Write-Error "Tool not found: $tool"; exit 1 }
}

# Locate a JDK for apksigner (process-scoped; restored afterwards).
if (-not $JavaHome) {
    if ($env:JAVA_HOME -and (Test-Path (Join-Path $env:JAVA_HOME 'bin\java.exe'))) {
        $JavaHome = $env:JAVA_HOME
    }
    else {
        $JavaHome = @('C:\Program Files\Android\openjdk', 'C:\Program Files\Microsoft') |
            Where-Object { Test-Path $_ } |
            ForEach-Object { Get-ChildItem $_ -Directory -Filter 'jdk-*' } |
            Where-Object { Test-Path (Join-Path $_.FullName 'bin\java.exe') } |
            Sort-Object { Get-VersionKey ($_.Name -replace '^jdk-', '') } |
            Select-Object -Last 1 -ExpandProperty FullName
    }
    if (-not $JavaHome) { Write-Error 'No JDK found. Pass -JavaHome.'; exit 1 }
}

$expected = $Certificates[$Configuration]
$debugCert = $Certificates['Debug']
$previousJavaHome = $env:JAVA_HOME

try {
    $env:JAVA_HOME = $JavaHome

    Write-Host "APK:           $ApkPath"
    Write-Host "Configuration: $Configuration"
    Write-Host "Expected:      $($expected.Name)"
    Write-Host "Build tools:   $BuildToolsDir"
    Write-Host ''

    # 1. Signature verification and certificate digests.
    $signerOutput = @(& $apksigner verify --verbose --print-certs $ApkPath)
    $signerExit = $LASTEXITCODE
    $verifies = ($signerExit -eq 0) -and ($signerOutput -contains 'Verifies')
    Add-Check 'apksigner verify' $verifies "exit code $signerExit"

    $signerCountMatch = $signerOutput | Select-String -Pattern '^Number of signers:\s*(\d+)' | Select-Object -First 1
    $signerCount = if ($signerCountMatch) { [int]$signerCountMatch.Matches[0].Groups[1].Value } else { -1 }
    Add-Check 'Exactly one signer' ($signerCount -eq 1) "signers: $signerCount"

    $sha1s = @($signerOutput | Select-String -Pattern 'certificate SHA-1 digest:\s*([0-9a-fA-F]+)' | ForEach-Object { ConvertTo-NormalizedDigest $_.Matches[0].Groups[1].Value } | Sort-Object -Unique)
    $sha256s = @($signerOutput | Select-String -Pattern 'certificate SHA-256 digest:\s*([0-9a-fA-F]+)' | ForEach-Object { ConvertTo-NormalizedDigest $_.Matches[0].Groups[1].Value } | Sort-Object -Unique)
    $dn = ($signerOutput | Select-String -Pattern 'certificate DN:\s*(.+)$' | Select-Object -First 1 | ForEach-Object { $_.Matches[0].Groups[1].Value.Trim() })

    Add-Check 'Single certificate SHA-1' ($sha1s.Count -eq 1) "found: $($sha1s -join ', ')"
    Add-Check 'Certificate SHA-1 matches' (($sha1s.Count -eq 1) -and ($sha1s[0] -eq $expected.Sha1)) "expected $($expected.Sha1)"
    Add-Check 'Certificate SHA-256 matches' (($sha256s.Count -eq 1) -and ($sha256s[0] -eq $expected.Sha256)) "expected $($expected.Sha256); found: $($sha256s -join ', ')"

    if ($Configuration -eq 'Release') {
        $usesDebugCert = ($sha1s -contains $debugCert.Sha1) -or ($sha256s -contains $debugCert.Sha256) -or ($dn -match 'CN=Android Debug')
        Add-Check 'Not signed with Android debug certificate' (-not $usesDebugCert) "DN: $dn"
    }

    # 2. Package identity and debuggable flag.
    $badging = @(& $aapt2 dump badging $ApkPath)
    $aaptExit = $LASTEXITCODE
    Add-Check 'aapt2 dump badging' ($aaptExit -eq 0) "exit code $aaptExit"

    $packageLine = $badging | Select-String -Pattern "^package: name='([^']+)'" | Select-Object -First 1
    $packageName = if ($packageLine) { $packageLine.Matches[0].Groups[1].Value } else { '' }
    Add-Check 'Package name' ($packageName -eq $ExpectedPackageName) "found '$packageName'"

    $debuggable = $badging -contains 'application-debuggable'
    if ($Configuration -eq 'Release') {
        Add-Check 'Not debuggable' (-not $debuggable) "application-debuggable present: $debuggable"
    }
    else {
        Write-Host "Info: application-debuggable present: $debuggable"
    }
}
finally {
    $env:JAVA_HOME = $previousJavaHome
}

Write-Host ''
$results | Format-Table -AutoSize | Out-String -Width 220 | Write-Host

$failed = @($results | Where-Object { $_.Result -eq 'FAIL' })
if ($failed.Count -gt 0) {
    Write-Host "RESULT: FAIL ($($failed.Count) check(s) failed)" -ForegroundColor Red
    exit 1
}

Write-Host 'RESULT: PASS' -ForegroundColor Green
exit 0
