using System; using System.IO; using LacViet.World;
/// Dumps the Hạ Long height/surface grid and layout for render_map.py (see run_map_preview.sh).
public static class Preview {
  public static int Main(string[] a){
    var s = HaLongMapSettings.CreateDefault();
    foreach (var e in s.Validate()) Console.WriteLine("ERR "+e);
    var f = new HaLongHeightField(s);
    var sw = System.Diagnostics.Stopwatch.StartNew();
    var lay = HaLongLayout.Generate(f);
    Console.WriteLine("layout ms "+sw.ElapsedMilliseconds+" placements "+lay.Placements.Count+" spawns "+lay.Spawns.Count);
    int N = 640; float step = 2f*s.halfSize/N;
    using (var w = new BinaryWriter(File.Create("grid.bin"))) {
      for (int j=0;j<N;j++) for(int i=0;i<N;i++){ float x=-s.halfSize+(i+0.5f)*step, z=-s.halfSize+(j+0.5f)*step; float h=f.Height(x,z); float sl=f.SlopeDegrees(x,z); w.Write(h); w.Write((byte)f.Surface(x,h,z,sl)); }
    }
    using (var t = new StreamWriter("placements.csv")) {
      foreach (var p in lay.Placements) t.WriteLine($"{p.Asset},{p.Group},{p.X},{p.Y},{p.Z},{p.Yaw},{p.Scale}");
      foreach (var p in lay.Spawns) t.WriteLine($"SPAWN,spawn,{p.X},{p.Y},{p.Z},{p.Yaw},1");
      t.WriteLine($"PLAYER,player,{lay.PlayerStart.X},{lay.PlayerStart.Y},{lay.PlayerStart.Z},0,1");
      foreach (var l in lay.Landmarks) t.WriteLine($"LM:{l.DisplayName},lm,{l.Center.x},0,{l.Center.z},0,{l.Radius}");
    }
    sw.Restart(); var b = new TerrainChunkBuilder(f); int tris=0; int n=s.ChunksPerSide;
    for(int cz=0;cz<n;cz++) for(int cx=0;cx<n;cx++) tris+=b.Build(cx,cz).TriangleCount;
    Console.WriteLine("terrain chunks "+n*n+" tris "+tris+" ms "+sw.ElapsedMilliseconds);
    var groups = new System.Collections.Generic.Dictionary<string,int>();
    foreach (var p in lay.Placements){ groups.TryGetValue(p.Group, out int c); groups[p.Group]=c+1; }
    foreach (var kv in groups) Console.WriteLine(kv.Key+" "+kv.Value);
    return 0; }
}
