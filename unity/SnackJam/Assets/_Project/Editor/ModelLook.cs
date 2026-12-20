using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Material fix-ups for the Blender FBX models so they read like the Cycles renders: correct colours, matte toy
/// plastic, shiny metal, and glowing bulbs, lamps, lanterns and signs (picked up by bloom).
/// </summary>
public class ModelLook : AssetPostprocessor
{
    public override uint GetVersion() => 7;

    void OnPostprocessModel(GameObject model)
    {
        if (!assetPath.Contains("/Resources/Models/")) return;
        var done = new HashSet<Material>();
        foreach (var r in model.GetComponentsInChildren<Renderer>())
            foreach (var m in r.sharedMaterials)
                if (m != null && done.Add(m)) Fix(m);
    }

    static void Fix(Material m)
    {
        var n = m.name;
        // Blender's FBX export writes base colours in linear light; Unity reads them as sRGB and linearises them
        // again, which made every model darker and more saturated than the renders. Undo the extra conversion.
        m.color = m.color.gamma;
        var metal = n.StartsWith("Chrome") || n.StartsWith("Steel") || n.StartsWith("Iron") || n.StartsWith("Brass");
        m.SetFloat("_Smoothness", metal ? 0.55f : n.StartsWith("Glass") || n.StartsWith("Eye") || n.StartsWith("Pupil") ? 0.7f : 0.2f);
        m.SetFloat("_Metallic", metal ? 0.5f : 0f);
        var glow = n.StartsWith("Bulb") || n.Contains("Glow") || n.StartsWith("Ember") || n.StartsWith("Sign_") || n.StartsWith("NeonCyan") || n.StartsWith("NeonPink");
        if (!glow) return;
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.SetColor("_EmissionColor", m.color.linear * (n.StartsWith("Sign_") ? 0.8f : n.StartsWith("Neon") ? 1.4f : 4f)); // neon keeps its hue under bloom
    }
}
