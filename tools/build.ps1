param([string]$Unity='C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe')
$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
$taskStatus=Join-Path $taskRoot 'TestResults/deployment.json'
New-Item -ItemType Directory -Path (Split-Path -Parent $taskStatus) -Force|Out-Null
$taskStage='RELEASE_TESTS'
try {
@{stage=$taskStage;status='RUNNING';startedAt=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content -LiteralPath $taskStatus -Encoding UTF8
$taskNode=$env:APOCALYPSE_NODE
if(!$taskNode){$taskNode=(Get-Command node -ErrorAction Stop).Source}
& $taskNode --test (Join-Path $PSScriptRoot 'tests/web-release.test.mjs')
if($LASTEXITCODE -ne 0){throw 'RELEASE_TESTS_FAILED: Web build/deployment not started.'}
# Verification is deliberately separate from a WebGL build: ordinary test runs never publish.
$taskStage='UNITY_TESTS'
& (Join-Path $PSScriptRoot 'verify.ps1') -Unity $Unity -SkipBuild
if($LASTEXITCODE -and $LASTEXITCODE -ne 0){throw 'VALIDATION_FAILED: Web build/deployment not started.'}
$taskAlias=Join-Path ([IO.Path]::GetTempPath()) 'ApocalypseConstellation-WebSource'
if(Test-Path -LiteralPath $taskAlias){
    $taskLink=Get-Item -LiteralPath $taskAlias -Force
    if($taskLink.LinkType -ne 'Junction' -or $taskLink.Target -ne $taskRoot){throw 'Unexpected Web build alias.'}
    [IO.Directory]::Delete($taskAlias)
}
try{
    $taskStage='WEB_BUILD_AND_DEPLOY'
    New-Item -ItemType Junction -Path $taskAlias -Target $taskRoot|Out-Null
    $taskLog=Join-Path $taskRoot 'TestResults/web-build.log'
    $taskArgs="-batchmode -nographics -quit -projectPath `"$taskAlias`" -buildTarget WebGL -executeMethod WebBuildAutomation.BuildWeb -logFile `"$taskLog`""
    $taskProcess=Start-Process -FilePath $Unity -ArgumentList $taskArgs -WindowStyle Hidden -PassThru
    $taskProcess.WaitForExit()
    if($taskProcess.ExitCode -ne 0){Get-Content -LiteralPath $taskLog -Tail 30;throw "WEB_BUILD_OR_DEPLOY_FAILED: Unity exit $($taskProcess.ExitCode). See TestResults/web-build.log."}
    Write-Output 'Web build and Cloudflare deployment completed. See TestResults/deployment.json.'
}finally{
    if(Test-Path -LiteralPath $taskAlias){
        $taskLink=Get-Item -LiteralPath $taskAlias -Force
        if($taskLink.LinkType -eq 'Junction' -and $taskLink.Target -eq $taskRoot){[IO.Directory]::Delete($taskAlias)}
    }
}
}catch{
    $taskRecorded=$null
    if(Test-Path -LiteralPath $taskStatus){try{$taskRecorded=Get-Content -LiteralPath $taskStatus -Raw|ConvertFrom-Json}catch{}}
    if(!$taskRecorded -or $taskRecorded.status -ne 'FAILED'){
        @{stage=$taskStage;status='FAILED';failedAt=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content -LiteralPath $taskStatus -Encoding UTF8
    }
    throw
}
