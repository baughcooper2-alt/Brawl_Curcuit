using System; using System.IO; using UnityEngine; using BrawlCircuit.View;
static class P { static void Main(string[] a) {
  string dir=a[0]; int step=int.Parse(a[1]);
  foreach(KoBurst3D.Style s in Enum.GetValues(typeof(KoBurst3D.Style))){ if(s==KoBurst3D.Style.Barrier) continue; var k=new KoBurst3D(s, 7+(int)s, new Vector3(0,-1,0)); int mx=0;
    using var w=new BinaryWriter(File.Create(Path.Combine(dir,s+".bin")));
    for(int f=1;f<KoBurst3D.Life;f+=step){ k.Build(f); w.Write(f); w.Write(k.verts.Count); w.Write(k.tris.Count); mx=Math.Max(mx,k.verts.Count);
      if(k.normals.Count!=k.verts.Count||k.colors.Count!=k.verts.Count||k.hull.Count!=k.verts.Count) throw new Exception("counts");
      foreach(var v in k.verts){ if(float.IsNaN(v.x+v.y+v.z)) throw new Exception("nan "+s+" "+f); w.Write(v.x);w.Write(v.y);w.Write(v.z);} foreach(var v in k.normals){w.Write(v.x);w.Write(v.y);w.Write(v.z);} foreach(var v in k.hull){w.Write(v.x);w.Write(v.y);w.Write(v.z);} foreach(var c in k.colors){w.Write(c.r);w.Write(c.g);w.Write(c.b);w.Write(c.a);} foreach(var t in k.tris) w.Write(t); }
    var sw=System.Diagnostics.Stopwatch.StartNew(); for(int f=0;f<84;f++) k.Build(f); Console.WriteLine(s+" verts "+mx+" ms/frame "+(sw.Elapsed.TotalMilliseconds/84).ToString("0.00")); }
}}
