using System;
using System.Linq;
using UnityEditor;

public static class GenerateProjectFiles
{
    [MenuItem("Assets/Open C# Project in External IDE", false, 1999)]
    [MenuItem("Assets/Refresh C# Project Files", false, 2000)]
    public static void RegenerateMenu() => Regenerate();

    /// <summary>
    /// Regenerates .slnx / .csproj for external IDEs. Callable from batchmode via -executeMethod.
    /// </summary>
    public static void Regenerate()
    {
        AssetDatabase.Refresh();

        var vsEditorAssembly = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => assembly.GetName().Name == "Unity.VisualStudio.Editor");

        if (vsEditorAssembly == null)
        {
            UnityEngine.Debug.LogError("Unity.VisualStudio.Editor assembly not found.");
            return;
        }

        var factoryType = vsEditorAssembly.GetType("Microsoft.Unity.VisualStudio.Editor.GeneratorFactory");
        var styleType = vsEditorAssembly.GetType("Microsoft.Unity.VisualStudio.Editor.GeneratorStyle");
        // Legacy .sln (not .slnx) for Cursor / VS Code C# language support.
        var legacyStyle = Enum.Parse(styleType, "Legacy");
        var generator = factoryType.GetMethod("GetInstance").Invoke(null, new[] { legacyStyle });
        generator.GetType().GetMethod("Sync").Invoke(generator, null);
    }
}