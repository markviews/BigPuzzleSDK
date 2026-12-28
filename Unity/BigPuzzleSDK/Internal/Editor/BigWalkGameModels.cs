// BigPuzzleSDK: finds Big Walk on this computer, reads the models the SDK components copy, and
// keeps them in memory for the editor previews.
//
// Nothing here is an asset: the models live only in memory and in a cache file under Library/
// (which Unity never exports or commits), so none of the game's files can end up in a
// .puzzlepack or be shared.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigPuzzleSDK.GameAssets {

[InitializeOnLoad]
public static class BigWalkGameModels {
    private const string WindowsSteam = @"C:\Program Files (x86)\Steam";
    private const string DefaultPath = WindowsSteam + @"\steamapps\common\Big Walk\Big Walk_Data\data.unity3d";
    private const string PathPref = "BigPuzzleSDK.GameDataPath";
    private const string AskedKey = "BigPuzzleSDK.AskedForGame";   // per editor session
    private const string CacheMagic = "BPSDK-GM12";

    private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
    private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
    private static bool loaded;

    public static bool Ready => loaded && meshes.Count > 0;
    public static event Action Changed;

    // Every game texture the editor reads: the image sheets, the Game Material's preview textures, then the previews' skins
    private static readonly string[] Textures = AllTextures();
    private static int skinsFrom;            // where the skins' textures start in that list
    private const int SkinSize = 512;        // big enough for a preview, and keeps the cache small

    private static string[] AllTextures() {
        var all = new List<string>(PreviewTable.Sheets);
        foreach (string texture in GameMaterialLooks.Textures()) if (!all.Contains(texture)) all.Add(texture);
        skinsFrom = all.Count;
        foreach (string texture in PreviewSkins.Textures()) if (!all.Contains(texture)) all.Add(texture);
        return all.ToArray();
    }

