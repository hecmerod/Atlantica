using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(Action), true)]
public class ActionDrawer : PropertyDrawer {
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
        EditorGUI.BeginProperty(position, label, property);
        Type[] types = ConcreteActions();
        string[] names = types.Select(type => type.Name).ToArray();
        Type current = property.managedReferenceValue?.GetType();
        int index = current == null ? -1 : Array.IndexOf(types, current);
        Rect line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        int next = EditorGUI.Popup(line, label.text, index, names);
        if (next >= 0 && (next != index || property.managedReferenceValue == null))
            property.managedReferenceValue = Activator.CreateInstance(types[next]);
        DrawChildren(position, property, line.yMax + 2f);
        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
        float height = EditorGUIUtility.singleLineHeight;
        SerializedProperty child = FirstChild(property);
        SerializedProperty end = property.GetEndProperty();
        while (child != null && !SerializedProperty.EqualContents(child, end)) {
            height += EditorGUI.GetPropertyHeight(child, true) + 2f;
            if (!child.NextVisible(false)) break;
        }
        return height;
    }

    static void DrawChildren(Rect position, SerializedProperty property, float y) {
        SerializedProperty child = FirstChild(property);
        SerializedProperty end = property.GetEndProperty();
        EditorGUI.indentLevel++;
        while (child != null && !SerializedProperty.EqualContents(child, end)) {
            float height = EditorGUI.GetPropertyHeight(child, true);
            EditorGUI.PropertyField(new Rect(position.x, y, position.width, height), child, true);
            y += height + 2f;
            if (!child.NextVisible(false)) break;
        }
        EditorGUI.indentLevel--;
    }

    static SerializedProperty FirstChild(SerializedProperty property) {
        if (property.managedReferenceValue == null) return null;
        SerializedProperty child = property.Copy();
        return child.NextVisible(true) ? child : null;
    }

    static Type[] ConcreteActions() =>
        TypeCache.GetTypesDerivedFrom<Action>()
            .Where(type => !type.IsAbstract && !type.IsGenericType)
            .OrderBy(type => type.Name)
            .ToArray();
}
