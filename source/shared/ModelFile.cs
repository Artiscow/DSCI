using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace CustomItems.Shared
{
    /// Reads 3D models: GLB, glTF and VRM (all one format), OBJ and STL. Used by the mod and by Custom Item Maker, so
    /// it knows neither Unity nor WPF. Everything is brought to glTF's axes: metres, Y up, front towards +Z, right-handed,
    /// texture V down. Rigged models are taken in the pose they were saved in; animations are ignored.
    public class ModelFile
    {
        public class Part { public float[] Pos, Nrm, Uv; public int[] Tri; public Mat Mat; }

        public class Mat
        {
            public string Name = "";
            public float R = .8f, G = .8f, B = .8f, A = 1;     // sRGB
            public byte[] Image, Normal;                       // PNG or JPG files
            public bool Cutout, TwoSided;
            public float Metallic, Smooth = .35f;
        }

        public readonly List<Part> Parts = new List<Part>();
        public string Note;                                    // something was left out
        public int Triangles => Parts.Sum(p => p.Tri.Length / 3);
        public static readonly string[] Types = { ".glb", ".vrm", ".gltf", ".obj", ".stl" };

        public static ModelFile Load(string path, Func<string, object> parseJson)
        {
            var m = new ModelFile();
            string ext = Path.GetExtension(path).ToLowerInvariant();
            try
            {
                if (ext == ".glb" || ext == ".vrm" || ext == ".gltf") new Gltf(m, path, parseJson).Read();
                else if (ext == ".obj") m.ReadObj(path);
                else if (ext == ".stl") m.ReadStl(File.ReadAllBytes(path));
                else throw new ModelException("this kind of 3D file is not supported. Export it as GLB, for example from Blender");
            }
            catch (Exception ex) when (!(ex is ModelException) && !(ex is IOException) && !(ex is UnauthorizedAccessException) && !(ex is OutOfMemoryException))
            {
                throw new ModelException("the 3D file is damaged or not what its name says");
            }
            m.Parts.RemoveAll(p => p.Tri.Length == 0);
            if (m.Parts.Count == 0) throw new ModelException("there is no 3D shape in this file");
            foreach (Part p in m.Parts)
            {
                foreach (int i in p.Tri) if (i < 0 || i * 3 + 2 >= p.Pos.Length) throw new ModelException("the 3D file is damaged");
                for (int i = 0; i < p.Pos.Length; i++) if (float.IsNaN(p.Pos[i]) || float.IsInfinity(p.Pos[i])) p.Pos[i] = 0;
                if (p.Uv == null) p.Uv = new float[p.Pos.Length / 3 * 2];
                if (p.Nrm == null) p.Nrm = Normals(p);
            }
            return m;
        }

        /// Turns, scales and stands the model on the ground with its middle at 0. Returns its size: width, height, depth.
        public double[] Place(double height, double turn, double tilt, double maxWidth)
        {
            double cy = Math.Cos(turn * Math.PI / 180), sy = Math.Sin(turn * Math.PI / 180), cx = Math.Cos(tilt * Math.PI / 180), sx = Math.Sin(tilt * Math.PI / 180);
            double[] lo = { 1e30, 1e30, 1e30 }, hi = { -1e30, -1e30, -1e30 };
            void Rotate(float[] a, bool bounds)
            {
                for (int i = 0; i + 2 < a.Length; i += 3)
                {
                    double x = a[i], y = a[i + 1] * cx - a[i + 2] * sx, z = a[i + 1] * sx + a[i + 2] * cx;
                    a[i] = (float)(x * cy + z * sy); a[i + 1] = (float)y; a[i + 2] = (float)(z * cy - x * sy);
                    if (bounds) for (int k = 0; k < 3; k++) { lo[k] = Math.Min(lo[k], a[i + k]); hi[k] = Math.Max(hi[k], a[i + k]); }
                }
            }
            foreach (Part p in Parts) { Rotate(p.Pos, true); Rotate(p.Nrm, false); }
            double w = hi[0] - lo[0], h = hi[1] - lo[1], d = hi[2] - lo[2];
            if (Math.Max(w, Math.Max(h, d)) < 1e-9) throw new ModelException("there is no 3D shape in this file");
            double s = height / Math.Max(h, 1e-9);
            if (Math.Max(w, d) * s > maxWidth) s = maxWidth / Math.Max(w, d);
            double mx = (lo[0] + hi[0]) / 2, mz = (lo[2] + hi[2]) / 2;
            foreach (Part p in Parts)
                for (int i = 0; i + 2 < p.Pos.Length; i += 3)
                {
                    p.Pos[i] = (float)((p.Pos[i] - mx) * s); p.Pos[i + 1] = (float)((p.Pos[i + 1] - lo[1]) * s); p.Pos[i + 2] = (float)((p.Pos[i + 2] - mz) * s);
                }
            return new[] { w * s, h * s, d * s };
        }

        private static float[] Normals(Part p)
        {
            var n = new float[p.Pos.Length];
            for (int i = 0; i + 2 < p.Tri.Length; i += 3)
            {
                int a = p.Tri[i] * 3, b = p.Tri[i + 1] * 3, c = p.Tri[i + 2] * 3;
                double ux = p.Pos[b] - p.Pos[a], uy = p.Pos[b + 1] - p.Pos[a + 1], uz = p.Pos[b + 2] - p.Pos[a + 2];
                double vx = p.Pos[c] - p.Pos[a], vy = p.Pos[c + 1] - p.Pos[a + 1], vz = p.Pos[c + 2] - p.Pos[a + 2];
                double x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx;
                double len = Math.Sqrt(x * x + y * y + z * z);
                if (len < 1e-30) continue;
                len = Math.Sqrt(len);   // larger faces count for more
                foreach (int k in new[] { a, b, c }) { n[k] += (float)(x / len); n[k + 1] += (float)(y / len); n[k + 2] += (float)(z / len); }
            }
            Unit(n);
            return n;
        }

        private static void Unit(float[] n)
        {
            for (int i = 0; i + 2 < n.Length; i += 3)
            {
                double l = Math.Sqrt((double)n[i] * n[i] + (double)n[i + 1] * n[i + 1] + (double)n[i + 2] * n[i + 2]);
                if (l > 1e-20) { n[i] = (float)(n[i] / l); n[i + 1] = (float)(n[i + 1] / l); n[i + 2] = (float)(n[i + 2] / l); }
                else { n[i] = 0; n[i + 1] = 1; n[i + 2] = 0; }
            }
        }

        private static bool Readable(byte[] b) => b != null && b.Length > 8 && (b[0] == 0x89 && b[1] == 0x50 || b[0] == 0xFF && b[1] == 0xD8);

        // ---- OBJ and STL

        private static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        private void ReadObj(string path)
        {
            List<float> v = new List<float>(), vt = new List<float>(), vn = new List<float>();
            var mats = new Dictionary<string, Mat>();
            var open = new Dictionary<Mat, Build>();
            Mat mat = new Mat();
            foreach (string raw in File.ReadLines(path))
            {
                string[] w = raw.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (w.Length < 2) continue;
                switch (w[0])
                {
                    case "v": for (int k = 1; k < 4; k++) v.Add(F(w[k])); break;
                    case "vt": vt.Add(F(w[1])); vt.Add(w.Length > 2 ? 1 - F(w[2]) : 0); break;
                    case "vn": for (int k = 1; k < 4; k++) vn.Add(F(w[k])); break;
                    case "mtllib": ReadMtl(Path.Combine(Path.GetDirectoryName(path), raw.Trim().Substring(6).Trim()), mats); break;
                    case "usemtl":
                        string name = raw.Trim().Substring(6).Trim();
                        if (!mats.TryGetValue(name, out mat)) mats[name] = mat = new Mat { Name = name };
                        break;
                    case "f":
                        if (!open.TryGetValue(mat, out Build b)) open[mat] = b = new Build();
                        int first = -1, last = -1;
                        for (int k = 1; k < w.Length; k++)
                        {
                            string[] c = w[k].Split('/');
                            int Index(int slot, int size) { if (slot >= c.Length || c[slot].Length == 0) return -1; int n = int.Parse(c[slot], CultureInfo.InvariantCulture); return n < 0 ? size + n : n - 1; }
                            int at = b.Vertex(v, vt, vn, Index(0, v.Count / 3), Index(1, vt.Count / 2), Index(2, vn.Count / 3));
                            if (k > 2) { b.Tri.Add(first); b.Tri.Add(last); b.Tri.Add(at); }
                            if (k == 1) first = at;
                            last = at;
                        }
                        break;
                }
            }
            foreach (var kv in open) Parts.Add(new Part { Mat = kv.Key, Pos = kv.Value.Pos.ToArray(), Uv = kv.Value.Uv.ToArray(), Nrm = kv.Value.AllNormals ? kv.Value.Nrm.ToArray() : null, Tri = kv.Value.Tri.ToArray() });
        }

        private class Build
        {
            public readonly List<float> Pos = new List<float>(), Uv = new List<float>(), Nrm = new List<float>();
            public readonly List<int> Tri = new List<int>();
            public bool AllNormals = true;
            private readonly Dictionary<ValueTuple<int, int, int>, int> seen = new Dictionary<ValueTuple<int, int, int>, int>();
            public int Vertex(List<float> v, List<float> vt, List<float> vn, int p, int t, int n)
            {
                if (seen.TryGetValue((p, t, n), out int at)) return at;
                at = Pos.Count / 3;
                for (int k = 0; k < 3; k++) { Pos.Add(v[p * 3 + k]); Nrm.Add(n >= 0 ? vn[n * 3 + k] : 0); }
                for (int k = 0; k < 2; k++) Uv.Add(t >= 0 ? vt[t * 2 + k] : 0);
                if (n < 0) AllNormals = false;
                return seen[(p, t, n)] = at;
            }
        }

        private void ReadMtl(string path, Dictionary<string, Mat> mats)
        {
            if (!File.Exists(path)) { Note = "Its material file (" + Path.GetFileName(path) + ") was not found next to it, so it has no colours."; return; }
            Mat m = null;
            foreach (string raw in File.ReadLines(path))
            {
                string line = raw.Trim();
                string[] w = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (w.Length < 2) continue;
                if (w[0] == "newmtl") mats[line.Substring(6).Trim()] = m = new Mat { Name = line.Substring(6).Trim() };
                else if (m == null) continue;
                else if (w[0] == "Kd" && w.Length > 3) { m.R = F(w[1]); m.G = F(w[2]); m.B = F(w[3]); }
                else if (w[0] == "map_Kd")
                {
                    string rest = line.Substring(6).Trim(), dir = Path.GetDirectoryName(path);
                    string file = new[] { rest, w[w.Length - 1] }.SelectMany(f => new[] { Path.Combine(dir, f), Path.Combine(dir, Path.GetFileName(f.Replace('\\', '/'))) }).FirstOrDefault(File.Exists);
                    byte[] image = file != null ? File.ReadAllBytes(file) : null;
                    if (Readable(image)) { m.Image = image; m.R = m.G = m.B = 1; }
                    else Note = "Its texture " + Path.GetFileName(rest) + (file == null ? " was not found next to it." : " is not a PNG or JPG, so it was left out.");
                }
            }
        }

        private void ReadStl(byte[] b)
        {
            var pos = new List<float>();
            // Printing models have Z up. A binary file says how many triangles it has, which tells it from a text one.
            void Add(float x, float y, float z) { pos.Add(x); pos.Add(z); pos.Add(-y); }
            if (b.Length >= 84 && b.Length >= 84 + 50L * BitConverter.ToUInt32(b, 80) && BitConverter.ToUInt32(b, 80) > 0)
            {
                int n = (int)BitConverter.ToUInt32(b, 80);
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < 3; k++) { int o = 84 + i * 50 + 12 + k * 12; Add(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8)); }
            }
            else
                foreach (string line in Encoding.ASCII.GetString(b).Split('\n'))
                {
                    string[] w = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (w.Length == 4 && w[0] == "vertex") Add(F(w[1]), F(w[2]), F(w[3]));
                }
            Parts.Add(new Part { Mat = new Mat(), Pos = pos.ToArray(), Tri = Enumerable.Range(0, pos.Count / 9 * 3).ToArray() });
        }

        // ---- GLB, glTF, VRM

        private class Gltf
        {
            private readonly ModelFile m;
            private readonly string dir;
            private readonly Dictionary<string, object> root;
            private readonly byte[] bin;
            private readonly Dictionary<int, byte[]> buffers = new Dictionary<int, byte[]>();
            private readonly Dictionary<int, double[]> worlds = new Dictionary<int, double[]>();
            private readonly Dictionary<int, Mat> mats = new Dictionary<int, Mat>();
            private readonly List<object> nodes;

            public Gltf(ModelFile m, string path, Func<string, object> parse)
            {
                this.m = m;
                dir = Path.GetDirectoryName(path);
                byte[] b = File.ReadAllBytes(path);
                string json;
                if (b.Length > 20 && BitConverter.ToUInt32(b, 0) == 0x46546C67)
                {
                    if (BitConverter.ToUInt32(b, 4) != 2) throw new ModelException("this is an old GLB file (version 1). Export it again as glTF 2.0");
                    int n = BitConverter.ToInt32(b, 12);
                    json = Encoding.UTF8.GetString(b, 20, n);
                    int o = 20 + n;
                    if (o + 8 <= b.Length) { bin = new byte[Math.Min(BitConverter.ToInt32(b, o), b.Length - o - 8)]; Buffer.BlockCopy(b, o + 8, bin, 0, bin.Length); }
                }
                else json = Encoding.UTF8.GetString(b);
                root = (Dictionary<string, object>)parse(json.Trim('\0', ' ', '\uFEFF', '\r', '\n'));
                nodes = List(root, "nodes");
            }

            private static Dictionary<string, object> Obj(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out object v) ? v as Dictionary<string, object> : null;
            private static List<object> List(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out object v) && v is IEnumerable e && !(v is string) ? e.Cast<object>().ToList() : new List<object>();
            private static double Num(Dictionary<string, object> d, string k, double def) => d != null && d.TryGetValue(k, out object v) && v != null ? Convert.ToDouble(v, CultureInfo.InvariantCulture) : def;
            private static int Int(Dictionary<string, object> d, string k, int def) => (int)Num(d, k, def);
            private static double[] Nums(Dictionary<string, object> d, string k) { var l = List(d, k); return l.Count == 0 ? null : l.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture)).ToArray(); }
            private static string Str(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out object v) ? v as string : null;
            private Dictionary<string, object> At(string list, int i) => (Dictionary<string, object>)List(root, list)[i];

            public void Read()
            {
                foreach (object x in List(root, "extensionsRequired"))
                {
                    string e = x as string;
                    if (e == "KHR_draco_mesh_compression" || e == "EXT_meshopt_compression") throw new ModelException("this file is compressed. Export it again with compression switched off");
                    if (e == "KHR_texture_basisu") throw new ModelException("its textures are in KTX2 format. Export it again with PNG or JPG textures");
                }
                var scenes = List(root, "scenes");
                List<int> tops = scenes.Count > 0 ? List((Dictionary<string, object>)scenes[Int(root, "scene", 0)], "nodes").Select(Convert.ToInt32).ToList() : Enumerable.Range(0, nodes.Count).ToList();
                var children = new HashSet<int>(nodes.Cast<Dictionary<string, object>>().SelectMany(n => List(n, "children")).Select(Convert.ToInt32));
                for (int i = 0; i < nodes.Count; i++) if (!children.Contains(i)) World(i, Identity, 0);
                foreach (int t in tops) Draw(t, 0);
                // The first VRM version looks the other way.
                if (Obj(Obj(root, "extensions"), "VRM") != null)
                    foreach (Part p in m.Parts)
                        foreach (float[] a in new[] { p.Pos, p.Nrm })
                            if (a != null) for (int i = 0; i + 2 < a.Length; i += 3) { a[i] = -a[i]; a[i + 2] = -a[i + 2]; }
            }

            private void World(int i, double[] parent, int depth)
            {
                if (depth > 500 || worlds.ContainsKey(i)) return;
                var n = (Dictionary<string, object>)nodes[i];
                worlds[i] = Mul(parent, Local(n));
                foreach (object c in List(n, "children")) World(Convert.ToInt32(c), worlds[i], depth + 1);
            }

            private void Draw(int i, int depth)
            {
                if (depth > 500) return;
                var n = (Dictionary<string, object>)nodes[i];
                if (n.ContainsKey("mesh")) Mesh(At("meshes", Int(n, "mesh", 0)), worlds[i], Int(n, "skin", -1));
                foreach (object c in List(n, "children")) Draw(Convert.ToInt32(c), depth + 1);
            }

            private void Mesh(Dictionary<string, object> mesh, double[] world, int skin)
            {
                double[][] bones = null;
                if (skin >= 0)
                {
                    var s = At("skins", skin);
                    int[] joints = List(s, "joints").Select(Convert.ToInt32).ToArray();
                    float[] ibm = s.ContainsKey("inverseBindMatrices") ? Floats(Int(s, "inverseBindMatrices", 0), out _) : null;
                    bones = joints.Select((j, k) => ibm == null ? worlds[j] : Mul(worlds[j], ibm.Skip(k * 16).Take(16).Select(x => (double)x).ToArray())).ToArray();
                }
                foreach (Dictionary<string, object> prim in List(mesh, "primitives"))
                {
                    var at = Obj(prim, "attributes");
                    int mode = Int(prim, "mode", 4);
                    if (at == null || !at.ContainsKey("POSITION") || mode < 4 || mode > 6) continue;
                    var p = new Part { Pos = Floats(Int(at, "POSITION", 0), out _) };
                    int count = p.Pos.Length / 3;
                    if (at.ContainsKey("NORMAL")) p.Nrm = Floats(Int(at, "NORMAL", 0), out _);
                    if (p.Nrm != null && p.Nrm.Length != p.Pos.Length) p.Nrm = null;

                    p.Mat = prim.ContainsKey("material") ? Material(Int(prim, "material", 0), out int uvSet, out Dictionary<string, object> move) : Plain(out uvSet, out move);
                    if (at.ContainsKey("TEXCOORD_" + uvSet)) p.Uv = Floats(Int(at, "TEXCOORD_" + uvSet, 0), out _);
                    if (p.Uv != null && p.Uv.Length != count * 2) p.Uv = null;
                    if (p.Uv != null && move != null)
                    {
                        double[] sc = Nums(move, "scale") ?? new[] { 1.0, 1 }, of = Nums(move, "offset") ?? new[] { 0.0, 0 };
                        double r = Num(move, "rotation", 0), c = Math.Cos(r), sn = Math.Sin(r);
                        for (int i = 0; i < p.Uv.Length; i += 2)
                        {
                            double u = p.Uv[i] * sc[0], v = p.Uv[i + 1] * sc[1];
                            p.Uv[i] = (float)(u * c + v * sn + of[0]); p.Uv[i + 1] = (float)(v * c - u * sn + of[1]);
                        }
                    }
                    if (p.Mat.Image == null && at.ContainsKey("COLOR_0"))
                    {
                        // Painted vertices without a picture: the game's materials have no such thing, so their average is used.
                        float[] col = Floats(Int(at, "COLOR_0", 0), out int per);
                        double[] sum = new double[3];
                        for (int i = 0; i + per <= col.Length; i += per) for (int k = 0; k < 3; k++) sum[k] += col[i + k];
                        p.Mat = new Mat { TwoSided = p.Mat.TwoSided, Smooth = p.Mat.Smooth, R = Srgb(sum[0] / count), G = Srgb(sum[1] / count), B = Srgb(sum[2] / count) };
                        m.Note = "It is painted without a texture, so each part gets one plain colour.";
                    }

                    int[] idx = prim.ContainsKey("indices") ? Floats(Int(prim, "indices", 0), out _, true).Select(x => (int)x).ToArray() : Enumerable.Range(0, count).ToArray();
                    var tri = new List<int>(idx.Length);
                    if (mode == 4) tri.AddRange(idx.Take(idx.Length / 3 * 3));
                    else for (int i = 2; i < idx.Length; i++) tri.AddRange(mode == 6 ? new[] { idx[0], idx[i - 1], idx[i] } : i % 2 == 0 ? new[] { idx[i - 2], idx[i - 1], idx[i] } : new[] { idx[i - 1], idx[i - 2], idx[i] });
                    p.Tri = tri.ToArray();

                    if (bones != null && at.ContainsKey("JOINTS_0") && at.ContainsKey("WEIGHTS_0"))
                    {
                        var sets = Enumerable.Range(0, 4).TakeWhile(k => at.ContainsKey("JOINTS_" + k) && at.ContainsKey("WEIGHTS_" + k)).Select(k => (Floats(Int(at, "JOINTS_" + k, 0), out _), Floats(Int(at, "WEIGHTS_" + k, 0), out _))).ToArray();
                        var mix = new double[16];
                        for (int i = 0; i < count; i++)
                        {
                            Array.Clear(mix, 0, 16);
                            double total = 0;
                            foreach (var (j, w) in sets)
                                for (int k = 0; k < 4; k++)
                                {
                                    double f = w[i * 4 + k];
                                    if (f == 0) continue;
                                    double[] bone = bones[(int)j[i * 4 + k]];
                                    total += f;
                                    for (int e = 0; e < 16; e++) mix[e] += bone[e] * f;
                                }
                            if (total > 0) { for (int e = 0; e < 16; e++) mix[e] /= total; Apply(mix, p.Pos, i, 1); if (p.Nrm != null) Apply(mix, p.Nrm, i, 0); }
                        }
                    }
                    else
                    {
                        for (int i = 0; i < count; i++) Apply(world, p.Pos, i, 1);
                        if (p.Nrm != null)
                        {
                            double[] n = Cofactor(world);
                            for (int i = 0; i < count; i++) Apply(n, p.Nrm, i, 0);
                        }
                        if (Det(world) < 0) for (int i = 0; i + 2 < p.Tri.Length; i += 3) { int t = p.Tri[i]; p.Tri[i] = p.Tri[i + 1]; p.Tri[i + 1] = t; }
                    }
                    if (p.Nrm != null) Unit(p.Nrm);
                    m.Parts.Add(p);
                }
            }

            private static Mat Plain(out int uvSet, out Dictionary<string, object> move) { uvSet = 0; move = null; return new Mat(); }

            private readonly Dictionary<int, (int, Dictionary<string, object>)> uvs = new Dictionary<int, (int, Dictionary<string, object>)>();
            private Mat Material(int i, out int uvSet, out Dictionary<string, object> move)
            {
                if (mats.TryGetValue(i, out Mat done)) { (uvSet, move) = uvs[i]; return done; }
                var j = At("materials", i);
                var pbr = Obj(j, "pbrMetallicRoughness");
                var old = Obj(Obj(j, "extensions"), "KHR_materials_pbrSpecularGlossiness");
                double[] c = (old != null ? Nums(old, "diffuseFactor") : Nums(pbr, "baseColorFactor")) ?? new[] { 1.0, 1, 1, 1 };
                var tex = old != null ? Obj(old, "diffuseTexture") : Obj(pbr, "baseColorTexture");
                string alpha = Str(j, "alphaMode");
                bool mapped = Obj(pbr, "metallicRoughnessTexture") != null;
                var mat = new Mat
                {
                    Name = Str(j, "name") ?? "", R = Srgb(c[0]), G = Srgb(c[1]), B = Srgb(c[2]), A = (float)c[3],
                    TwoSided = j.TryGetValue("doubleSided", out object two) && two is bool t && t,
                    Cutout = alpha == "MASK" || alpha == "BLEND",
                    Metallic = mapped || pbr == null || old != null ? 0 : (float)Num(pbr, "metallicFactor", 1),
                    Smooth = mapped || pbr == null ? .35f : (float)(1 - Num(pbr, "roughnessFactor", 1)),
                    Image = Image(tex), Normal = Image(Obj(j, "normalTexture"))
                };
                if (mat.Image == null) mat.Cutout = false;
                if (tex != null && mat.Image == null) m.Note = "One of its textures is not a PNG or JPG, so it was left out.";
                uvSet = Int(tex, "texCoord", 0);
                move = Obj(Obj(tex, "extensions"), "KHR_texture_transform");
                if (move != null) uvSet = Int(move, "texCoord", uvSet);
                uvs[i] = (uvSet, move);
                return mats[i] = mat;
            }

            private readonly Dictionary<int, byte[]> images = new Dictionary<int, byte[]>();
            private byte[] Image(Dictionary<string, object> texture)
            {
                if (texture == null) return null;
                int source = Int(At("textures", Int(texture, "index", 0)), "source", -1);
                if (source < 0) return null;
                if (images.TryGetValue(source, out byte[] b)) return b;
                var img = At("images", source);
                if (img.ContainsKey("bufferView")) { b = View(Int(img, "bufferView", 0), out int o, out int len, out _); b = Slice(b, o, len); }
                else b = Uri(Str(img, "uri"));
                return images[source] = Readable(b) ? b : null;
            }

            private static byte[] Slice(byte[] b, int o, int n) { var r = new byte[n]; Buffer.BlockCopy(b, o, r, 0, n); return r; }

            private byte[] Uri(string uri)
            {
                if (uri == null) return null;
                if (uri.StartsWith("data:")) return Convert.FromBase64String(uri.Substring(uri.IndexOf(',') + 1));
                // Only files that lie next to the model: a model file must not make the program read anything else.
                string file = Path.GetFullPath(Path.Combine(dir, System.Uri.UnescapeDataString(uri)));
                if (!file.StartsWith(Path.GetFullPath(dir).TrimEnd('\\', '/') + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return null;
                return File.Exists(file) ? File.ReadAllBytes(file) : null;
            }

            private byte[] View(int i, out int offset, out int length, out int stride)
            {
                var v = At("bufferViews", i);
                offset = Int(v, "byteOffset", 0); length = Int(v, "byteLength", 0); stride = Int(v, "byteStride", 0);
                int buffer = Int(v, "buffer", 0);
                if (!buffers.TryGetValue(buffer, out byte[] b))
                {
                    string uri = Str(At("buffers", buffer), "uri");
                    buffers[buffer] = b = (uri == null ? bin : Uri(uri)) ?? throw new ModelException("a file that belongs to this model (" + uri + ") is missing. Keep all its files together, or use a GLB file");
                }
                return b;
            }

            /// Any accessor as numbers. Whole numbers up to 16 million are exact, `exact` covers the larger ones of index lists.
            private double[] Raw(int i, out int per)
            {
                var a = At("accessors", i);
                if (a.ContainsKey("sparse")) throw new ModelException("it stores its shape in a rare way (sparse). Open it in Blender and export it as GLB");
                string type = Str(a, "type");
                per = type == "SCALAR" ? 1 : type == "VEC2" ? 2 : type == "VEC3" ? 3 : type == "VEC4" ? 4 : 16;
                int count = Int(a, "count", 0), comp = Int(a, "componentType", 5126);
                var r = new double[count * per];
                if (!a.ContainsKey("bufferView")) return r;
                bool norm = a.TryGetValue("normalized", out object nv) && nv is bool nb && nb;
                byte[] b = View(Int(a, "bufferView", 0), out int o, out _, out int stride);
                o += Int(a, "byteOffset", 0);
                int size = comp == 5120 || comp == 5121 ? 1 : comp == 5122 || comp == 5123 ? 2 : 4;
                if (stride == 0) stride = size * per;
                for (int n = 0; n < count; n++)
                    for (int k = 0; k < per; k++)
                    {
                        int at = o + n * stride + k * size;
                        switch (comp)
                        {
                            case 5120: r[n * per + k] = norm ? Math.Max((sbyte)b[at] / 127.0, -1) : (sbyte)b[at]; break;
                            case 5121: r[n * per + k] = norm ? b[at] / 255.0 : b[at]; break;
                            case 5122: r[n * per + k] = norm ? Math.Max(BitConverter.ToInt16(b, at) / 32767.0, -1) : BitConverter.ToInt16(b, at); break;
                            case 5123: r[n * per + k] = norm ? BitConverter.ToUInt16(b, at) / 65535.0 : BitConverter.ToUInt16(b, at); break;
                            case 5125: r[n * per + k] = BitConverter.ToUInt32(b, at); break;
                            default: r[n * per + k] = BitConverter.ToSingle(b, at); break;
                        }
                    }
                return r;
            }
            private float[] Floats(int i, out int per) => Raw(i, out per).Select(x => (float)x).ToArray();
            private double[] Floats(int i, out int per, bool exact) => Raw(i, out per);

            private static float Srgb(double l) { l = Math.Max(0, Math.Min(1, l)); return (float)(l <= .0031308 ? l * 12.92 : 1.055 * Math.Pow(l, 1 / 2.4) - .055); }

            // 4x4 matrices, column by column as glTF has them
            private static readonly double[] Identity = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };
            private static double[] Mul(double[] a, double[] b)
            {
                var r = new double[16];
                for (int c = 0; c < 4; c++) for (int w = 0; w < 4; w++) for (int k = 0; k < 4; k++) r[c * 4 + w] += a[k * 4 + w] * b[c * 4 + k];
                return r;
            }
            private static double[] Local(Dictionary<string, object> n)
            {
                double[] m = Nums(n, "matrix");
                if (m != null) return m;
                double[] t = Nums(n, "translation") ?? new double[3], q = Nums(n, "rotation") ?? new[] { 0.0, 0, 0, 1 }, s = Nums(n, "scale") ?? new[] { 1.0, 1, 1 };
                double x = q[0], y = q[1], z = q[2], w = q[3];
                return new[] { (1 - 2 * (y * y + z * z)) * s[0], 2 * (x * y + z * w) * s[0], 2 * (x * z - y * w) * s[0], 0,
                               2 * (x * y - z * w) * s[1], (1 - 2 * (x * x + z * z)) * s[1], 2 * (y * z + x * w) * s[1], 0,
                               2 * (x * z + y * w) * s[2], 2 * (y * z - x * w) * s[2], (1 - 2 * (x * x + y * y)) * s[2], 0, t[0], t[1], t[2], 1 };
            }
            private static double Det(double[] m) => m[0] * (m[5] * m[10] - m[6] * m[9]) - m[4] * (m[1] * m[10] - m[2] * m[9]) + m[8] * (m[1] * m[6] - m[2] * m[5]);
            private static double[] Cofactor(double[] m)
            {
                double s = Det(m) < 0 ? -1 : 1;
                return new[] { s * (m[5] * m[10] - m[6] * m[9]), s * (m[6] * m[8] - m[4] * m[10]), s * (m[4] * m[9] - m[5] * m[8]), 0,
                               s * (m[2] * m[9] - m[1] * m[10]), s * (m[0] * m[10] - m[2] * m[8]), s * (m[1] * m[8] - m[0] * m[9]), 0,
                               s * (m[1] * m[6] - m[2] * m[5]), s * (m[2] * m[4] - m[0] * m[6]), s * (m[0] * m[5] - m[1] * m[4]), 0, 0, 0, 0, 1 };
            }
            private static void Apply(double[] m, float[] a, int i, double w)
            {
                double x = a[i * 3], y = a[i * 3 + 1], z = a[i * 3 + 2];
                for (int k = 0; k < 3; k++) a[i * 3 + k] = (float)(m[k] * x + m[4 + k] * y + m[8 + k] * z + m[12 + k] * w);
            }
        }

        // ---- writing

        /// The model as one GLB file, textures included.
        public byte[] ToGlb()
        {
            var bin = new MemoryStream();
            var views = new List<string>();
            var acc = new List<string>();
            var images = new List<string>();
            var mats = new List<Mat>();
            var pics = new Dictionary<byte[], int>();
            string N(double v) => v.ToString("R", CultureInfo.InvariantCulture);
            int View(byte[] b)
            {
                while (bin.Length % 4 != 0) bin.WriteByte(0);
                views.Add("{\"buffer\":0,\"byteOffset\":" + bin.Length + ",\"byteLength\":" + b.Length + "}");
                bin.Write(b, 0, b.Length);
                return views.Count - 1;
            }
            int Acc(Array a, string type, int per, string extra)
            {
                var b = new byte[a.Length * 4];
                Buffer.BlockCopy(a, 0, b, 0, b.Length);
                acc.Add("{\"bufferView\":" + View(b) + ",\"componentType\":" + (a is int[] ? 5125 : 5126) + ",\"count\":" + a.Length / per + ",\"type\":\"" + type + "\"" + extra + "}");
                return acc.Count - 1;
            }
            int Pic(byte[] b)
            {
                if (pics.TryGetValue(b, out int i)) return i;
                images.Add("{\"bufferView\":" + View(b) + ",\"mimeType\":\"image/" + (b[0] == 0x89 ? "png" : "jpeg") + "\"}");
                return pics[b] = images.Count - 1;
            }
            var prims = new List<string>();
            foreach (Part p in Parts)
            {
                if (!mats.Contains(p.Mat)) mats.Add(p.Mat);
                float[] lo = { 1e30f, 1e30f, 1e30f }, hi = { -1e30f, -1e30f, -1e30f };
                for (int i = 0; i < p.Pos.Length; i++) { lo[i % 3] = Math.Min(lo[i % 3], p.Pos[i]); hi[i % 3] = Math.Max(hi[i % 3], p.Pos[i]); }
                string box = ",\"min\":[" + string.Join(",", lo.Select(x => N(x))) + "],\"max\":[" + string.Join(",", hi.Select(x => N(x))) + "]";
                prims.Add("{\"attributes\":{\"POSITION\":" + Acc(p.Pos, "VEC3", 3, box) + ",\"NORMAL\":" + Acc(p.Nrm, "VEC3", 3, "") + ",\"TEXCOORD_0\":" + Acc(p.Uv, "VEC2", 2, "") + "},\"indices\":" + Acc(p.Tri, "SCALAR", 1, "") + ",\"material\":" + mats.IndexOf(p.Mat) + "}");
            }
            double Lin(float s) => s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4);
            var mj = mats.Select(x => "{\"doubleSided\":" + (x.TwoSided ? "true" : "false") + (x.Cutout ? ",\"alphaMode\":\"MASK\"" : "") + (x.Normal != null ? ",\"normalTexture\":{\"index\":" + Pic(x.Normal) + "}" : "") +
                ",\"pbrMetallicRoughness\":{\"baseColorFactor\":[" + N(Lin(x.R)) + "," + N(Lin(x.G)) + "," + N(Lin(x.B)) + "," + N(x.A) + "],\"metallicFactor\":" + N(x.Metallic) + ",\"roughnessFactor\":" + N(1 - x.Smooth) + (x.Image != null ? ",\"baseColorTexture\":{\"index\":" + Pic(x.Image) + "}" : "") + "}}").ToList();
            while (bin.Length % 4 != 0) bin.WriteByte(0);
            string json = "{\"asset\":{\"version\":\"2.0\",\"generator\":\"Custom Item Maker\"},\"scene\":0,\"scenes\":[{\"nodes\":[0]}],\"nodes\":[{\"mesh\":0}],\"meshes\":[{\"primitives\":[" + string.Join(",", prims) + "]}],\"materials\":[" + string.Join(",", mj) + "],\"accessors\":[" + string.Join(",", acc) +
                "],\"bufferViews\":[" + string.Join(",", views) + "],\"buffers\":[{\"byteLength\":" + bin.Length + "}]" + (images.Count > 0 ? ",\"images\":[" + string.Join(",", images) + "],\"textures\":[" + string.Join(",", images.Select((x, i) => "{\"source\":" + i + "}")) + "]" : "") + "}";
            byte[] j = Encoding.UTF8.GetBytes(json + new string(' ', (4 - Encoding.UTF8.GetByteCount(json) % 4) % 4)), data = bin.ToArray();
            var o = new MemoryStream();
            var wr = new BinaryWriter(o);
            wr.Write(0x46546C67); wr.Write(2); wr.Write(28 + j.Length + data.Length);
            wr.Write(j.Length); wr.Write(0x4E4F534A); wr.Write(j);
            wr.Write(data.Length); wr.Write(0x004E4942); wr.Write(data);
            return o.ToArray();
        }
    }

    public class ModelException : Exception { public ModelException(string why) : base(why) { } }
}