    private static string CacheFile => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "BigPuzzleSDK", "GameModels.cache"));

    static BigWalkGameModels() {
        EditorApplication.delayCall += LoadOnStartup;
    }

    // Some names are used by more than one game model (e.g. two sizes of counter dial): those are
    // told apart by their vertex count
    internal static Mesh Get(string name, int vertices = -1) {
        if (vertices > 0 && meshes.TryGetValue(name + "#" + vertices, out Mesh exact)) return exact;
        return meshes.TryGetValue(name, out Mesh m) ? m : null;
    }
    internal static Texture2D GetTexture(string name) => textures.TryGetValue(name, out Texture2D t) ? t : null;

    // ---- Loading ----
    // On editor start: the cache if it matches the installed game, else read the game again.
    // With no game and no cache, the Setup window opens (once per editor session).
    private static void LoadOnStartup() {
        string game = Resolve(SavedOrDefaultPath()) ?? AutoDetect();
        if (game != null) {
            if (TryLoadCache(game)) return;
            Rip(game);
            return;
        }
        if (TryLoadCache(null)) return;   // the game moved or isn't installed: an older cache still works
        Clear();
        if (!SessionState.GetBool(AskedKey, false)) {
            SessionState.SetBool(AskedKey, true);
            SetupWindow.Open();
        }
    }

    // The path to show in the Import window: the last one used, else Steam's default
    internal static string SavedOrDefaultPath() {
        string saved = EditorPrefs.GetString(PathPref, "");
        return string.IsNullOrEmpty(saved) ? (AutoDetect() ?? DefaultPath) : saved;
    }
    internal static string DefaultGamePath => AutoDetect() ?? DefaultPath;

    // Looks for the game without asking: each Steam install's own folder and its other libraries (Windows, then
    // Linux), then the install path the game itself wrote to its Player.log (this works whatever launched it,
    // including r2modman / the Thunderstore app, which run the game from the Steam folder). Null if not found.
    internal static string AutoDetect() {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] steamRoots = { WindowsSteam, Path.Combine(home, ".local", "share", "Steam"), Path.Combine(home, ".steam", "steam") };
        foreach (string steam in steamRoots) {
            string found = Resolve(Path.Combine(steam, "steamapps", "common", "Big Walk"));
            if (found != null) return found;
            try {
                string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(vdf)) continue;
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"")) {
                    string lib = m.Groups[1].Value.Replace("\\\\", "\\");
                    found = Resolve(Path.Combine(lib, "steamapps", "common", "Big Walk"));
                    if (found != null) return found;
                }
            } catch { }
        }
        try {
            string log = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "House House", "Big Walk", "Player.log");
            if (File.Exists(log)) {
                using (var fs = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs)) {
                    string line;
                    while ((line = sr.ReadLine()) != null) {
                        const string key = "Loading player data from ";
                        int i = line.IndexOf(key, StringComparison.Ordinal);
                        if (i < 0) continue;
                        string found = Resolve(line.Substring(i + key.Length).Trim().Replace('/', '\\'));
                        if (found != null) return found;
                        break;
                    }
                }
            }
        } catch { }
        return null;
    }

    // data.unity3d from a path to the file itself, the 'Big Walk_Data' folder or the game folder;
    // null if it isn't there
    internal static string Resolve(string path) {
        if (string.IsNullOrWhiteSpace(path)) return null;
        path = path.Trim().Trim('"');
        if (File.Exists(path)) return Path.GetFileName(path).Equals("data.unity3d", StringComparison.OrdinalIgnoreCase) ? path : null;
        if (Directory.Exists(path)) {
            string inData = Path.Combine(path, "data.unity3d");
            if (File.Exists(inData)) return inData;
            string inGame = Path.Combine(path, "Big Walk_Data", "data.unity3d");
            if (File.Exists(inGame)) return inGame;
        }
        return null;
    }

    // Reads the game's models from this path (always, even if the cache is current).
    // False if the path isn't Big Walk's data.unity3d or nothing could be read.
    internal static bool Import(string path) {
        string game = Resolve(path);
        if (game == null) return false;
        EditorPrefs.SetString(PathPref, game);
        return Rip(game) && Ready;
    }

    internal static int ModelCount => meshes.Count;
    internal static int SheetCount => textures.Count;

    // A file dialog for data.unity3d; null if cancelled
    internal static string Browse(string current) {
        string start = "";
        try { start = Path.GetDirectoryName(Resolve(current) ?? current) ?? ""; } catch (Exception) { }
        if (!Directory.Exists(start)) start = Directory.Exists(@"C:\Program Files (x86)\Steam\steamapps\common") ? @"C:\Program Files (x86)\Steam\steamapps\common" : "";
        string picked = EditorUtility.OpenFilePanel("Find Big Walk's data.unity3d (in the 'Big Walk_Data' folder)", start, "unity3d");
        return string.IsNullOrEmpty(picked) ? null : picked;
    }

    private static bool Rip(string game) {
        var started = DateTime.Now;
        var ripped = new List<RippedMesh>();
        var rippedTextures = new List<RippedTexture>();
        var problems = new List<string>();
        try {
            EditorUtility.DisplayProgressBar("Big Puzzle SDK", "Opening Big Walk's data...", 0f);
            using (var assets = new GameAssets(game, (what, p) => EditorUtility.DisplayProgressBar("Big Puzzle SDK", what, p * 0.5f))) {
                int i = 0;
                int steps = PreviewTable.AllMeshes.Length + PreviewTable.AllSlices.Length + Textures.Length;
                foreach (Slice slice in PreviewTable.AllSlices) {
                    i++;
                    EditorUtility.DisplayProgressBar("Big Puzzle SDK", "Reading model " + slice.name, 0.5f + 0.5f * i / steps);
                    try {
                        RippedMesh combined = assets.ReadMesh(slice.source, slice.sourceVertices);
                        if (combined == null || combined.vertexCount != slice.sourceVertices) { problems.Add(slice.name + " (its combined mesh changed)"); continue; }
                        ripped.Add(MeshSlicer.Cut(combined, slice));
                    } catch (GameAssetException ex) {
                        problems.Add(slice.name + ": " + ex.Message);
                    }
                }
                foreach (string texture in Textures) {
                    i++;
                    EditorUtility.DisplayProgressBar("Big Puzzle SDK", "Reading texture " + texture, 0.5f + 0.5f * i / steps);
                    try {
                        RippedTexture t = assets.ReadTexture(texture);
                        if (t == null) { problems.Add(texture + " (texture not in the game any more)"); continue; }
                        if (Array.IndexOf(Textures, texture) >= skinsFrom) Shrink(t, SkinSize);
                        rippedTextures.Add(t);
                    } catch (GameAssetException ex) {
                        problems.Add(texture + ": " + ex.Message);
                    }
                }
                foreach (var (name, vertices) in PreviewTable.AllMeshes) {
                    i++;
                    EditorUtility.DisplayProgressBar("Big Puzzle SDK", "Reading model " + name, 0.5f + 0.5f * i / steps);
                    try {
                        RippedMesh m = assets.ReadMesh(name, vertices);
                        if (m == null) { problems.Add(name + " (not in the game any more)"); continue; }
                        if (m.vertexCount != vertices) problems.Add($"{name} (changed: {m.vertexCount} vertices, expected {vertices})");
                        ripped.Add(m);
                    } catch (GameAssetException ex) {
                        problems.Add(name + ": " + ex.Message);
                    }
                }
            }
        } catch (Exception ex) {
            EditorUtility.ClearProgressBar();
            Debug.LogWarning($"[PuzzleSDK] Could not read Big Walk's models from {game}: {ex.Message}");
            if (!TryLoadCache(null)) Clear();
            return false;
        }
        EditorUtility.ClearProgressBar();

        var info = new FileInfo(game);
        try { WriteCache(info, ripped, rippedTextures); }
        catch (Exception ex) { Debug.LogWarning("[PuzzleSDK] Could not write the game model cache: " + ex.Message); }
        Use(ripped, rippedTextures);
        int wanted = PreviewTable.AllMeshes.Length + PreviewTable.AllSlices.Length;
        Debug.Log($"[PuzzleSDK] Read {ripped.Count} of {wanted} game models and {rippedTextures.Count} of {Textures.Length} textures in {(DateTime.Now - started).TotalSeconds:0.0}s.");
        if (problems.Count > 0) Debug.LogWarning("[PuzzleSDK] Some game models had problems:\n  " + string.Join("\n  ", problems));
        return ripped.Count > 0;
    }

    // ---- Cache (Library/BigPuzzleSDK/GameModels.cache) ----
    // 'game' = the installed data.unity3d to compare against, or null to accept any cache
    private static bool TryLoadCache(string game) {
        string file = CacheFile;
        if (!File.Exists(file)) return false;
        try {
            using (var r = new BinaryReader(File.OpenRead(file))) {
                if (r.ReadString() != CacheMagic) return false;
                long size = r.ReadInt64();
                long time = r.ReadInt64();
                string stamp = r.ReadString();
                if (game != null) {
                    var info = new FileInfo(game);
                    if (info.Length != size || info.LastWriteTimeUtc.Ticks != time) return false;   // the game was updated
                    if (stamp != WantedStamp()) return false;   // the SDK wants other models than the cache has (new previews were added)
                }
                int count = r.ReadInt32();
                var list = new List<RippedMesh>(count);
                for (int i = 0; i < count; i++) list.Add(ReadMesh(r));
                int texCount = r.ReadInt32();
                var texList = new List<RippedTexture>(texCount);
                for (int i = 0; i < texCount; i++) {
                    var t = new RippedTexture { name = r.ReadString(), width = r.ReadInt32(), height = r.ReadInt32(), format = r.ReadInt32(), mipCount = r.ReadInt32() };
                    t.data = r.ReadBytes(r.ReadInt32());
                    texList.Add(t);
                }
                Use(list, texList);
                return true;
            }
        } catch (Exception) {
            return false;
        }
    }

    // Which models and textures the SDK's previews ask for: a cache made for another list is read again from the game
    private static string WantedStamp() {
        var sb = new System.Text.StringBuilder();
        foreach (var (name, vertices) in PreviewTable.AllMeshes) sb.Append(name).Append('#').Append(vertices).Append(';');
        foreach (Slice slice in PreviewTable.AllSlices) sb.Append(slice.name).Append('|').Append(slice.source).Append('|').Append(slice.firstSubMesh).Append(';');
        foreach (string texture in Textures) sb.Append(texture).Append(';');
        using (var md5 = System.Security.Cryptography.MD5.Create())
            return System.BitConverter.ToString(md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(sb.ToString())));
    }

    private static void WriteCache(FileInfo game, List<RippedMesh> list, List<RippedTexture> texList) {
        Directory.CreateDirectory(Path.GetDirectoryName(CacheFile));
        using (var w = new BinaryWriter(File.Create(CacheFile))) {
            w.Write(CacheMagic);
            w.Write(game.Length);
            w.Write(game.LastWriteTimeUtc.Ticks);
            w.Write(WantedStamp());
            w.Write(list.Count);
            foreach (RippedMesh m in list) WriteMesh(w, m);
            w.Write(texList.Count);
            foreach (RippedTexture t in texList) {
                w.Write(t.name); w.Write(t.width); w.Write(t.height); w.Write(t.format); w.Write(t.mipCount);
                w.Write(t.data.Length); w.Write(t.data);
            }
        }
    }

    private static void WriteMesh(BinaryWriter w, RippedMesh m) {
        w.Write(m.name);
        w.Write(m.vertexCount);
        WriteFloats(w, m.positions); WriteFloats(w, m.normals); WriteFloats(w, m.colors); WriteFloats(w, m.uv0);
        w.Write(m.subMeshes.Count);
        foreach (RippedSubMesh s in m.subMeshes) {
            w.Write(s.topology);
            w.Write(s.indices.Length);
            foreach (int i in s.indices) w.Write(i);
        }
    }

    private static RippedMesh ReadMesh(BinaryReader r) {
        var m = new RippedMesh { name = r.ReadString(), vertexCount = r.ReadInt32() };
        m.positions = ReadFloats(r); m.normals = ReadFloats(r); m.colors = ReadFloats(r); m.uv0 = ReadFloats(r);
        int subs = r.ReadInt32();
        for (int s = 0; s < subs; s++) {
            var sub = new RippedSubMesh { topology = r.ReadInt32() };
            sub.indices = new int[r.ReadInt32()];
            for (int i = 0; i < sub.indices.Length; i++) sub.indices[i] = r.ReadInt32();
            m.subMeshes.Add(sub);
        }
        return m;
    }

    private static void WriteFloats(BinaryWriter w, float[] a) {
        w.Write(a == null ? -1 : a.Length);
        if (a != null) foreach (float f in a) w.Write(f);
    }

    private static float[] ReadFloats(BinaryReader r) {
        int n = r.ReadInt32();
        if (n < 0) return null;
        var a = new float[n];
        for (int i = 0; i < n; i++) a[i] = r.ReadSingle();
        return a;
    }

    // ---- Unity meshes (in memory only) ----
    private static void Use(List<RippedMesh> list, List<RippedTexture> texList) {
        Clear(notify: false);
        foreach (RippedMesh m in list.ToArray()) foreach (GamePart part in GamePart.Cuts) {   // parts cut from a bigger mesh, e.g. the brake lever's stand
            if (!part.IsIn(m)) continue;
            try { list.Add(part.Cut(m)); } catch (GameAssetException ex) { Debug.LogWarning("[PuzzleSDK] " + ex.Message); }
        }
        foreach (RippedMesh m in list) {
            try {
                Mesh built = ToUnity(m);
                meshes[m.name + "#" + m.vertexCount] = built;
                if (!meshes.ContainsKey(m.name)) meshes[m.name] = built;
            }
            catch (Exception ex) { Debug.LogWarning($"[PuzzleSDK] Game model '{m.name}' couldn't be built: {ex.Message}"); }
        }
        foreach (RippedTexture t in texList) {
            try { textures[t.name] = ToUnity(t); }
            catch (Exception ex) { Debug.LogWarning($"[PuzzleSDK] Game texture '{t.name}' (format {t.format}) couldn't be loaded: {ex.Message}"); }
        }
        loaded = true;
        Changed?.Invoke();
    }

    private static void Clear(bool notify = true) {
        foreach (Mesh m in meshes.Values) if (m != null) UnityEngine.Object.DestroyImmediate(m);
        meshes.Clear();
        foreach (Texture2D t in textures.Values) if (t != null) UnityEngine.Object.DestroyImmediate(t);
        textures.Clear();
        loaded = false;
        if (notify) Changed?.Invoke();
    }

    // Drops the largest mips until the texture is no wider than 'size' (block compressed textures only)
    private static void Shrink(RippedTexture t, int size) {
        int block = t.format == 10 || t.format == 26 ? 8 : t.format == 12 || t.format == 25 || t.format == 27 ? 16 : 0;   // bytes per 4x4: DXT1, BC4 | DXT5, BC7, BC5
        int skip = 0;
        while (block > 0 && t.mipCount > 1 && t.width > size) {
            skip += Math.Max(1, (t.width + 3) / 4) * Math.Max(1, (t.height + 3) / 4) * block;
            t.width = Math.Max(1, t.width / 2); t.height = Math.Max(1, t.height / 2); t.mipCount--;
        }
        if (skip == 0) return;
        var rest = new byte[t.data.Length - skip];
        Buffer.BlockCopy(t.data, skip, rest, 0, rest.Length);
        t.data = rest;
    }

    // The game's own GPU data (e.g. DXT5) is loaded as is; Unity decodes it
    internal static Texture2D ToUnity(RippedTexture r, bool linear = false) {
        var tex = new Texture2D(r.width, r.height, (TextureFormat)r.format, Math.Max(1, r.mipCount), linear) {
            name = "BigWalk " + r.name, hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear,
        };
        try {
            tex.LoadRawTextureData(r.data);
            tex.Apply(false, true);   // upload, then free the CPU copy
        } catch (Exception) {
            UnityEngine.Object.DestroyImmediate(tex);
            throw;
        }
        return tex;
    }

    internal static Mesh ToUnity(RippedMesh r) {
        var mesh = new Mesh { name = "BigWalk " + r.name, hideFlags = HideFlags.HideAndDontSave };
        int n = r.vertexCount;
        if (n > 65535) mesh.indexFormat = IndexFormat.UInt32;
        var v = new Vector3[n];
        for (int i = 0; i < n; i++) v[i] = new Vector3(r.positions[i * 3], r.positions[i * 3 + 1], r.positions[i * 3 + 2]);
        mesh.vertices = v;
        if (r.colors != null) {
            var c = new Color[n];
            for (int i = 0; i < n; i++) c[i] = new Color(r.colors[i * 4], r.colors[i * 4 + 1], r.colors[i * 4 + 2], r.colors[i * 4 + 3]);
            mesh.colors = c;
        }
        if (r.uv0 != null) {
            var uv = new Vector2[n];
            for (int i = 0; i < n; i++) uv[i] = new Vector2(r.uv0[i * 2], r.uv0[i * 2 + 1]);
            mesh.uv = uv;
        }
        mesh.subMeshCount = r.subMeshes.Count;
        for (int s = 0; s < r.subMeshes.Count; s++) {
            RippedSubMesh sub = r.subMeshes[s];
            MeshTopology topology = sub.topology == 0 ? MeshTopology.Triangles : (MeshTopology)sub.topology;
            mesh.SetIndices(sub.indices, topology, s, false);
        }
        if (r.normals != null) {
            var nr = new Vector3[n];
            for (int i = 0; i < n; i++) nr[i] = new Vector3(r.normals[i * 3], r.normals[i * 3 + 1], r.normals[i * 3 + 2]);
            mesh.normals = nr;
        } else {
            mesh.RecalculateNormals();
        }
        mesh.RecalculateBounds();
        return mesh;
    }
}

} // namespace BigPuzzleSDK.GameAssets
