using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TimelineController : MonoBehaviour {
    [SerializeField]
    TimelineSlotController[] slots;

    [SerializeField]
    Text details;

    [SerializeField]
    List<ActionIcon> icons;

    Transform detailsHome;

    public Text Details => details;
    public Transform DetailsHome => detailsHome;
    public List<ActionIcon> Icons => icons;

    void Awake() {
        if (details != null && details.transform.parent != null) {
            detailsHome = details.transform.parent.parent;
        }
    }

    void OnEnable() {
        FightController.Changed += Show;
        TimelineHover.Changed += OnTimelineHover;
        Show(BattleSession.Intents);
    }

    void OnDisable() {
        FightController.Changed -= Show;
        TimelineHover.Changed -= OnTimelineHover;
        ActionDetailsPanel.Hide(details, detailsHome);
        IntentPreview.Clear();
    }

    public void Show(IReadOnlyList<Intent> intents) {
        int count = slots != null ? slots.Length : 0;
        for (int i = 0; i < count; i++) {
            if (slots[i] == null) {
                continue;
            }

            if (intents != null && i < intents.Count) {
                slots[i].Show(intents[i]);
            } else {
                slots[i].Hide();
            }
        }
    }

    void OnTimelineHover(Intent intent) {
        if (intent == null) {
            IntentPreview.Clear();
            return;
        }

        IntentPreview.Show(intent);
    }
}