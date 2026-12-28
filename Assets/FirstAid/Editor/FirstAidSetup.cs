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

    static void Open(bool xr)
    {
        if (Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string path = "Assets/FirstAid/" + (xr ? "TrainingXR" : "TrainingPC") + ".unity";
        if (System.IO.File.Exists(path)) { EditorSceneManager.OpenScene(path); return; }
        const string dir = "Assets/Samples/XR Interaction Toolkit/3.6.1/";
        var rig = AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Starter Assets/Prefabs/XR Origin (XR Rig).prefab");
        var sim = AssetDatabase.LoadAssetAtPath<GameObject>(dir+"XR Interaction Simulator/XR Interaction Simulator.prefab");
        if (xr && (!rig || !sim)) { Debug.LogError("Не найдены Starter Assets или XR Interaction Simulator 3.6.1"); return; }
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var game = new GameObject("First Aid | Play to generate").AddComponent<FirstAidLab>();
        if (xr)
        {
            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
            var player = (GameObject)PrefabUtility.InstantiatePrefab(rig);
            player.transform.position = new Vector3(0,0,-.63f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            PrefabUtility.InstantiatePrefab(sim);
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
