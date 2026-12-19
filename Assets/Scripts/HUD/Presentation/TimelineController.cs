using System.Collections.Generic;
using UnityEngine;

public class TimelineController : MonoBehaviour
{
    [SerializeField] TimelineSlotController[] slots;

    void OnEnable()
    {
        FightController.Changed += Show;
        TimelineHover.Changed += OnTimelineHover;
        Show(FightController.Intents);
    }

    void OnDisable()
    {
        FightController.Changed -= Show;
        TimelineHover.Changed -= OnTimelineHover;
        IntentPreview.Clear();
    }

    public void Show(IReadOnlyList<Intent> intents)
    {
        int count = slots != null ? slots.Length : 0;
        for (int i = 0; i < count; i++)
        {
            if (slots[i] == null)
            {
                continue;
            }

            if (intents != null && i < intents.Count)
            {
                slots[i].Show(intents[i]);
            }
            else
            {
                slots[i].Hide();
            }
        }
    }

    void OnTimelineHover(Intent intent)
    {
        if (intent == null)
        {
            IntentPreview.Clear();
            return;
        }

        IntentPreview.Show(intent);
    }
}
