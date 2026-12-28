using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

public static class FirstAidSetup
{
    [MenuItem("Tools/First Aid/1 - Desktop")]
    static void Desktop() => Open(false);
    [MenuItem("Tools/First Aid/2 - XR Simulator")]
    static void Simulator() => Open(true);

    [MenuItem("Tools/First Aid/3 - Headset (no simulator)")]
    static void Headset() => Open(true,true);
    [MenuItem("Tools/First Aid/4 - XR Plug-in Management")]
    static void Providers() => SettingsService.OpenProjectSettings("Project/XR Plug-in Management");

    static void Open(bool xr,bool headset=false)
    {
        if (Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string path = "Assets/FirstAid/" + (headset?"TrainingHeadset":xr ? "TrainingXR" : "TrainingPC") + ".unity";
        if (System.IO.File.Exists(path)) { EditorSceneManager.OpenScene(path); return; }
        const string dir = "Assets/Samples/XR Interaction Toolkit/3.6.1/";
        var rig = AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Starter Assets/Prefabs/XR Origin (XR Rig).prefab");
        var sim = AssetDatabase.LoadAssetAtPath<GameObject>(dir+"XR Interaction Simulator/XR Interaction Simulator.prefab");
        if (xr && (!rig || (!headset && !sim))) { Debug.LogError("Не найдены Starter Assets или XR Interaction Simulator 3.6.1"); return; }
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var game = new GameObject("First Aid | Play to generate").AddComponent<FirstAidLab>();
        if (xr)
        {
            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
            var player = (GameObject)PrefabUtility.InstantiatePrefab(rig);
            player.transform.position = new Vector3(0,0,-.63f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            game.headsetScene=headset;
            if(!headset)PrefabUtility.InstantiatePrefab(sim);
            else Debug.Log("Headset: проверь провайдер OpenXR и профиль контроллеров для выбранной платформы.");
            game.eye = player.GetComponentInChildren<Camera>(true);
            foreach (Transform t in player.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Left Controller") game.left = t;
                if (t.name == "Right Controller") game.right = t;
            }
        }
        EditorSceneManager.SaveScene(scene,path);
        Debug.Log("First Aid • Нажми Play и открой Game");
    }
}
