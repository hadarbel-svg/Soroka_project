using Soroka.Quest;
using UnityEngine;

/// <summary>
/// Keeps a text or a panel at one place in front of someone's eyes. It stays still while they look around a little,
/// and glides back when it is too far from its place.
/// </summary>
public sealed class TextInView
{
    private const float Arrived = 0.05f;
    private const float GlideSpeed = 4f;

    private readonly Transform text;
    private readonly QuestPlayer player;
    private readonly float distance;
    private readonly float degreesRight;
    private readonly float aboveEyes;
    private readonly float mayLag;
    private bool isGliding;

    /// <param name="degreesRight">Negative: to the left.</param>
    /// <param name="mayLag">How far the text may be from its place before it glides back, in metres.</param>
    public TextInView(Transform text, QuestPlayer player, float distance, float degreesRight, float aboveEyes, float mayLag)
    {
        this.text = text;
        this.player = player;
        this.distance = distance;
        this.degreesRight = degreesRight;
        this.aboveEyes = aboveEyes;
        this.mayLag = mayLag;
    }

    /// <summary>Puts the text at its place at once.</summary>
    public void Place()
    {
        isGliding = false;
        if (!TryGetPlace(out Vector3 head, out Vector3 direction, out Vector3 place)) return;
        MoveTo(place, head, direction);
    }

    /// <summary>Call once per frame while the text is visible.</summary>
    public void Follow()
    {
        if (!TryGetPlace(out Vector3 head, out Vector3 direction, out Vector3 place)) return;

        float away = (place - text.position).magnitude;
        if (away > mayLag) isGliding = true;
        else if (away < Arrived) isGliding = false;
        if (isGliding) MoveTo(Vector3.Lerp(text.position, place, 1f - Mathf.Exp(-GlideSpeed * Time.deltaTime)), head, direction);
    }

    private bool TryGetPlace(out Vector3 head, out Vector3 direction, out Vector3 place)
    {
        bool hasHead = player.TryGetHead(out head, out Vector3 facing);
        direction = Quaternion.AngleAxis(degreesRight, Vector3.up) * facing;
        place = head + direction * distance + Vector3.up * aboveEyes;
        return hasHead;
    }

    private void MoveTo(Vector3 place, Vector3 head, Vector3 direction)
    {
        Vector3 away = Vector3.ProjectOnPlane(place - head, Vector3.up);
        if (away.sqrMagnitude < 0.01f) away = direction;
        text.SetPositionAndRotation(place, Quaternion.LookRotation(away, Vector3.up));
    }
}
