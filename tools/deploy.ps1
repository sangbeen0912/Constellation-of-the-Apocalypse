param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
$taskResult=Join-Path $taskRoot 'TestResults/deployment.json'
New-Item -ItemType Directory -Path (Split-Path -Parent $taskResult) -Force|Out-Null
$taskStage='DEPLOY_SETUP'
try {
@{stage=$taskStage;startedAt=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content -LiteralPath $taskResult -Encoding UTF8
$taskNode=$env:APOCALYPSE_NODE
if(!$taskNode){$taskCommand=Get-Command node -ErrorAction SilentlyContinue;if($taskCommand){$taskNode=$taskCommand.Source}}
if(!$taskNode){throw 'DEPLOY_TOOL_MISSING: Install Node.js LTS or set APOCALYPSE_NODE.'}
$taskPnpm=$env:APOCALYPSE_PNPM
if(!$taskPnpm){$taskCommand=Get-Command pnpm -ErrorAction SilentlyContinue;if($taskCommand){$taskPnpm=$taskCommand.Source}}
if(!$taskPnpm){
    $taskDependencies=Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $taskNode))
    $taskBundled=Join-Path $taskDependencies 'bin/fallback/pnpm.cmd'
    if(Test-Path -LiteralPath $taskBundled){$taskPnpm=$taskBundled}
}
if(!$taskPnpm){throw 'DEPLOY_TOOL_MISSING: Install pnpm or set APOCALYPSE_PNPM.'}
$taskBuild=[IO.Path]::GetFullPath($BuildDirectory)
if(!(Test-Path -LiteralPath (Join-Path $taskBuild 'index.html'))){throw 'WEB_OUTPUT_MISSING: index.html not found. Nothing deployed.'}
$env:WRANGLER_SEND_METRICS='false';$env:NO_COLOR='1';$env:CI='true'
$taskStage='WEB_OUTPUT_VALIDATION'
& $taskNode (Join-Path $PSScriptRoot 'web-release.mjs') prepare $taskBuild
if($LASTEXITCODE -ne 0){throw 'WEB_OUTPUT_INVALID: Nothing deployed.'}
if(!(Test-Path -LiteralPath (Join-Path $taskBuild 'release.json')) -or !(Test-Path -LiteralPath (Join-Path $taskBuild '_headers'))){throw 'WEB_OUTPUT_INVALID: Validation artifacts were not created. Nothing deployed.'}
$taskStage='CLOUDFLARE_DEPLOY'
$taskPreference=$ErrorActionPreference
$ErrorActionPreference='Continue'
$taskCliOutput=(& $taskPnpm dlx wrangler@4.170.0 deploy --config (Join-Path $PSScriptRoot 'cloudflare/wrangler.jsonc') --assets $taskBuild 2>&1|Out-String)
$taskCliExit=$LASTEXITCODE
$ErrorActionPreference=$taskPreference
if($taskCliExit -ne 0){
    # Keep credentials and full CLI output out of Unity logs/repository. Wrangler owns its login cache.
    $taskCode=[regex]::Match($taskCliOutput,'\[code:\s*(\d+)\]').Groups[1].Value
    throw ('CLOUDFLARE_DEPLOY_FAILED: CLI exit '+$taskCliExit+', API code '+$taskCode+'. Check official Wrangler login/account permission or deployment availability. Build remains local; do not report success.')
}
$taskUrls=@([regex]::Matches($taskCliOutput,'https://constellation-apocalypse\.[a-zA-Z0-9-]+\.workers\.dev')|ForEach-Object{$_.Value}|Select-Object -Unique)
if($taskUrls.Count -ne 1){throw 'DEPLOY_URL_NOT_CONFIRMED: Cloudflare returned no unique production URL.'}
$taskUrl=$taskUrls[0]
$taskStage='PUBLIC_RELEASE_VERIFICATION'
& $taskNode (Join-Path $PSScriptRoot 'web-release.mjs') verify $taskBuild $taskUrl
if($LASTEXITCODE -ne 0){throw 'PUBLIC_RELEASE_VERIFICATION_FAILED: Deployment cannot be reported complete.'}
$taskVerified=Get-Content -LiteralPath $taskResult -Raw|ConvertFrom-Json
if($taskVerified.stage -ne 'PUBLIC_RELEASE_VERIFIED' -or $taskVerified.url -ne $taskUrl){throw 'PUBLIC_RELEASE_VERIFICATION_FAILED: No matching public verification record.'}
$taskStage='QR_GENERATION'
$taskPublished=Join-Path $taskRoot 'Builds/Published';New-Item -ItemType Directory -Path $taskPublished -Force|Out-Null
$ErrorActionPreference='Continue'
& $taskPnpm dlx qrcode@1.5.4 -t png -w 640 -o (Join-Path $taskPublished 'play-qr.png') $taskUrl 2>&1|Out-Null
$taskQrExit=$LASTEXITCODE
$ErrorActionPreference=$taskPreference
if($taskQrExit -ne 0){throw 'DEPLOYED_BUT_QR_FAILED: Public release passed; QR generation did not complete.'}
[IO.File]::WriteAllText((Join-Path $taskPublished 'play-url.txt'),$taskUrl,[Text.UTF8Encoding]::new($false))
Write-Output ('CLOUDFLARE_PUBLIC_RELEASE_VERIFIED '+$taskUrl)
} catch {
    @{stage=$taskStage;status='FAILED';failedAt=[DateTime]::UtcNow.ToString('o');publicUrl=$taskUrl}|ConvertTo-Json|Set-Content -LiteralPath $taskResult -Encoding UTF8
    throw ('RELEASE_STAGE_FAILED: '+$taskStage+'. '+$_.Exception.Message)
}
