using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
using System;

public static class PortableBuild {
    [MenuItem("Find and Color/Mobile/Build Android APK")]
    public static void AndroidAPK()=>Export(BuildTarget.Android);
    [MenuItem("Find and Color/Mobile/Export iOS Xcode project")]
    public static void IOS()=>Export(BuildTarget.iOS);
    static void Export(BuildTarget target){
        bool android=target==BuildTarget.Android;
        var group=android?BuildTargetGroup.Android:BuildTargetGroup.iOS;
        var named=android?NamedBuildTarget.Android:NamedBuildTarget.iOS;
        if(!BuildPipeline.IsBuildTargetSupported(group,target))
            throw new InvalidOperationException("Install Unity Build Support for "+target);
        if(EditorUserBuildSettings.activeBuildTarget!=target)
            throw new InvalidOperationException("Switch platform in File > Build Profiles to "+target+" first.");
        PlayerSettings.SetApplicationIdentifier(named,"com.paperatlas.findandcolor");
        PlayerSettings.SetScriptingBackend(named,ScriptingImplementation.IL2CPP);
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait=PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.allowedAutorotateToLandscapeLeft=PlayerSettings.allowedAutorotateToLandscapeRight=true;
        if(android){
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle=false;
        }
        var dir=Path.GetFullPath(android?"Build/Android":"Build/iOS");
        Directory.CreateDirectory(dir);
        var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Islands.unity"},locationPathName=android?Path.Combine(dir,"FindAndColor.apk"):dir,
            target=target,options=BuildOptions.CompressWithLz4HC});
        if(b.summary.result!=BuildResult.Succeeded)throw new Exception(b.summary.result.ToString());
        Debug.Log("MOBILE READY "+dir);
    }
}
// Keep the atlas and UI legible at phone scale without shipping 4K uncompressed menus.
public sealed class PortableArt:AssetPostprocessor {
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/")||!assetPath.EndsWith(".png"))return;
        var ti=(TextureImporter)assetImporter;
        var file=Path.GetFileNameWithoutExtension(assetPath);
        foreach(var platform in new[]{"Android","iPhone"}){
            var s=ti.GetPlatformTextureSettings(platform);
            s.overridden=true;
            s.maxTextureSize=file.StartsWith("page")?512:file=="FrontSpan"?2048:1024;
            s.format=platform=="Android"?TextureImporterFormat.ETC2_RGBA8:TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(s);
        }
    }
}
