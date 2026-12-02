using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug=UnityEngine.Debug;

// The official menu/script and the normal Unity Web build both publish without a Git push.
public sealed class WebBuildAutomation:IPostprocessBuildWithReport
{
    public int callbackOrder {get{return int.MaxValue;}}
    static bool officialBuild;
    [MenuItem("Tools/Apocalypse/Build Web and Deploy")]
    public static void BuildWeb()
    {
        string output=Path.GetFullPath("Builds/WebGL");
        Configure();ProjectBuilder.Generate();
        if(Directory.Exists(output))
        {
            string expected=Path.GetFullPath(Path.Combine(Application.dataPath,"../Builds/WebGL"));
            if(output!=expected||(File.GetAttributes(output)&FileAttributes.ReparsePoint)!=0)throw new BuildFailedException("Unexpected Web output path.");
            foreach(string item in Directory.EnumerateFileSystemEntries(output,"*",SearchOption.AllDirectories))
                if((File.GetAttributes(item)&FileAttributes.ReparsePoint)!=0)throw new BuildFailedException("Linked Web output is not replaced.");
            Directory.Delete(output,true);
        }
        officialBuild=true;
        try
        {
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Apocalypse.unity"},locationPathName=output,target=BuildTarget.WebGL,subtarget=(int)WebGLTextureSubtarget.ETC2,options=BuildOptions.CleanBuildCache});
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("WEB_BUILD_FAILED: "+report.summary.result+". Nothing deployed.");
            Debug.Log("APOCALYPSE_WEB_BUILD_SUCCEEDED");
            Deploy(output);
        }
        finally{officialBuild=false;}
    }
    public static void Configure()
    {
        PlayerSettings.WebGL.template="PROJECT:Apocalypse";
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback=false;
        PlayerSettings.WebGL.nameFilesAsHashes=true;
        PlayerSettings.WebGL.dataCaching=true;
        PlayerSettings.WebGL.debugSymbolMode=WebGLDebugSymbolMode.Off;
        PlayerSettings.WebGL.exceptionSupport=WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.initialMemorySize=128;
        PlayerSettings.WebGL.maximumMemorySize=1024;
        PlayerSettings.SetApiCompatibilityLevel(UnityEditor.Build.NamedBuildTarget.WebGL,ApiCompatibilityLevel.NET_Standard);
        PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL,ManagedStrippingLevel.Medium);
        AssetDatabase.SaveAssets();
    }
    public void OnPostprocessBuild(BuildReport report)
    {
        if(report.summary.platform!=BuildTarget.WebGL||officialBuild)return;
        // Unity's callback precedes final report completion. Defer manual Editor builds,
        // then require the finalized success result before any network side effect.
        string output=report.summary.outputPath;
        EditorApplication.delayCall+=()=>{
            if(report.summary.result!=BuildResult.Succeeded){Debug.LogWarning("Web build not successful. Nothing deployed.");return;}
            try{Deploy(output);}catch(Exception e){Debug.LogError(e.Message);}
        };
    }
    static void Deploy(string output)
    {
        string script=Path.GetFullPath("tools/deploy.ps1");
        var start=new ProcessStartInfo("powershell.exe","-NoProfile -ExecutionPolicy Bypass -File "+Quote(script)+" -BuildDirectory "+Quote(Path.GetFullPath(output))){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        using(var process=Process.Start(start))
        {
            Task<string> stdout=process.StandardOutput.ReadToEndAsync(),stderr=process.StandardError.ReadToEndAsync();
            process.WaitForExit();Task.WaitAll(stdout,stderr);
            if(process.ExitCode!=0)
            {
                string stage="UNKNOWN";
                string statusFile=Path.GetFullPath("TestResults/deployment.json");
                if(File.Exists(statusFile)){
                    var match=System.Text.RegularExpressions.Regex.Match(File.ReadAllText(statusFile),"\"stage\"\\s*:\\s*\"([A-Z_]+)\"");
                    if(match.Success)stage=match.Groups[1].Value;
                }
                throw new BuildFailedException("CLOUDFLARE_DEPLOY_OR_VERIFY_FAILED: "+stage+". Web build exists. See TestResults/deployment.json; run tools/deploy.ps1 against this build to retry. Credentials are not logged.");
            }
            foreach(string line in stdout.Result.Split('\n'))if(line.StartsWith("CLOUDFLARE_PUBLIC_RELEASE_VERIFIED"))Debug.Log(line.Trim());
        }
    }
    static string Quote(string value){if(value.Contains("\""))throw new ArgumentException("Unexpected quote in path.");return "\""+value+"\"";}
}
