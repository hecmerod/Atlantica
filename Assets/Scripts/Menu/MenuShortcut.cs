using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MenuShortcut : MonoBehaviour {
    static MenuShortcut instance;

    readonly List<Behaviour> pausedBehaviours = new List<Behaviour>();

    MenuController menu;
    float previousTimeScale = 1f;
    bool open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        if (FindAnyObjectByType<MenuShortcut>() != null) {
            return;
        }

        GameObject host = new GameObject("MenuShortcut");
        DontDestroyOnLoad(host);
        host.AddComponent<MenuController>();
        host.AddComponent<MenuShortcut>();
    }

    void Awake() {
        instance = this;
        menu = GetComponent<MenuController>();
    }

    void OnDestroy() {
        if (instance == this) {
            instance = null;
        }
    }

    void Update() {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) {
            return;
        }

        if (open) {
            Close();
        } else {
            Open();
        }
    }

    public void Open() {
        if (open) {
            return;
        }

        open = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        PauseScene();
        if (menu != null) {
            menu.Show();
        }
    }

    public void Close() {
        if (!open) {
            return;
        }

        open = false;
        if (menu != null) {
            menu.Hide();
        }

        ResumeScene();
        Time.timeScale = previousTimeScale;
    }

    public static void OpenMenu() {
        if (instance != null) {
            instance.Open();
        }
    }

    public static void CloseMenu() {
        if (instance != null) {
            instance.Close();
        }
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
