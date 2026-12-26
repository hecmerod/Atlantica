using System;
using UnityEngine;

[Serializable]
public class ActionIcon {
    [SerializeField]
    string nameKey;

    [SerializeField]
    Sprite sprite;

    public string NameKey => nameKey;
    public Sprite Sprite => sprite;
}
