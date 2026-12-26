using UnityEngine;
using UnityEngine.Rendering;

public class MovePreviewArrowController : MonoBehaviour {
    const float FloorYOffset = 0.02f;
    const float TipInset = 0.40f;
    const float SideOffset = 0.55f;
    const float HeadLength = 0.70f;
    const float HeadWidth = 0.85f;
    const float StartWidth = 0.70f;
    const float EndWidth = 0.28f;
    const float HeadStartWidth = 0.50f;
    const float HeadEndWidth = 0.04f;

    static readonly Color ArrowColor = new(0.55f, 0.55f, 0.55f, 1f);

    static Material sharedMaterial;

    LineRenderer outboundShaft;
    LineRenderer outboundHead;
    LineRenderer inboundShaft;
    LineRenderer inboundHead;

    void Awake() {
        outboundShaft = CreateShaft("MovePreviewArrowShaft");
        outboundHead = CreateHead("MovePreviewArrowHead");
        inboundShaft = CreateShaft("MovePreviewArrowReturnShaft");
        inboundHead = CreateHead("MovePreviewArrowReturnHead");
        Hide();
    }

    void OnEnable() {
        TimelineHover.Changed += OnTimelineHoverChanged;
        OnTimelineHoverChanged(TimelineHover.Current);
    }

    void OnDisable() {
        TimelineHover.Changed -= OnTimelineHoverChanged;
        Hide();
    }

    void OnTimelineHoverChanged(Intent intent) {
        if (
            intent is not MoveIntent
            || intent.Actor == null
            || intent.Action == null
            || intent.Cell == null
        ) {
            Hide();
            return;
        }

        Character[,] occupants = BattleSession.Occupants(intent.Side).All;
        GridCell origin = OccupiedByHelper.FindCell(occupants, intent.Actor);
        if (origin == null) {
            Hide();
            return;
        }

        Grid actorGrid = BattleSession.Grid(intent.Side);
        Vector3 from = FloorStand(actorGrid, origin, intent.Side);
        Vector3 to = FloorStand(actorGrid, intent.Cell, intent.Side);
        if ((to - from).sqrMagnitude <= 0.01f) {
            Hide();
            return;
        }

        Character partner = Partner(intent, occupants);
        if (partner == null) {
            HideArrow(inboundShaft, inboundHead);
            Draw(outboundShaft, outboundHead, from, to);
            return;
        }

        Vector3 side = SideShift(from, to);
        Draw(outboundShaft, outboundHead, from + side, to + side);
        Draw(inboundShaft, inboundHead, to - side, from - side);
    }

    static Character Partner(Intent intent, Character[,] occupants) {
        foreach (Character character in intent.Affected) {
            if (character != null && character != intent.Actor) {
                GridCell cell = OccupiedByHelper.FindCell(occupants, character);
                if (cell != null && cell.Equals(intent.Cell)) {
                    return character;
                }
            }
        }

        return null;
    }

    static Vector3 FloorStand(Grid grid, GridCell cell, BattleSide side) {
        Vector3 position = GridHelper.GetStandPosition(grid, cell.Row, cell.Column, side);
        position.y += FloorYOffset;
        return position;
    }

    static Vector3 SideShift(Vector3 from, Vector3 to) {
        Vector3 forward = to - from;
        forward.y = 0f;
        if (forward.sqrMagnitude <= 0.0001f) {
            return Vector3.zero;
        }

        return Vector3.Cross(Vector3.up, forward.normalized) * SideOffset;
    }

    static Vector3 InsetToward(Vector3 from, Vector3 to, float inset) {
        Vector3 delta = to - from;
        float length = delta.magnitude;
        if (length <= 0.01f) {
            return to;
        }

        float clamped = Mathf.Min(inset, length * 0.45f);
        return to - delta / length * clamped;
    }

    static void Draw(LineRenderer shaft, LineRenderer head, Vector3 from, Vector3 to) {
        Vector3 tip = InsetToward(from, to, TipInset);
        Vector3 forward = tip - from;
        forward.y = 0f;
        if (forward.sqrMagnitude <= 0.0001f) {
            HideArrow(shaft, head);
            return;
        }

        forward.Normalize();
        Vector3 wingAxis = Vector3.Cross(Vector3.up, forward).normalized;

        shaft.positionCount = 2;
        shaft.SetPosition(0, from);
        shaft.SetPosition(1, tip);

        head.SetPosition(0, tip + wingAxis * HeadWidth - forward * HeadLength);
        head.SetPosition(1, tip);
        head.SetPosition(2, tip - wingAxis * HeadWidth - forward * HeadLength);

        shaft.enabled = true;
        head.enabled = true;
    }

    void Hide() {
        HideArrow(outboundShaft, outboundHead);
        HideArrow(inboundShaft, inboundHead);
    }

    static void HideArrow(LineRenderer shaft, LineRenderer head) {
        if (shaft != null) {
            shaft.enabled = false;
        }

        if (head != null) {
            head.enabled = false;
        }
    }

    LineRenderer CreateShaft(string name) {
        GameObject lineObject = new GameObject(name);
        lineObject.transform.SetParent(transform, false);
        lineObject.transform.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.material = GetSharedMaterial();
        line.widthCurve = new AnimationCurve(
            new Keyframe(0f, StartWidth),
            new Keyframe(1f, EndWidth)
        );
        line.colorGradient = CreateGradient();
        line.numCapVertices = 6;
        line.numCornerVertices = 6;
        line.alignment = LineAlignment.TransformZ;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    LineRenderer CreateHead(string name) {
        GameObject lineObject = new GameObject(name);
        lineObject.transform.SetParent(transform, false);
        lineObject.transform.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 3;
        line.material = GetSharedMaterial();
        line.startWidth = HeadStartWidth;
        line.endWidth = HeadEndWidth;
        line.startColor = ArrowColor;
        line.endColor = ArrowColor;
        line.numCapVertices = 4;
        line.numCornerVertices = 4;
        line.alignment = LineAlignment.TransformZ;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    static Gradient CreateGradient() {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] {
                new GradientColorKey(ArrowColor, 0f),
                new GradientColorKey(ArrowColor, 1f),
            },
            new[] {
                new GradientAlphaKey(ArrowColor.a, 0f),
                new GradientAlphaKey(ArrowColor.a, 1f),
            }
        );
        return gradient;
    }

    static Material GetSharedMaterial() {
        if (sharedMaterial != null) {
            return sharedMaterial;
        }

        Shader shader =
            Shader.Find("Sprites/Default")
            ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Unlit/Color");
        sharedMaterial = new Material(shader);
        if (sharedMaterial.HasProperty("_BaseColor")) {
            sharedMaterial.SetColor("_BaseColor", ArrowColor);
        } else {
            sharedMaterial.color = ArrowColor;
        }

        return sharedMaterial;
    }
}
