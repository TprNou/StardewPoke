using Microsoft.ClearScript;
using Microsoft.ClearScript.V8;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace ShowdownC {
  public class ClearScriptShowdownBridge {
    private readonly string _baseDir;
    private V8ScriptEngine _engine;
    private readonly Dictionary<string, object> _cache = new();
    private readonly Dictionary<string, dynamic> _battles = new();
    private readonly Dictionary<string, dynamic> _battleStreams = new();
    private readonly Dictionary<string, object> _builtins = new();
    public event Action<JsonElement> OnEvent;

    public ClearScriptShowdownBridge(string baseDir) {
      _baseDir = baseDir;
    }
    public void Start() {
      if (_engine != null) return;
      _engine = new V8ScriptEngine();
      _engine.Script.console = new { log = new Action<object>(o => Console.WriteLine(o?.ToString() ?? "")) };
      var baseEsc = _baseDir.Replace("\\", "\\\\");
      _engine.Script.process = _engine.Evaluate($"({{ env:{{}}, platform:'win32', cwd:function(){{return '{baseEsc}';}} }})");
      _engine.Script.global = _engine.Script;
      _engine.Script.globalThis = _engine.Script;
      _engine.Script.__host_read = new Func<string, string>(File.ReadAllText);
      _engine.Script.__host_dirname = new Func<string, string>(Path.GetDirectoryName);
      _engine.Script.__host_require = new Func<string, string, object>((id, from) => RequireFrom(id, from));
      _engine.Execute("function __require(id){ return __host_require(id, process.cwd()); }");
      _engine.Execute("var __q=[]; var __sched=function(cb){ try{ Promise.resolve().then(cb); }catch(e){} }; var setImmediate=function(cb){ __sched(cb); }; var clearImmediate=function(){}; var setTimeout=function(cb,ms){ __sched(cb); }; var clearTimeout=function(){}; process.nextTick=function(cb){ __sched(cb); };");
      SetupBuiltins();
    }
    public void Stop() {
      _engine?.Dispose();
      _engine = null;
      _cache.Clear();
      _battles.Clear();
    }
    private string Resolve(string id, string fromDir) {
      if (Path.IsPathRooted(id)) {
        var p = id.Replace('/', Path.DirectorySeparatorChar);
        if (File.Exists(p)) return p;
        if (File.Exists(p + ".js")) return p + ".js";
        var idx = Path.Combine(p, "index.js");
        if (File.Exists(idx)) return idx;
        return p;
      }
      if (id.StartsWith("./") || id.StartsWith("../")) {
        var p = Path.GetFullPath(Path.Combine(fromDir, id.Replace('/', Path.DirectorySeparatorChar)));
        if (File.Exists(p)) return p;
        if (File.Exists(p + ".js")) return p + ".js";
        var idx = Path.Combine(p, "index.js");
        if (File.Exists(idx)) return idx;
        var baseTry = Path.GetFullPath(Path.Combine(_baseDir, id.Replace('/', Path.DirectorySeparatorChar)));
        if (File.Exists(baseTry)) return baseTry;
        if (File.Exists(baseTry + ".js")) return baseTry + ".js";
        var baseIdx = Path.Combine(baseTry, "index.js");
        if (File.Exists(baseIdx)) return baseIdx;
      } else {
        var nm = Path.Combine(_baseDir, "node_modules", id);
        var pkg = Path.Combine(nm, "package.json");
        if (File.Exists(pkg)) {
          try {
            var json = JsonDocument.Parse(File.ReadAllText(pkg));
            var root = json.RootElement;
            var main = root.TryGetProperty("main", out var m) ? m.GetString() : null;
            if (string.IsNullOrEmpty(main)) main = "index.js";
            var fp = Path.Combine(nm, main.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(fp)) return fp;
          } catch {}
        }
        var idx = Path.Combine(nm, "index.js");
        if (File.Exists(idx)) return idx;
        var distIdx = Path.Combine(nm, "dist", "index.js");
        if (File.Exists(distIdx)) return distIdx;
      }
      return id;
    }
    private object RequireFrom(string id, string fromDir) {
      if (_builtins.TryGetValue(id, out var b)) return b;
      var full = Resolve(id, fromDir);
      if (!File.Exists(full) && !id.StartsWith("./") && !id.StartsWith("../")) {
        if (id == "ts-chacha20") {
          var stub = _engine.Evaluate("(function(){ function C(seed,nonce){ this.seed=seed||new Uint8Array(32); this.nonce=nonce||new Uint8Array(12);} C.prototype.encrypt=function(buf){ var out=new Uint8Array(buf.length); for (var i=0;i<out.length;i++){ out[i]=(i*53 + (this.seed[0]||0) + (this.nonce[0]||0)) & 255; } return out; }; return {Chacha20:C}; })()");
          _cache[id] = stub;
          return stub;
        }
        if (Path.IsPathRooted(id) && id.Replace('\\','/').EndsWith("/config/custom-formats")) {
          var stubMod = _engine.Evaluate("({Formats: []})");
          _cache[id] = stubMod;
          return stubMod;
        }
        if (Path.IsPathRooted(id) && id.Replace('\\','/').EndsWith("/config/formats")) {
          var stub = _engine.Evaluate("({Formats: [{section:'', column:1}, {name:'Custom Game', mod:'gen9', ruleset:[], banlist:[], restricted:[], unbanlist:[], challengeShow:true, searchShow:true, tournamentShow:true}]})");
          _cache[id] = stub;
          return stub;
        }
        if (_builtins.TryGetValue("node:" + id, out var nb)) return nb;
        if (!id.Contains("/") && !id.Contains("\\")) {
          var stub = _engine.Evaluate("({})");
          _cache[id] = stub;
          return stub;
        }
      }
      if (_cache.TryGetValue(full, out var cached)) return cached;
      var code = File.ReadAllText(full);
      var dirname = Path.GetDirectoryName(full) ?? _baseDir;
      dynamic moduleObj = _engine.Evaluate("({exports:{}})");
      dynamic exportsObj = _engine.Evaluate("({})");
      Func<string, object> req = dep => RequireFrom(dep, dirname);
      var wrapped = $"(function(require,module,exports,__dirname,__filename){{ {code}\n; return module.exports; }})";
      dynamic fn = _engine.Evaluate(wrapped);
      _cache[full] = moduleObj.exports;
      object result = fn(req, moduleObj, exportsObj, dirname, full);
      var outVal = result ?? moduleObj.exports ?? exportsObj;
      if (full.Replace('\\','/').EndsWith("/config/formats.js")) {
        try {
          outVal = _engine.Evaluate("({Formats: [{section:'', column:1}, {name:'Custom Game', mod:'gen9', ruleset:[], banlist:[], restricted:[], unbanlist:[], challengeShow:true, searchShow:true, tournamentShow:true}]})");
        } catch {}
      }
      _cache[full] = outVal;
      return outVal;
    }
    private void SetupBuiltins() {
      _builtins["fs"] = new {
        readFileSync = new Func<string, string>(p => {
          var fp = Path.IsPathRooted(p) ? p : Path.GetFullPath(Path.Combine(_baseDir, p.Replace('/', Path.DirectorySeparatorChar)));
          if (!File.Exists(fp) && string.IsNullOrEmpty(Path.GetExtension(fp)) && File.Exists(fp + ".js")) fp = fp + ".js";
          return File.ReadAllText(fp);
        }),
        existsSync = new Func<string, bool>(p => {
          var fp = Path.IsPathRooted(p) ? p : Path.GetFullPath(Path.Combine(_baseDir, p.Replace('/', Path.DirectorySeparatorChar)));
          if (!File.Exists(fp) && string.IsNullOrEmpty(Path.GetExtension(fp)) && File.Exists(fp + ".js")) fp = fp + ".js";
          return File.Exists(fp) || Directory.Exists(fp);
        }),
        writeFileSync = new Action<string, string>((p, c) => {
          var fp = Path.IsPathRooted(p) ? p : Path.GetFullPath(Path.Combine(_baseDir, p.Replace('/', Path.DirectorySeparatorChar)));
          File.WriteAllText(fp, c);
        }),
        readdirSync = new Func<string, string[]>(p => {
          var fp = Path.IsPathRooted(p) ? p : Path.GetFullPath(Path.Combine(_baseDir, p.Replace('/', Path.DirectorySeparatorChar)));
          return Directory.GetFileSystemEntries(fp);
        }),
        statSync = new Func<string, object>(p => {
          var fp = Path.IsPathRooted(p) ? p : Path.GetFullPath(Path.Combine(_baseDir, p.Replace('/', Path.DirectorySeparatorChar)));
          return new {
            isFile = new Func<bool>(() => File.Exists(fp)),
            isDirectory = new Func<bool>(() => Directory.Exists(fp))
          };
        })
      };
      _builtins["node:fs"] = _builtins["fs"];
      _builtins["path"] = new {
        join = new Func<string, string, string>((a, b) => Path.Combine(a, b)),
        dirname = new Func<string, string>(p => Path.GetDirectoryName(p) ?? ""),
        resolve = new Func<string, string, string>((a, b) => Path.GetFullPath(Path.Combine(a, b))),
        basename = new Func<string, string>(p => Path.GetFileName(p)),
        extname = new Func<string, string>(p => Path.GetExtension(p))
      };
      _builtins["node:path"] = _builtins["path"];
      _builtins["os"] = new { platform = new Func<string>(() => "win32") };
      _builtins["node:os"] = _builtins["os"];
      _builtins["util"] = new { inspect = new Func<object, object, string>((o, opts) => o?.ToString() ?? "undefined"), promisify = new Func<Delegate, Delegate>(d => d) };
      _builtins["node:util"] = _builtins["util"];
      _builtins["http"] = _engine.Evaluate("({})");
      _builtins["node:http"] = _builtins["http"];
      _builtins["https"] = _engine.Evaluate("({})");
      _builtins["node:https"] = _builtins["https"];
      _builtins["net"] = _engine.Evaluate("({})");
      _builtins["node:net"] = _builtins["net"];
      _builtins["crypto"] = _engine.Evaluate("({})");
      _builtins["node:crypto"] = _builtins["crypto"];
      var chachaStub = _engine.Evaluate("(function(){ function C(seed,nonce){ this.seed=seed||new Uint8Array(32); this.nonce=nonce||new Uint8Array(12);} C.prototype.encrypt=function(buf){ var out=new Uint8Array(buf.length); for (var i=0;i<out.length;i++){ out[i]=(i*53 + (this.seed[0]||0) + (this.nonce[0]||0)) & 255; } return out; }; return {Chacha20:C, default:{Chacha20:C}}; })()");
      _builtins["ts-chacha20"] = chachaStub;
      dynamic crypto = _engine.Evaluate("({})");
      crypto.getRandomValues = new Action<object>((arr) => {
        var rnd = new Random();
        if (arr is byte[] bytes) {
          rnd.NextBytes(bytes);
        } else if (arr is sbyte[] sbytes) {
          var tmp = new byte[sbytes.Length];
          rnd.NextBytes(tmp);
          for (int i = 0; i < sbytes.Length; i++) sbytes[i] = (sbyte)tmp[i];
        } else if (arr is ushort[] ushorts) {
          for (int i = 0; i < ushorts.Length; i++) ushorts[i] = (ushort)rnd.Next(0, 65536);
        } else if (arr is uint[] uints) {
          for (int i = 0; i < uints.Length; i++) uints[i] = (uint)rnd.Next();
        }
      });
      _builtins["crypto"] = crypto;
      _builtins["node:crypto"] = crypto;
      _builtins["repl"] = _engine.Evaluate("({ start: function(){ return { defineCommand: function(){}, displayPrompt: function(){}, on: function(){ } } } })");
      _builtins["node:repl"] = _builtins["repl"];
      dynamic cp = _engine.Evaluate("({})");
      cp.execSync = new Func<string, string>((cmd) => "");
      cp.spawn = new Func<string, object>((cmd) => _engine.Evaluate("({ on:function(){}, stdout:{ on:function(){} }, stderr:{ on:function(){} } })"));
      _builtins["child_process"] = cp;
      _builtins["node:child_process"] = cp;
      dynamic cluster = _engine.Evaluate("({})");
      cluster.isMaster = false;
      cluster.isPrimary = false;
      cluster.worker = null;
      cluster.setupMaster = new Action(() => { });
      cluster.fork = new Func<object>(() => _engine.Evaluate("({ on:function(){}, send:function(){}, kill:function(){} })"));
      cluster.on = new Action<string, Action<object>>((evt, cb) => { });
      _builtins["cluster"] = cluster;
      _builtins["node:cluster"] = cluster;
      dynamic events = _engine.Evaluate("({})");
      events.EventEmitter = _engine.Evaluate("function E(){this.__l={};}; E.prototype.on=function(n,cb){(this.__l[n]=this.__l[n]||[]).push(cb);}; E.prototype.emit=function(n,a){(this.__l[n]||[]).forEach(function(cb){cb(a);});}; ({EventEmitter:E})");
      _builtins["events"] = events;
      _builtins["node:events"] = events;
    }
    private void TapOutputs(string battleId) {
      Task.Run(async () => {
        while (_battleStreams.TryGetValue(battleId, out var bs)) {
          try {
            var jsonArr = _engine.Evaluate("(()=>{ var m = JSON.stringify(global.__out||[]); global.__out = []; return m; })()");
            var s = jsonArr as string;
            if (!string.IsNullOrEmpty(s)) {
              var arr = JsonSerializer.Deserialize<string[]>(s);
              if (arr != null) {
                foreach (var msg in arr) {
                  var json = JsonSerializer.Serialize(new { @event = "output", battleId, data = msg ?? "" });
                  OnEvent?.Invoke(JsonDocument.Parse(json).RootElement);
                }
              }
            }
          } catch {
          }
          await Task.Delay(100);
        }
      });
    }
    public async Task<string> StartBattleAsync(string format, string p1Id, string team1, string p2Id, string team2) {
      try {
        Start();
        _engine.Execute(@"
function __get(obj, name){ var d = Object.getOwnPropertyDescriptor(obj, name); return d && d.get ? d.get() : obj[name]; }
var BSmod = __require('./sim/battle-stream.js');
var BS = __get(BSmod, 'BattleStream');
var getP = __get(BSmod, 'getPlayerStreams');
if (!(typeof BS === 'function')) { var simRaw = __require('./sim/index.js'); BS = __get(simRaw, 'BattleStream'); getP = __get(simRaw, 'getPlayerStreams'); }
if (!(typeof BS === 'function')) { throw new Error('BattleStream ctor not found'); }
var __bs = new BS();
var __streams = getP(__bs);
");
        dynamic bs = _engine.Script.__bs;
        dynamic streams = _engine.Script.__streams;
        _engine.Execute(@"
global.__out = [];
try { var m = __require('ts-chacha20'); (global.__out=global.__out||[]).push('dbg chacha:' + (typeof m) + ' ctor:' + (typeof m.Chacha20)); } catch(e) { (global.__out=global.__out||[]).push('dbg chacha require error:' + e); }
function __tap(s){
  try {
    if (s && typeof s.on === 'function') {
      s.on('data', function(m){ (global.__out = global.__out || []).push(String(m)); });
    }
  } catch(e) { (global.__out = global.__out || []).push('error ' + e); }
}
__tap(__streams.omniscient);
__tap(__streams.p1);
__tap(__streams.p2);
(async () => {
  try {
    while (true) {
      var m = await __streams.omniscient.read();
      if (!m) break;
      (global.__out = global.__out || []).push(String(m));
    }
  } catch (e) {
    (global.__out = global.__out || []).push('error ' + e);
  }
})();
");
        string battleId = $"b_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
        _battles[battleId] = streams;
        _battleStreams[battleId] = bs;
        var spec = new { formatid = format };
        var p1spec = new { name = p1Id, team = team1 };
        var p2spec = new { name = p2Id, team = team2 };
        string msg = $">start {JsonSerializer.Serialize(spec)}\n>player p1 {JsonSerializer.Serialize(p1spec)}\n>player p2 {JsonSerializer.Serialize(p2spec)}\n";
        streams.omniscient.write(msg);
        streams.omniscient.write("\n");
        OnEvent?.Invoke(JsonDocument.Parse("{\"event\":\"battle_started\"}").RootElement);
        TapOutputs(battleId);
        await Task.Delay(100);
        return battleId;
      } catch (Exception ex) {
        var json = JsonSerializer.Serialize(new { @event = "error", message = ex.Message });
        OnEvent?.Invoke(JsonDocument.Parse(json).RootElement);
        return "";
      }
    }
    public Task Choose(string battleId, string player, string choice) {
      if (_battles.TryGetValue(battleId, out var streams)) {
        dynamic ps = player == "p2" ? streams.p2 : streams.p1;
        ps.write(choice + "\n");
      }
      return Task.CompletedTask;
    }
    public void End(string battleId) {
      _battles.Remove(battleId);
      _battleStreams.Remove(battleId);
    }
  }
}
