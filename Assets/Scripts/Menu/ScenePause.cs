using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class ScenePause : MonoBehaviour {
    static ScenePause instance;

    readonly List<Behaviour> pausedBehaviours = new List<Behaviour>();

    int holders;
    float capturedTimeScale = 1f;

    public static bool IsPaused => instance != null && instance.holders > 0;

    void Awake() {
        instance = this;
    }

    void OnDestroy() {
        if (instance == this) {
            instance = null;
        }
    }

    public static void Pause() {
        if (instance != null) {
            instance.Hold();
        }
    }

    public static void Resume() {
        if (instance != null) {
            instance.Release();
        }
    }

    void Hold() {
        holders++;
        if (holders != 1) {
            return;
        }

        capturedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        PauseScene();
    }

    void Release() {
        if (holders == 0) {
            return;
        }

        holders--;
        if (holders > 0) {
            return;
        }

        ResumeScene();
        Time.timeScale = capturedTimeScale;
    }

    void PauseScene() {
        pausedBehaviours.Clear();
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++) {
            GameObject root = roots[i];
            if (root == null) {
                continue;
            }

            Behaviour[] behaviours = root.GetComponentsInChildren<Behaviour>(true);
            for (int j = 0; j < behaviours.Length; j++) {
                Behaviour behaviour = behaviours[j];
                if (behaviour == null || !behaviour.enabled || !IsPausedBehaviour(behaviour)) {
                    continue;
                }

                pausedBehaviours.Add(behaviour);
                behaviour.enabled = false;
            }
        }
    }

    static bool IsPausedBehaviour(Behaviour behaviour) {
        return behaviour is CameraController
            || behaviour is ClickController
            || behaviour is HoverController
            || behaviour is EventSystem;
    }

    void ResumeScene() {
        for (int i = 0; i < pausedBehaviours.Count; i++) {
            Behaviour behaviour = pausedBehaviours[i];
            if (behaviour != null) {
                behaviour.enabled = true;
            }
        }

        pausedBehaviours.Clear();
    }
}
