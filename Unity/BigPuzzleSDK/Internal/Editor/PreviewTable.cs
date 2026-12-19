// BigPuzzleSDK: the shapes the editor previews are built from (the data is in
// PreviewTable.Generated.cs). Plain C#, no UnityEngine.
namespace BigPuzzleSDK.GameAssets {

internal enum Kind { VertexColor, Glass, Screen, Plain, PegTileFace, RedTint, Cannonball, Tinted, CorpseHead, CorpseTorso, CorpseLegs, CorpseEye, KeyTinted, Rock }

internal struct V3 { public float x, y, z; public V3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } }
internal struct Q { public float x, y, z, w; public Q(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }

internal sealed class Part {
    public readonly string mesh;      // a game mesh name, or "#cube" (Unity's cube) / "#text" (a text preview)
    public readonly int vertices;
    public readonly V3 position;
    public readonly Q rotation;
    public readonly V3 scale;
    public readonly Kind[] kinds;   // one per submesh
    public Part(string mesh, int vertices, V3 position, Q rotation, V3 scale, Kind[] kinds) {
        this.mesh = mesh; this.vertices = vertices; this.position = position; this.rotation = rotation; this.scale = scale; this.kinds = kinds;
    }
}

internal sealed class Template {
    public readonly string label;    // e.g. "PuzzleButton", "PuzzleLight Tube"
    public readonly V3 worldScale;   // the vanilla object's size; the mod keeps it whatever the creator's scale
    public readonly Part[] parts;
    public Template(string label, V3 worldScale, Part[] parts) { this.label = label; this.worldScale = worldScale; this.parts = parts; }
}

// A mesh the game merged into a scene's combined mesh, cut back out by the ripper
internal sealed class Slice {
    public readonly string name;          // the name the previews ask for
    public readonly string source;        // the combined mesh
    public readonly int sourceVertices;   // to pick the right one if several share the name
    public readonly int firstSubMesh, subMeshCount;
    public readonly float[] toLocal;      // 3 rows of 4: world space -> the object's own space
    public Slice(string name, string source, int sourceVertices, int firstSubMesh, int subMeshCount, float[] toLocal) {
        this.name = name; this.source = source; this.sourceVertices = sourceVertices;
        this.firstSubMesh = firstSubMesh; this.subMeshCount = subMeshCount; this.toLocal = toLocal;
    }
}

// One picture on a peg tile: a cell of one of the game's image sheets
internal struct TileCell {
    public string texture;   // a game texture name, or null for the creator's custom sheet
    public int columns, rows, x, y;   // x, y count from the top-left cell
}

internal static partial class PreviewTable {
    internal static Template Find(string label) {
        foreach (Template t in Templates) if (t.label == label) return t;
        if (label.StartsWith("PuzzleVanillaObject ")) { foreach (Template t in ObjectTemplates) if (t.label == label) return t; return null; }
        if (label.StartsWith("PuzzlePaintSwatch Tile")) return FindSwatch(label);
        if (label == "PuzzleBuoyLight Red") return RedBuoy();
        if (label == "PuzzleMapMarker") return MapMarker;
        if (label.EndsWith(" Camo")) return Find(label.Substring(0, label.Length - " Camo".Length));   // same model, camouflage material (see GamePreviews.Build)
        if (label.EndsWith(" NoLockOpener")) {   // the Gourd Parcel Goal with Win On Insert off: the game hides its red lock opener
            Template full = Find(label.Substring(0, label.Length - " NoLockOpener".Length));
            if (full == null) return null;
            var kept = new System.Collections.Generic.List<Part>();
            foreach (Part part in full.parts) if (part.mesh != "GourdParcel_LockOpener") kept.Add(part);
            return new Template(label, full.worldScale, kept.ToArray());
        }
        if (label.EndsWith(" NoBase")) return WithoutBase(Find(label.Substring(0, label.Length - " NoBase".Length)));
        return null;
    }

