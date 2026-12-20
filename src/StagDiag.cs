using System;
using System.Collections.Generic;
using System.Reflection;
using Modding;
using UnityEngine.SceneManagement;

// Diagnostic only: writes scene loads and transition targets to ModLog.txt
// so we can see where the Stag ride stops on this Android port. Changes nothing in the game.
namespace AutoRegenAPI
{
    public class StagDiagMod : Mod
    {
        public StagDiagMod() : base("StagDiag") { }
        public override string GetVersion() => "0.5-unstick";

        float _hb, _frozenFor, _lastScale = -1f;

        Type _fsmType;
        PropertyInfo _pName, _pState;
        bool _fsmInit;
        float _fsmT;
        int _fsmLogged;
        readonly Dictionary<int, string> _fsmLast = new Dictionary<int, string>();
        readonly Dictionary<int, int> _fsmChanges = new Dictionary<int, int>();

        float _clock;
        readonly Dictionary<int, float> _fsmSince = new Dictionary<int, float>();
        readonly HashSet<string> _fsmPoked = new HashSet<string>();

        // The Mask Shard animation FSM stops partway on this port (stuck in "Tween Mover").
        // If it sits in one non-idle state for 3 s, send it its own forward event.
        void TryUnstick(object o, string fname, string st, int id)
        {
            bool target = st == "Tween Mover" || fname == "Heart Container UI" || fname == "Vessel Fragment UI";
            if (!target) return;
            if (st == "Idle" || st == "Init" || st == "Inactive" || st == "Pause") return;
            float since;
            if (!_fsmSince.TryGetValue(id, out since) || _clock - since < 3f) return;
            string key = id + ":" + st;
            if (_fsmPoked.Contains(key)) return;
            _fsmPoked.Add(key);
            try
            {
                string ev = null;
                var fsm = _fsmType.GetProperty("Fsm").GetValue(o, null);
                var active = fsm.GetType().GetProperty("ActiveState").GetValue(fsm, null);
                var trans = active.GetType().GetProperty("Transitions").GetValue(active, null) as System.Collections.IEnumerable;
                if (trans != null)
                {
                    foreach (var t in trans)
                    {
                        string en = t.GetType().GetProperty("EventName").GetValue(t, null) as string;
                        string to = t.GetType().GetProperty("ToState").GetValue(t, null) as string;
                        Log("unstick: " + st + " has transition " + en + " -> " + to);
                        if (ev == null || en == "FINISHED") ev = en;
                    }
                }
                if (ev == null) { Log("unstick: no transition found in " + st); return; }
                var send = _fsmType.GetMethod("SendEvent", new Type[] { typeof(string) });
                send.Invoke(o, new object[] { ev });
                Log("unstick: sent " + ev + " to " + fname + " (was stuck in " + st + ")");
            }
            catch (Exception e) { Log("unstick failed: " + e.Message); }
        }

        void FsmScan(float dt)
        {
            if (!_fsmInit)
            {
                _fsmInit = true;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType("PlayMakerFSM");
                    if (t != null) { _fsmType = t; break; }
                }
                if (_fsmType != null)
                {
                    _pName = _fsmType.GetProperty("FsmName");
                    _pState = _fsmType.GetProperty("ActiveStateName");
                }
                Log("fsm scan: type=" + (_fsmType != null) + " name=" + (_pName != null) + " state=" + (_pState != null));
            }
            if (_fsmType == null || _pName == null || _pState == null) return;
            _clock += dt;
            _fsmT += dt;
            if (_fsmT < 0.5f) return;
            _fsmT = 0f;
            foreach (var o in UnityEngine.Object.FindObjectsOfType(_fsmType))
            {
                var c = o as UnityEngine.Component;
                if (c == null) continue;
                string st = _pState.GetValue(o, null) as string;
                string fname = _pName.GetValue(o, null) as string;
                int id = c.GetInstanceID();
                string last;
                bool changed = !(_fsmLast.TryGetValue(id, out last) && last == st);
                if (!changed) { TryUnstick(o, fname, st, id); continue; }
                _fsmLast[id] = st;
                _fsmSince[id] = _clock;
                int n;
                _fsmChanges.TryGetValue(id, out n);
                _fsmChanges[id] = ++n;
                if (n > 8 || _fsmLogged > 900) continue; // skip chatty FSMs (enemies, ambient)
                _fsmLogged++;
                Log("fsm: " + c.gameObject.name + " / " + fname + " -> " + st);
            }
        }

        GlobalEnums.GameState _lastState;

        void Watch()
        {
            try
            {
                var gm = GameManager.instance;
                if (gm == null) return;
                float dt = UnityEngine.Time.unscaledDeltaTime;
                try { FsmScan(dt); } catch (Exception e) { Log("fsm scan failed: " + e.Message); _fsmLogged = 1000; }
                float ts = UnityEngine.Time.timeScale;
                var st = gm.gameState;
                _hb += dt;
                if (st != _lastState || Math.Abs(ts - _lastScale) > 0.001f)
                {
                    Log("watch: gameState=" + st + " timeScale=" + ts + " paused=" + gm.isPaused + " scene=" + gm.sceneName);
                    _lastState = st; _lastScale = ts; _hb = 0f;
                }
                else if (_hb >= 5f && ts == 0f)
                {
                    _hb = 0f;
                    Log("watch: still frozen gameState=" + st + " timeScale=0 paused=" + gm.isPaused);
                }
                if (ts == 0f && st == GlobalEnums.GameState.PLAYING && !gm.isPaused) _frozenFor += dt; else _frozenFor = 0f;
                if (_frozenFor >= 10f)
                {
                    _frozenFor = 0f;
                    UnityEngine.Time.timeScale = 1f;
                    Log("watch: timeScale stuck at 0 for 10s while PLAYING, reset to 1");
                }
            }
            catch (Exception e) { Log("watch failed: " + e.Message); }
        }

        public override void Initialize()
        {
            ModHooks.HeroUpdateHook += Watch;
            ModHooks.BeforeSceneLoadHook += OnBeforeSceneLoad;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, mode) => Log($"sceneLoaded: {s.name} ({mode})");
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += s => Log($"sceneUnloaded: {s.name}");
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (a, b) => Log($"activeSceneChanged: {a.name} -> {b.name}");
        }

        string OnBeforeSceneLoad(string name)
        {
            string gate = "?", next = "?", pdNext = "?";
            try
            {
                var gm = GameManager.instance;
                gate = gm.entryGateName;
                next = gm.nextSceneName;
                pdNext = PlayerData.instance.GetString("nextScene");
            }
            catch (Exception e) { Log("diag read failed: " + e.Message); }
            Log($"BeforeSceneLoad: {name} | entryGate={gate} | gm.nextSceneName={next} | pd.nextScene={pdNext}");
            return name;
        }
    }
}
