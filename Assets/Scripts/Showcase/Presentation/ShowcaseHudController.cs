using System.Collections.Generic;
using Unity.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ShowcaseHudController : MonoBehaviour {
    const float SlotHeight = 56f;

    [SerializeField]
    ShowcaseBatallionSlotController slotPrefab;

    [SerializeField]
    Transform allyList;

    [SerializeField]
    Transform enemyList;

    [SerializeField]
    Button fightButton;

    [SerializeField]
    Text fightLabel;

    void Awake() {
        if (fightButton != null) {
            fightButton.onClick.AddListener(ShowcaseFightClick.Raise);
            fightButton.gameObject.SetActive(false);
        }

        ApplyLabel();

        if (slotPrefab != null) {
            slotPrefab.gameObject.SetActive(false);
            slotPrefab.transform.SetParent(transform, false);
        }
    }

    void OnEnable() {
        AllyBatallionClick.Raised += OnAllyClick;
        EnemyBatallionClick.Raised += OnEnemyClick;
        ShowcaseFightClick.Raised += OnFight;
        AllyBatallionSelection.Changed += OnSelectionChanged;
        EnemyBatallionSelection.Changed += OnSelectionChanged;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        FillLists();
        OnSelectionChanged(null);
    }

    void OnDisable() {
        AllyBatallionClick.Raised -= OnAllyClick;
        EnemyBatallionClick.Raised -= OnEnemyClick;
        ShowcaseFightClick.Raised -= OnFight;
        AllyBatallionSelection.Changed -= OnSelectionChanged;
        EnemyBatallionSelection.Changed -= OnSelectionChanged;
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    void OnLocaleChanged(Locale _) {
        ApplyLabel();
    }

    void ApplyLabel() {
        string label = HudLocale.Text("Fight");
        if (fightLabel != null && !string.IsNullOrEmpty(label)) {
            fightLabel.text = label;
        }
    }

    void OnAllyClick(BatallionSO batallion) {
        AllyBatallionSelection.Set(batallion);
    }

    void OnEnemyClick(BatallionSO batallion) {
        EnemyBatallionSelection.Set(batallion);
    }

    void OnSelectionChanged(BatallionSO _) {
        if (fightButton == null) {
            return;
        }

        fightButton.gameObject.SetActive(
            AllyBatallionSelection.Current != null && EnemyBatallionSelection.Current != null
        );
    }

    void OnFight() {
        if (AllyBatallionSelection.Current == null || EnemyBatallionSelection.Current == null) {
            return;
        }

        BattleSession.Set(AllyBatallionSelection.Current, EnemyBatallionSelection.Current);
        SceneManager.LoadScene("Battle");
    }

    void FillLists() {
        PrepareList(allyList);
        PrepareList(enemyList);
        ClearList(allyList);
        ClearList(enemyList);
        Spawn(allyList, LoadBatallions.FromFolder(LoadBatallions.AlliesFolder), BattleSide.Ally);
        Spawn(enemyList, LoadBatallions.FromFolder(LoadBatallions.EnemiesFolder), BattleSide.Enemy);
    }

    static void PrepareList(Transform list) {
        if (list == null) {
            return;
        }

        VerticalLayoutGroup group = list.GetComponent<VerticalLayoutGroup>();
        if (group == null) {
            return;
        }

        group.childForceExpandHeight = false;
        group.childControlHeight = true;

        ContentSizeFitter fitter = list.GetComponent<ContentSizeFitter>();
        if (fitter == null) {
            fitter = list.gameObject.AddComponent<ContentSizeFitter>();
        }

        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    void Spawn(Transform list, List<BatallionSO> batallions, BattleSide side) {
        if (list == null || slotPrefab == null || batallions == null) {
            return;
        }

        for (int i = 0; i < batallions.Count; i++) {
            ShowcaseBatallionSlotController slot = Instantiate(slotPrefab, list);
            LayoutElement layout = slot.GetComponent<LayoutElement>();
            if (layout == null) {
                layout = slot.gameObject.AddComponent<LayoutElement>();
            }

            layout.minHeight = SlotHeight;
            layout.preferredHeight = SlotHeight;
            layout.flexibleHeight = 0f;
            slot.Show(batallions[i], side);
        }
    }

    static void ClearList(Transform list) {
        if (list == null) {
            return;
        }

        for (int i = list.childCount - 1; i >= 0; i--) {
            Transform child = list.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
    }
}
