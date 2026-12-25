using UnityEngine;
using UnityEngine.Rendering;

public class IntentPreviewArrowController : MonoBehaviour {
    const int ShaftSegments = 24;
    const float ChestHeight = 0.85f;
    const float ArcMin = 0.45f;
    const float ArcMax = 2.8f;
    const float ArcPerMeter = 0.22f;
    const float HeadArcSpan = 0.08f;
    const float HeadLength = 0.45f;
    const float HeadWidth = 0.28f;
    const float StartWidth = 0.11f;
    const float EndWidth = 0.035f;
    const float TargetCharacterInset = 0.95f;
    const float TargetCellInset = 0.25f;

    static readonly Color StartColor = new(1f, 0.78f, 0.15f, 0.92f);
    static readonly Color EndColor = new(1f, 0.95f, 0.35f, 1f);

    static Material sharedMaterial;

    LineRenderer shaft;
    LineRenderer head;

    bool active;
    Vector3 arcFrom;
    Vector3 arcTo;
    float arcHeight;

    void Awake() {
        shaft = CreateShaft();
        head = CreateHead();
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

    void LateUpdate() {
        if (!active || head == null || !head.enabled) {
            return;
        }

        UpdateHeadBillboard();
    }

    void OnTimelineHoverChanged(Intent intent) {
        if (!TryGetEndpoints(intent, out Vector3 from, out Vector3 to, out bool targetHasCharacter)) {
            Hide();
            return;
        }

        Show(from, to, targetHasCharacter);
    }

    static bool TryGetEndpoints(
        Intent intent,
        out Vector3 from,
        out Vector3 to,
        out bool targetHasCharacter
    ) {
        from = default;
        to = default;
        targetHasCharacter = false;
        if (intent == null || intent.Actor == null || intent.Destination == null) {
            return false;
        }

        if (intent.Action != IntentAction.Attack && intent.Action != IntentAction.Move) {
            return false;
        }

        GridCell actorCell = OccupiedByHelper.FindCell(
            BattleSession.Occupants(intent.IsEnemy),
            intent.Actor
        );
        if (actorCell == null) {
            return false;
        }

        CharacterController[] views = FindObjectsByType<CharacterController>(
            FindObjectsSortMode.None
        );

        Grid actorGrid = intent.IsEnemy ? BattleSession.EnemyGrid : BattleSession.AllyGrid;
        CharacterController actorView = FindCharacterView.Find(views, intent.Actor, intent.IsEnemy);
        from = GetChestAnchor(actorView, actorGrid, actorCell, intent.IsEnemy);

        bool targetIsEnemy =
            intent.Action == IntentAction.Move ? intent.IsEnemy : !intent.IsEnemy;
        Grid targetGrid = targetIsEnemy ? BattleSession.EnemyGrid : BattleSession.AllyGrid;
        CharacterController targetView = null;
        if (intent.Action == IntentAction.Attack) {
            Character[,] opposing = BattleSession.Occupants(!intent.IsEnemy);
            Character target =
                intent.Target
                ?? OccupiedByHelper.Get(
                    opposing,
                    intent.Destination.Row,
                    intent.Destination.Column
                );
            targetView = FindCharacterView.Find(views, target, targetIsEnemy);
        }

        to = GetChestAnchor(targetView, targetGrid, intent.Destination, targetIsEnemy);
        targetHasCharacter = targetView != null;
        return (to - from).sqrMagnitude > 0.01f;
    }

    static Vector3 GetChestAnchor(
        CharacterController view,
        Grid grid,
        GridCell cell,
        bool isEnemy
    ) {
        if (view != null) {
            return view.transform.position + Vector3.up * ChestHeight;
        }

        Vector3 position = GridHelper.GetStandPosition(grid, cell.Row, cell.Column, isEnemy);
        position.y += ChestHeight;
        return position;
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

    void Show(Vector3 from, Vector3 to, bool targetHasCharacter) {
        float targetInset = targetHasCharacter ? TargetCharacterInset : TargetCellInset;
        arcFrom = from;
        arcTo = InsetToward(from, to, targetInset);

        float horizontal = Vector2.Distance(
            new Vector2(arcFrom.x, arcFrom.z),
            new Vector2(arcTo.x, arcTo.z)
        );
        arcHeight = Mathf.Clamp(horizontal * ArcPerMeter, ArcMin, ArcMax);

        int pointCount = ShaftSegments + 1;
        shaft.positionCount = pointCount;
        float shaftEnd = 1f - HeadArcSpan;
        for (int i = 0; i < pointCount; i++) {
            float t = shaftEnd * i / ShaftSegments;
            shaft.SetPosition(i, SampleArc(arcFrom, arcTo, t, arcHeight));
        }

        shaft.enabled = true;
        head.enabled = true;
        active = true;
        UpdateHeadBillboard();
    }

    void UpdateHeadBillboard() {
        Camera cam = Camera.main;
        if (cam == null) {
            return;
        }

        float shaftEnd = 1f - HeadArcSpan;
        Vector3 tip = SampleArc(arcFrom, arcTo, 1f, arcHeight);
        Vector3 approach = tip - SampleArc(arcFrom, arcTo, Mathf.Max(0f, shaftEnd - 0.06f), arcHeight);
        if (approach.sqrMagnitude < 0.0001f) {
            approach = arcTo - arcFrom;
        }

        approach.Normalize();
        Vector3 viewDir = tip - cam.transform.position;
        if (viewDir.sqrMagnitude < 0.0001f) {
            return;
        }

        viewDir.Normalize();
        Vector3 forward = Vector3.ProjectOnPlane(approach, viewDir);
        if (forward.sqrMagnitude < 0.0001f) {
            forward = Vector3.ProjectOnPlane(Vector3.up, viewDir);
        }

        forward.Normalize();
        Vector3 wingAxis = Vector3.Cross(viewDir, forward).normalized;

        head.SetPosition(0, tip + wingAxis * HeadWidth - forward * HeadLength);
        head.SetPosition(1, tip);
        head.SetPosition(2, tip - wingAxis * HeadWidth - forward * HeadLength);
    }

    static Vector3 SampleArc(Vector3 from, Vector3 to, float t, float arcHeight) {
        Vector3 point = Vector3.Lerp(from, to, t);
        point.y += arcHeight * 4f * t * (1f - t);
        return point;
    }

    void Hide() {
        active = false;
        if (shaft != null) {
            shaft.enabled = false;
        }

        if (head != null) {
            head.enabled = false;
        }
    }

    LineRenderer CreateShaft() {
        GameObject lineObject = new GameObject("IntentPreviewArrowShaft");
        lineObject.transform.SetParent(transform, false);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.material = GetSharedMaterial();
        line.widthCurve = new AnimationCurve(
            new Keyframe(0f, StartWidth),
            new Keyframe(1f, EndWidth)
        );
        line.colorGradient = CreateGradient();
        line.numCapVertices = 6;
        line.numCornerVertices = 6;
        line.alignment = LineAlignment.View;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    LineRenderer CreateHead() {
        GameObject lineObject = new GameObject("IntentPreviewArrowHead");
        lineObject.transform.SetParent(transform, false);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 3;
        line.material = GetSharedMaterial();
        line.startWidth = EndWidth * 1.8f;
        line.endWidth = 0.008f;
        line.startColor = EndColor;
        line.endColor = EndColor;
        line.numCapVertices = 4;
        line.numCornerVertices = 4;
        line.alignment = LineAlignment.View;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    static Gradient CreateGradient() {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] {
                new GradientColorKey(StartColor, 0f),
                new GradientColorKey(EndColor, 1f),
            },
            new[] {
                new GradientAlphaKey(StartColor.a, 0f),
                new GradientAlphaKey(EndColor.a, 1f),
            }
        );
        return gradient;
    }

    static Material GetSharedMaterial() {
        if (sharedMaterial != null) {
            return sharedMaterial;
        }

        Shader shader =
            Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Sprites/Default")
            ?? Shader.Find("Unlit/Color");
        sharedMaterial = new Material(shader);
        if (sharedMaterial.HasProperty("_BaseColor")) {
            sharedMaterial.SetColor("_BaseColor", Color.white);
        } else {
            sharedMaterial.color = Color.white;
        }

        return sharedMaterial;
    }
}