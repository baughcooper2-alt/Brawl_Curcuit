// For every fighter and special: from which distances (and heights) does it hit a standing target?
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Globalization; using BrawlCircuit.Sim;
static class Probe {
  // What standing still in front of a dummy can't show: traps, stances, heals, drones, and the cutscene ultimates' reach.
  static readonly Dictionary<string,string> Fixed=new Dictionary<string,string>{
    {"darwin dspecial","\"use\": \"setup\""},{"darwin super1","\"min\": 8, \"max\": 110, \"at\": 60, \"dmg\": 21, \"kb\": 130"},{"darwin super2","\"min\": 4, \"max\": 66, \"at\": 26, \"dmg\": 21, \"kb\": 160"},
    {"darwin breaker","\"min\": 8, \"max\": 120, \"at\": 20, \"dmg\": 40"},{"duddud dspecial","\"use\": \"setup\""},
    {"kaiser dspecial","\"use\": \"setup\""},{"kaiser super1","\"use\": \"setup\""},{"kaiser super2","\"use\": \"setup\""},{"kaiser breaker","\"min\": 4, \"max\": 30, \"at\": 12, \"dmg\": 40"},
    {"grudge nspecial","\"use\": \"setup\""},{"grudge super1","\"use\": \"setup\""},{"grudge breaker","\"min\": 8, \"max\": 300, \"at\": 30, \"dmg\": 40"},
    {"scourge super2","\"min\": 8, \"max\": 24, \"at\": 14, \"dmg\": 13, \"kb\": 120"},{"scourge breaker","\"min\": 8, \"max\": 300, \"at\": 30, \"dmg\": 40"},{"finn breaker","\"min\": 4, \"max\": 44, \"at\": 16, \"dmg\": 40"},{"briggs breaker","\"min\": 4, \"max\": 40, \"at\": 12, \"dmg\": 40"},
    {"cairn nspecial","\"use\": \"setup\""},{"cairn sspecial","\"min\": 12, \"max\": 76, \"at\": 26, \"per\": 0.4, \"dmg\": 18, \"kb\": 105"},{"cairn super2","\"use\": \"setup\""},{"cairn breaker","\"min\": 8, \"max\": 160, \"at\": 30, \"dmg\": 40"},
    {"morana nspecial","\"use\": \"setup\""},{"morana sspecial","\"min\": 10, \"max\": 34, \"at\": 17, \"per\": 0.2, \"dmg\": 11, \"kb\": 60"},{"morana dspecial","\"use\": \"trap\""},
    {"morana super1","\"min\": 6, \"max\": 26, \"at\": 13, \"dmg\": 22, \"kb\": 60"},{"morana breaker","\"min\": 4, \"max\": 80, \"at\": 60, \"dmg\": 40"},
    {"maverick super2","\"use\": \"setup\""},{"maverick breaker","\"min\": 4, \"max\": 24, \"at\": 11, \"dmg\": 40"}};
  static InputFrame I(double x=0,double y=0,int b=0)=>InputFrame.Make(x,y,0,0,b);
  static int Main(string[] a){
    GameData.LoadFromDirectory(a[0]);
    string[] cs={"darwin","duddud","kaiser","grudge","echo","kroakus","briggs","finn","scourge","cairn","maverick","jackpot","kurenai","morana"};
    var ds=new int[62]; for(int i=0;i<62;i++) ds[i]=8+i*4; var sw=System.Diagnostics.Stopwatch.StartNew(); int ticks=0;
    var res=new Dictionary<string,string>[cs.Length];
    System.Threading.Tasks.Parallel.For(0,cs.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=1},ci=>{ // (the sim has a static world)
      res[ci]=new Dictionary<string,string>();
      foreach(var mv in new[]{"nspecial","sspecial","uspecial","dspecial","super1","super2","breaker"}) foreach(int up in new[]{0,22}) {
        if(up>0&&mv=="dspecial") continue;
        var line=new List<string>();
        foreach(int d in ds){
          var cfg=new WorldConfig{stageId="proving",seed=5,stocks=3,surge=true,supers=true,movement=4}; cfg.players.Add(new PlayerConfig{charId=cs[ci]}); cfg.players.Add(new PlayerConfig{charId="kaiser"});
          var w=SimWorld.Create(cfg); var inp=new InputFrame[2]; int g=0; while(w.phase!="playing"&&g++<600) w.Step(inp);
          for(int i=0;i<30;i++) w.Step(inp);
          var me=w.fighters[0]; var foe=w.fighters[1]; double y0=w.Stage.solids[0].y2;
          me.x=me.prevX=-d/2.0; foe.x=foe.prevX=d/2.0; me.facing=1; foe.facing=-1; foe.percent=60; foe.intangible=0; me.intangible=0; foe.invincible=0;
          me.surge= mv=="super1"?34: mv=="super2"?67: mv=="breaker"?100:0;
          double dealt=0; int first=-1; int total=0; double kbmax=0; bool selfoff=false;
          for(int t=0;t<200;t++){
            if(up>0&&first<0){ foe.y=foe.prevY=y0+up; foe.vy=0; foe.vx=0; foe.grounded=false; if(foe.state!=FState.AIR&&foe.state!=FState.HITSTUN) foe.EnterState(FState.AIR);} 
            InputFrame f= t>0? I(): mv=="nspecial"?I(0,0,Btn.Special):mv=="sspecial"?I(1,0,Btn.Special):mv=="uspecial"?I(0,1,Btn.Special):mv=="dspecial"?I(0,-1,Btn.Special):I(0,0,Btn.Super);
            if(t==1&&mv.StartsWith("super")&&me.state!=FState.SPECIAL) f=I(0,0,Btn.Super);
            inp[0]=f; inp[1]=I(); w.Step(inp); ticks++;
            foreach(var e in w.events) if(e.type=="hit"&&e.attacker==0&&e.port==1){ if(first<0) first=t; dealt+=e.dmg; kbmax=Math.Max(kbmax,e.kb);} 
            if(me.state==FState.SPECIAL) total=t;
            if(first>=0&&t>first+90) break;
          }
          line.Add(first<0?".":$"{d}:{first}f/{dealt:0}%/{kbmax:0.0}");
        }
        res[ci][mv+(up>0?"^":"")]=string.Join("  ",line);
      }
    });
    var o=new StringBuilder("{\n  \"_about\": \"Where each fighter's specials and supers reach a standing rival, for the CPU (Sim/Ai/CpuBrain.cs). Made by tools/ai: run it again after changing a special or a super. use: hit, setup (helps him, hits nobody by itself) or trap.\"");
    for(int i=0;i<cs.Length;i++){ o.Append(",\n  \""+cs[i]+"\": {"); bool any=false;
      foreach(var mv in new[]{"nspecial","sspecial","uspecial","dspecial","super1","super2","breaker"}){ string line=null;
        if(Fixed.TryGetValue(cs[i]+" "+mv,out var fx)) line=fx; else {
          var hs=res[i][mv].Split(new[]{"  "},StringSplitOptions.None).Where(x=>x!="."&&x!="").Select(x=>{var p=x.Split(':','/');return (d:int.Parse(p[0]),f:int.Parse(p[1].TrimEnd('f')),dmg:double.Parse(p[2].TrimEnd('%')),kb:double.Parse(p[3],CultureInfo.InvariantCulture));}).ToList();
          if(hs.Count==0) continue; double best=hs.Max(h=>h.dmg); hs=hs.Where(h=>h.dmg>=best*0.35).ToList();
          var A=hs[0]; var Z=hs[hs.Count-1]; bool air=res[i].TryGetValue(mv+"^",out var up)&&up.Any(c=>c==':');
          line=string.Format(CultureInfo.InvariantCulture,"\"min\": {0}, \"max\": {1}, \"at\": {2}, \"per\": {3:0.##}, \"dmg\": {4:0}, \"kb\": {5:0}{6}",A.d,Z.d,A.f,Z.d>A.d?(Z.f-A.f)/(double)(Z.d-A.d):0,hs.Average(h=>h.dmg),hs.Average(h=>h.kb),air?", \"air\": 1":""); }
        o.Append((any?",":"")+"\n    \""+mv+"\": { "+line+" }"); any=true; }
      o.Append("\n  }"); }
    o.Append("\n}\n"); File.WriteAllText(Path.Combine(a[0],"cpu.json"),o.ToString());
    Console.WriteLine($"{ticks} ticks {sw.Elapsed.TotalSeconds:0.0}s"); return 0; } }
