using UnityEngine;
using UnityEngine.InputSystem;

public class MenuShortcut : MonoBehaviour {
    static MenuShortcut instance;

    MenuController menu;
    bool open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        if (FindAnyObjectByType<MenuShortcut>() != null) {
            return;
        }

        GameObject host = new GameObject("MenuShortcut");
        DontDestroyOnLoad(host);
        host.AddComponent<MenuController>();
        host.AddComponent<ScenePause>();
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

        if (LevelUpController.IsPresenting) {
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
        ScenePause.Pause();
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

        ScenePause.Resume();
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
}
