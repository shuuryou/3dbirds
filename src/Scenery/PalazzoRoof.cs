using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// What a <see cref="Palazzo"/> wears on its head: tiles, the chimney, and sometimes a wooden terrace on stilts.
/// </summary>
/// <param name="top">Height of the walls, in meters.</param>
sealed class PalazzoRoof(Stage stage, PalazzoStyle style, float top, List<Perch>? perches)
{
    const float Pitch = 0.36f;              // rise per meter
    const float Eaves = 0.45f;

    static readonly Vector3 Tiles = Hex(0xBE6A45);

    readonly float _half = style.Width / 2;

    public void Build()
    {
        AddRoof();
        AddChimney(new(_half * 0.45f, 0, -style.Depth * 0.4f));
        if (style.HasRoofTerrace) AddTerrace();
    }

    /// <summary>Four sloping sides. Rows of round tiles are only stripes at this distance.</summary>
    void AddRoof()
    {
        float halfDepth = style.Depth / 2;
        float ridge = top + 0.15f + (halfDepth + Eaves) * Pitch;
        float ridgeHalf = MathF.Max(_half - halfDepth, 0.4f);
        stage.Solid.Box(new(0, top - 0.02f, -halfDepth), new(style.Width + 0.35f, 0.26f, style.Depth + 0.35f),
            Palazzo.WhiteStone);

        float y = top + 0.15f;
        var frontLeft = new Vector3(-_half - Eaves, y, Eaves);
        var frontRight = new Vector3(_half + Eaves, y, Eaves);
        var backLeft = new Vector3(-_half - Eaves, y, -style.Depth - Eaves);
        var backRight = new Vector3(_half + Eaves, y, -style.Depth - Eaves);
        var ridgeLeft = new Vector3(-ridgeHalf, ridge, -halfDepth);
        var ridgeRight = new Vector3(ridgeHalf, ridge, -halfDepth);
        TileSlope(frontLeft, frontRight, ridgeRight, ridgeLeft);
        TileSlope(backLeft, frontLeft, ridgeLeft, ridgeLeft);
        TileSlope(frontRight, backRight, ridgeRight, ridgeRight);
        TileSlope(backRight, backLeft, ridgeLeft, ridgeRight);
        stage.Solid.Box(new(0, y - 0.03f, Eaves - 0.04f), new((_half + Eaves) * 2, 0.10f, 0.10f), Tiles * 0.7f);

        if (perches == null) return;
        for (float x = -_half; x <= _half; x += 1.5f)
            AddPerch(new(x, y + 0.03f + 0.1f * Pitch, Eaves - 0.12f));
        AddPerch(new(-ridgeHalf * 0.5f, ridge, -halfDepth));
    }

    void TileSlope(Vector3 left, Vector3 right, Vector3 topRight, Vector3 topLeft)
    {
        int rows = style.IsDetailed ? Math.Max(4, (int)(Vector3.Distance(left, right) / 0.34f)) : 5;
        for (int i = 0; i < rows; i++)
        {
            float from = i / (float)rows;
            float to = (i + 1f) / rows;
            var color = (i % 2 == 0 ? Tiles : Tiles * 0.80f).Jitter(stage.Rng, 0.09f);
            stage.Solid.Quad(Vector3.Lerp(left, right, from), Vector3.Lerp(left, right, to),
                Vector3.Lerp(topLeft, topRight, to), Vector3.Lerp(topLeft, topRight, from), color);
        }
    }

    /// <summary>Wide at the top, to catch the sparks before they reach the neighbors' roof.</summary>
    void AddChimney(Vector3 at)
    {
        var foot = at with { Y = top };
        Vector3 Up(float y) => foot + new Vector3(0, y, 0);
        stage.Solid.Box(Up(1.2f), new(0.62f, 2.6f, 0.62f), style.Plaster * 0.95f);
        stage.Solid.Tube(Up(2.45f), Up(3.35f), 0.34f, 0.72f, 10, style.Plaster * 1.04f);
        stage.Solid.Tube(Up(3.35f), Up(3.50f), 0.76f, 0.76f, 10, Palazzo.WhiteStone);
        stage.Solid.Tube(Up(3.50f), Up(3.72f), 0.50f, 0.30f, 10, Tiles);
        AddPerch(Up(3.72f));
    }

    void AddTerrace()
    {
        var wood = Hex(0x9A7A58);
        const float reach = 1.7f;
        float floor = top + 1.9f;
        var middle = new Vector3(-_half * 0.35f, floor, -style.Depth * 0.42f);
        stage.Solid.Box(middle, new(reach * 2, 0.10f, reach * 1.6f), wood);
        for (float x = -reach; x <= reach + 0.01f; x += reach / 2)
        {
            foreach (float z in new[] { -reach * 0.8f, reach * 0.8f })
                stage.Solid.Tube(middle + new Vector3(x, -1.7f, z), middle + new Vector3(x, 0.95f, z), 0.05f, 0.05f,
                    4, wood);
        }
        foreach (float y in new[] { 0.5f, 0.95f })
        {
            foreach (float z in new[] { -reach * 0.8f, reach * 0.8f })
                stage.Solid.Box(middle + new Vector3(0, y, z), new(reach * 2, 0.07f, 0.06f), wood);
            foreach (float x in new[] { -reach, reach })
                stage.Solid.Box(middle + new Vector3(x, y, 0), new(0.06f, 0.07f, reach * 1.6f), wood);
        }
    }

    void AddPerch(Vector3 local) => perches?.Add(new Perch(stage.Solid.ToWorld(local), Vector3.UnitY));
}
