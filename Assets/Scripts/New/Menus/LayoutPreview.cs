using System.Collections.Generic;
using Soroka.Core;
using UnityEngine;

/// <summary>
/// A small map of a saved layout, seen from above, next to the list of layouts. For a layout of this room it also shows
/// the scanned floor, the real furniture and where the person stands. The sizes are true to scale, except for very small objects.
/// </summary>
public sealed class LayoutPreview
{
    private const float Edge = 24f;
    private const float MapTop = 92f;
    private const float LegendHeight = 68f;
    private const float SmallestObject = 12f;

    private static readonly Color Virus = new Color32(0xFF, 0x6B, 0x6B, 255);
    private static readonly Color Chair = new Color32(0x8A, 0xB4, 0xF8, 255);
    private static readonly Color Obstacle = new Color32(0xFF, 0x9F, 0x5A, 255);

    private readonly ObjectSpawner spawner;
    private readonly MenuPage page;
    private readonly float width;
    private readonly float height;
    private SavedLayout shown;

    /// <param name="page">An empty part of a menu, of this size.</param>
    public LayoutPreview(ObjectSpawner spawner, MenuPage page, float width, float height)
    {
        this.spawner = spawner;
        this.page = page;
        this.width = width;
        this.height = height;
        page.Card(0f, 0f, width, height, "Preview");
        page.Text(Edge, 66f, width - 2 * Edge, 80f, "Point at a layout to see it here.", 22f, MenuLook.Muted);
    }

    /// <param name="room">Null for a layout from another room: then only its objects are shown.</param>
    /// <param name="person">Where the person stands. Null when that is not known.</param>
    public void Show(SavedLayout layout, RoomShape room, StartPlace? person)
    {
        if (layout == shown) return;
        shown = layout;
        page.Clear();
        page.Card(0f, 0f, width, height, layout.Name);

        List<EnvironmentObject> objects = layout.environment.objects;
        string order = layout.Order.Matters ? "Coin order: " + layout.Order.Describe(layout.environment) : "Coins in any order";
        page.Text(Edge, 54f, width - 2 * Edge, 30f, order, 19f, MenuLook.Muted);

        DrawMap(objects, room, person);
        DrawLegend(objects, room != null && person.HasValue);
    }

    private void DrawMap(List<EnvironmentObject> objects, RoomShape room, StartPlace? person)
    {
        var points = new List<Vector2>();
        foreach (EnvironmentObject o in objects)
        {
            Vector2 half = Vector2.one * ReachOf(o);
            points.Add(FromAbove(o.position) - half);
            points.Add(FromAbove(o.position) + half);
        }
        if (room != null)
        {
            foreach (Vector2[] floor in room.Floors) points.AddRange(floor);
        }

        var area = new Vector2(width - 2 * Edge, height - MapTop - LegendHeight - 20f);
        var map = new MapView(points, person?.Facing ?? Vector2.up, area);

        if (room != null)
        {
            foreach (Vector2[] item in room.Furniture) Outline(map, item, MenuLook.Shadow, 2f);
            foreach (Vector2[] floor in room.Floors) Outline(map, floor, MenuLook.Ink, 3f);
        }
        // Chairs are the largest, so they are drawn first and cannot hide a coin.
        foreach (EnvironmentObject o in objects) if (o.type == RehabObjectType.Chair) DrawObject(map, o);
        foreach (EnvironmentObject o in objects) if (o.type != RehabObjectType.Chair) DrawObject(map, o);
        if (room != null && person.HasValue) DrawPerson(map, person.Value);
    }

    private void DrawObject(MapView map, EnvironmentObject o)
    {
        Vector2 middle = OnPage(map, FromAbove(o.position));
        float size = Mathf.Max(SmallestObject, 2f * spawner.FootprintOf(o.type, o.size) * map.UnitsPerMetre);
        switch (o.type)
        {
            case RehabObjectType.Chair:
                // The footprint is the circle around the chair, so its square is smaller.
                page.Rectangle(middle, Vector2.one * (size * 0.7f), map.TurnOf(FromAbove(o.rotation * Vector3.forward)), Chair);
                break;
            case RehabObjectType.MovingObstacle:
                Vector2 half = FromAbove(o.rotation * Vector3.right) * (spawner.ObstacleLine / 2f);
                page.Line(OnPage(map, FromAbove(o.position) - half), OnPage(map, FromAbove(o.position) + half), 3f, Obstacle);
                page.Circle(middle, size, Obstacle);
                break;
            default:
                page.Circle(middle, size, o.type == RehabObjectType.Coin ? MenuLook.Warning : Virus);
                break;
        }
    }

    /// <summary>A dot with a short line to where the person looks.</summary>
    private void DrawPerson(MapView map, StartPlace person)
    {
        var place = new Vector2(person.Head.x, person.Head.z);
        Vector2 middle = OnPage(map, place);
        page.Line(middle, OnPage(map, place + person.Facing.normalized * (22f / map.UnitsPerMetre)), 5f, MenuLook.Accent);
        page.Circle(middle, 18f, MenuLook.Accent);
    }

    private void DrawLegend(List<EnvironmentObject> objects, bool hasPerson)
    {
        int place = 0;
        Add(RehabObjectType.Coin, "Coin", MenuLook.Warning);
        Add(RehabObjectType.Virus, "Virus", Virus);
        Add(RehabObjectType.Chair, "Chair", Chair);
        Add(RehabObjectType.MovingObstacle, "Moving", Obstacle);
        if (hasPerson) Entry("You", MenuLook.Accent);

        void Add(RehabObjectType type, string name, Color color)
        {
            if (objects.Exists(o => o.type == type)) Entry(name, color);
        }

        void Entry(string name, Color color)
        {
            const int perRow = 3;
            float x = Edge + place % perRow * ((width - 2 * Edge) / perRow);
            float y = height - LegendHeight - 8f + place / perRow * 32f;
            page.Circle(new Vector2(x + 8f, y + 14f), 14f, color);
            page.Text(x + 24f, y, 92f, 28f, name, 18f, MenuLook.Ink, false, TMPro.TextAlignmentOptions.Left);
            place++;
        }
    }

    private void Outline(MapView map, Vector2[] corners, Color color, float thickness)
    {
        for (int i = 0; i < corners.Length; i++)
        {
            page.Line(OnPage(map, corners[i]), OnPage(map, corners[(i + 1) % corners.Length]), thickness, color);
        }
    }

    private float ReachOf(EnvironmentObject o)
        => spawner.FootprintOf(o.type, o.size) + (o.type == RehabObjectType.MovingObstacle ? spawner.ObstacleLine / 2f : 0f);

    private static Vector2 OnPage(MapView map, Vector2 point) => map.ToMap(point) + new Vector2(Edge, MapTop);

    private static Vector2 FromAbove(Vector3 v) => new Vector2(v.x, v.z);
}
