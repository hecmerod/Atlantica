using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class LifeChangedController : MonoBehaviour {
    const float HeightPadding = 0.15f;
    const float WorldHeight = 0.35f;
    const int FontSize = 32;
    const float FloatDistance = 0.8f;
    const float Duration = 0.8f;

    CharacterController characterView;
    Collider unitCollider;
    readonly List<Floater> floaters = new();

    void Awake() {
        characterView = GetComponentInParent<CharacterController>();
        unitCollider = GetComponentInParent<Collider>();
    }

    void OnEnable() {
        LifeChanged.Raised += OnLifeChanged;
    }

    void OnDisable() {
        LifeChanged.Raised -= OnLifeChanged;
        DestroyFloaters();
    }

    void LateUpdate() {
        for (int i = floaters.Count - 1; i >= 0; i--) {
            Floater floater = floaters[i];
            floater.Elapsed += Time.deltaTime;
            float t = Duration > 0f ? floater.Elapsed / Duration : 1f;
            if (t >= 1f) {
                Destroy(floater.Root);
                floaters.RemoveAt(i);
                continue;
            }

            floater.Root.transform.position = floater.Start + Vector3.up * (FloatDistance * t);
            Color color = floater.Mesh.color;
            color.a = 1f - t;
            floater.Mesh.color = color;
            Billboard(floater.Root.transform);
        }
    }

    void OnLifeChanged(LifeChanged.Change change) {
        if (characterView == null || change.Character != characterView.Character || unitCollider == null) {
            return;
        }

        Bounds bounds = unitCollider.bounds;
        Vector3 start = new Vector3(bounds.center.x, bounds.max.y + HeightPadding, bounds.center.z);
        GameObject root = new GameObject("DamageFloater");
        root.transform.SetParent(null, true);
        root.transform.position = start;

        TextMesh mesh = root.AddComponent<TextMesh>();
        mesh.text = change.Amount.ToString();
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = change.IsHeal ? Color.green : Color.red;
        mesh.fontSize = FontSize;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null) {
            mesh.font = font;
            MeshRenderer meshRenderer = root.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = font.material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        mesh.characterSize = FontSize > 0
            ? WorldHeight / (FontSize * 0.1f)
            : WorldHeight;

        Billboard(root.transform);
        floaters.Add(new Floater { Root = root, Mesh = mesh, Start = start });

        if (!change.IsHeal
            && change.Character.IsAlive
            && !characterView.DeathPresented) {
            if (GuardHelper.IsGuarding(change.Character, BattleSession.Intents)) {
                characterView.PlayGuard();
            } else {
                characterView.PlayHit();
            }
        }
    }

    void DestroyFloaters() {
        for (int i = 0; i < floaters.Count; i++) {
            if (floaters[i].Root != null) {
                Destroy(floaters[i].Root);
            }
        }

        floaters.Clear();
    }

    static void Billboard(Transform target) {
        Camera cam = Camera.main;
        if (cam == null) {
            return;
        }

        target.LookAt(
            target.position + cam.transform.rotation * Vector3.forward,
            cam.transform.rotation * Vector3.up
        );
    }

    class Floater {
        public GameObject Root;
        public TextMesh Mesh;
        public Vector3 Start;
        public float Elapsed;
    }
}
