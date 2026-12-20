# Unity MCP snippets

Execute these with `Unity_RunCommand`. Discover the live Unity MCP namespace and tool schema first.

## Compile ping

```csharp
using UnityEditor;
using UnityEngine;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        result.Log(
            "compiling={0} compileFailed={1} playing={2}",
            EditorApplication.isCompiling,
            EditorUtility.scriptCompilationFailed,
            EditorApplication.isPlaying);
    }
}
```

## Play from Overworld

```csharp
using UnityEditor;
using UnityEditor.SceneManagement;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        if (EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = false;
        }

        if (EditorSceneManager.GetActiveScene().path != "Assets/Scenes/Overworld.unity")
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Overworld.unity");
        }

        EditorApplication.isPlaying = true;
        result.Log("started play from {0}", EditorSceneManager.GetActiveScene().path);
    }
}
```

Stopping play mode and starting it again in one command can race. If play does not start, run stop, then start, as separate commands.

## Inspect spawn

```csharp
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        result.Log(
            "isPlaying={0} scene={1} cells={2} views={3} sessionAllies={4}",
            EditorApplication.isPlaying,
            EditorSceneManager.GetActiveScene().path,
            Object.FindObjectsByType<GridCellController>().Length,
            Object.FindObjectsByType<CharacterController>().Length,
            BattleSession.Allies != null);
    }
}
```

## Step play mode until spawn

```csharp
using UnityEditor;
using UnityEngine;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        for (int i = 0; i < 5; i++)
        {
            EditorApplication.Step();
        }

        result.Log(
            "time={0} frame={1} cells={2} views={3} alliesGrid={4}",
            Time.time,
            Time.frameCount,
            Object.FindObjectsByType<GridCellController>().Length,
            Object.FindObjectsByType<CharacterController>().Length,
            GameObject.Find("AlliesGrid") != null);
    }
}
```

## Exit play mode

```csharp
using UnityEditor;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        if (EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = false;
        }

        result.Log("isPlaying={0}", EditorApplication.isPlaying);
    }
}
```
