using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using System.IO;
using System;

public static class FirstAidBuild
{
    [MenuItem("Tools/First Aid/5 - Build Windows Desktop")]
    public static void Desktop()=>Build("TrainingPC","Desktop");
    [MenuItem("Tools/First Aid/6 - Build Windows XR Simulator")]
    public static void Simulator()=>Build("TrainingXR","Simulator");
    [MenuItem("Tools/First Aid/7 - Build Windows Headset")]
    public static void Headset()=>Build("TrainingHeadset","Headset");

    static void CheckMaterial(string name,string shader)
    {
        string path="Assets/FirstAid/Resources/"+name+".mat";
        var s=Shader.Find(shader);
        if(!s)throw new InvalidOperationException("Не найден "+shader+". Проверь URP.");
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat && mat.shader==s)return;
        if(File.Exists(path))throw new InvalidOperationException("Проверь материал "+path);
        AssetDatabase.CreateAsset(new Material(s),path);
    }

    static void Build(string scene,string mode)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Останови Play и дождись завершения предыдущей сборки.");
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64)
            throw new InvalidOperationException("Выбери Windows x86_64 в File > Build Profiles и нажми Switch Platform.");
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string path="Assets/FirstAid/"+scene+".unity";
        if(!File.Exists(path))throw new FileNotFoundException("Сначала создай сцену в Tools > First Aid",path);
        foreach(string key in new[]{"FirstAidBreath","FirstAidRescue"})
            if(!AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/FirstAid/Resources/"+key+".wav"))
                throw new InvalidOperationException("Не найден звук "+key);
        // Keep both shaders referenced even though gameplay materials are made at runtime.
        CheckMaterial("FirstAidLit","Universal Render Pipeline/Lit");
        CheckMaterial("FirstAidUnlit","Universal Render Pipeline/Unlit");
        AssetDatabase.SaveAssets();
        string dir=Path.GetFullPath("Builds/FirstAid-"+mode+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(dir);
        string exe=Path.Combine(dir,"FirstAid.exe");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{path},target=BuildTarget.StandaloneWindows64,locationPathName=exe,options=BuildOptions.None});
        if(report.summary.result!=BuildResult.Succeeded || !File.Exists(exe))
            throw new Exception("Сборка не завершена. Проверь первую ошибку в Console.");
        File.Copy("Assets/FirstAid/START_RU.txt",Path.Combine(dir,"START_RU.txt"));
        Debug.Log("First Aid 0.7.1 | "+exe);
        if(!Application.isBatchMode)EditorUtility.RevealInFinder(exe);
    }
}
