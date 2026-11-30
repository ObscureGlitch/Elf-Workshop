using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Zero scene overrides on Env_Workshop: everything it needs (lights' URP data, ceilings removed, MAT spacing, snow, TV)
// now comes from Imports.All / workshop.py, so the scene instance is reverted to the prefab.
//   unity command script run --file AgentScripts/EnvFold.cs --entry EnvFold.Run
public static class EnvFold
{
    public static string Run()
    {
        var env = GameObject.Find("Env_Workshop");
        if (!env) return "no Env_Workshop";
        int before = PrefabUtility.GetPropertyModifications(env)?.Length ?? 0;
        int added = PrefabUtility.GetAddedComponents(env).Count + PrefabUtility.GetAddedGameObjects(env).Count;
        PrefabUtility.RevertPrefabInstance(env, InteractionMode.AutomatedAction);
        int after = 0;
        foreach (var m in PrefabUtility.GetPropertyModifications(env) ?? new PropertyModification[0])
            if (!m.propertyPath.StartsWith("m_LocalPosition") && !m.propertyPath.StartsWith("m_LocalRotation") && !m.propertyPath.StartsWith("m_RootOrder") && m.propertyPath != "m_Name") after++;
        EditorSceneManager.MarkSceneDirty(env.scene);
        EditorSceneManager.SaveScene(env.scene);
        return $"Env_Workshop overrides {before} (+{added} added) -> {after} (root transform/name excluded)";
    }
}