    // Every model the previews need, the plain objects' too
    internal static (string, int)[] AllMeshes {
        get { return System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Concat(Meshes, ObjectMeshes))); }
    }

    // The map room's upright gourd (the marker's first state)
    private static readonly Template MapMarker = new Template("PuzzleMapMarker", new V3(1f, 1f, 1f), new Part[] {
        new Part("gourd_locked", 926, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),
    });

    // The buoy light without its pedestal: just the buoy, at the object's own position
    private static Template WithoutBase(Template full) {
        if (full == null) return null;
        var parts = new System.Collections.Generic.List<Part>();
        foreach (Part p in full.parts)
            if (p.mesh == "buoy") parts.Add(new Part(p.mesh, p.vertices, new V3(0f, 0f, 0f), p.rotation, p.scale, p.kinds));
        return new Template(full.label + " NoBase", full.worldScale, parts.ToArray());
    }

    // The red buoy: the orange one with the buoy itself tinted red (the pedestal stays as it is)
    private static Template RedBuoy() {
        Template baseT = null;
        foreach (Template t in Templates) if (t.label == "PuzzleBuoyLight") baseT = t;
        if (baseT == null) return null;
        var parts = new Part[baseT.parts.Length];
        for (int i = 0; i < parts.Length; i++) {
            Part p = baseT.parts[i];
            if (p.mesh != "buoy") { parts[i] = p; continue; }
            var kinds = new Kind[p.kinds.Length];
            for (int k = 0; k < kinds.Length; k++) kinds[k] = Kind.RedTint;
            parts[i] = new Part(p.mesh, p.vertices, p.position, p.rotation, p.scale, kinds);
        }
        return new Template("PuzzleBuoyLight Red", baseT.worldScale, parts);
    }

    // The game's image sheets (from the Ctrl+F3 dump)
    internal static readonly string[] Sheets = { "pegtileatlas", "goodbyeatlas", "pegtileatlas_b", "Cannonball_BaseColor" };   // (the last is the cannonball's skin, not a tile sheet)
    private static readonly int[] SheetGrid = { 6, 3, 6, 1 };

    // Which cell a peg tile shows for an image set and image number; false = no picture (blank)
    internal static bool CellFor(string set, int image, out TileCell cell, int grid = 4) {
        cell = default;
        if (set.StartsWith("Custom")) {   // the creator's sheet (grid x grid): image 0 is the top-left cell, then image N is cell N
            grid = grid < 4 ? 4 : grid > 6 ? 6 : grid;
            int n = image > 0 && image < grid * grid ? image : 0;
            cell = new TileCell { texture = null, columns = grid, rows = grid, x = n % grid, y = n / grid };
            return true;
        }
        if (image <= 0) return false;
        int sheet, x, y;
        int i = image - 1;
        switch (set) {
            case "A": if (image > 9) return false; sheet = 0; x = i % 3; y = i / 3; break;
            case "B": if (image > 9) return false; sheet = 0; x = 3 + i % 3; y = i / 3; break;
            case "C": if (image > 9) return false; sheet = 2; x = i % 3; y = i / 3; break;
            case "D": if (image > 9) return false; sheet = 0; x = 3 + i % 3; y = 3 + i / 3; break;
            case "Scout": if (image > 12) return false; sheet = 0; x = image <= 6 ? 3 : 4; y = 0; break;
            case "Circle": if (image > 9) return false; sheet = 1; x = i % 3; y = i / 3; break;
            case "Pontiff":   // 36 images: four blocks of 3 x 3 (A top left, B top right, C bottom left, D bottom right)
                if (image > 36) return false;
                sheet = 2;
                { int block = i / 9, j = i % 9; x = block % 2 * 3 + j % 3; y = block / 2 * 3 + j / 3; }
                break;
            case "LargeA":
                if (image > 18) return false;
                sheet = 0;
                if (image <= 9) { x = i % 3; y = i / 3; } else { int j = image - 10; x = 3 + j % 3; y = j / 3; }
                break;
            default: return false;   // Camo and anything unknown: plain tile
        }
        cell = new TileCell { texture = Sheets[sheet], columns = SheetGrid[sheet], rows = SheetGrid[sheet], x = x, y = y };
        return true;
    }
}

} // namespace BigPuzzleSDK.GameAssets