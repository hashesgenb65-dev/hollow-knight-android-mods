using System;
using System.Collections.Generic;
using Modding;
using UnityEngine;

namespace AutoRegenAPI
{
    public class StagTravelMod : Mod, IMenuMod
    {
        class Station
        {
            public string Name, Scene;
            public Station(string n, string s) { Name = n; Scene = s; }
        }

        static readonly Station[] Stations =
        {
            new Station("Dirtmouth", "Room_Town_Stag_Station"),
            new Station("Forgotten Crossroads", "Crossroads_47"),
            new Station("Greenpath", "Fungus1_16_alt"),
            new Station("Queen's Station ?", "Fungus2_02"),
            new Station("Queen's Gardens ?", "Fungus3_40"),
            new Station("City Storerooms", "Ruins1_29"),
            new Station("Resting Grounds", "RestingGrounds_09"),
            new Station("Distant Village", "Deepnest_09"),
            new Station("Hidden Station ?", "Abyss_22"),
            new Station("Stag Nest ?", "Cliffs_03"),
        };

        int _sel;
        int _mode;
        int _probeStep = -1;
        bool _haveGate;
        Vector3 _gatePos;
        float _probeT;
        Station _pending;
        Station _awaiting;
        float _wait;

        public StagTravelMod() : base("StagTravel") { }
        public override string GetVersion() => "0.6";
        public bool ToggleButtonInsideMenu => false;

        public override void Initialize()
        {
            ModHooks.HeroUpdateHook += Tick;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            Log("StagTravel 0.6 ready");
        }

        public List<IMenuMod.MenuEntry> GetMenuData(IMenuMod.MenuEntry? toggle)
        {
            Log("menu: opened");
            var names = new string[Stations.Length];
            for (int i = 0; i < names.Length; i++) names[i] = Stations[i].Name;
            return new List<IMenuMod.MenuEntry>
            {
                new IMenuMod.MenuEntry("Destination", names, "",
                    i => { _sel = i; Log("menu: destination = " + Stations[i].Name); }, () => _sel),
                new IMenuMod.MenuEntry("Travel", new[] { "Ready", "Go" }, "Pick a destination, then set this to Go",
                    i => { Log("menu: travel value = " + i); if (i == 1) Go(); }, () => 0),
                new IMenuMod.MenuEntry("Arrival", new[] { "Stag door", "Left gate", "Right gate" }, "Where you appear",
                    i => { _mode = i; Log("menu: arrival mode = " + i); }, () => _mode),
            };
        }

        void Go()
        {
            Log("Go() called");
            try
            {
                var gm = GameManager.instance;
                Log("gm=" + (gm != null) + " hero=" + (HeroController.instance != null) +
                    " state=" + (gm != null ? gm.gameState.ToString() : "?"));
                if (_pending != null) { Log("Travel: already travelling"); return; }
                if (gm == null || HeroController.instance == null ||
                    (gm.gameState != GlobalEnums.GameState.PAUSED && gm.gameState != GlobalEnums.GameState.PLAYING))
                {
                    Log("Travel: load a save first");
                    return;
                }
                _pending = Stations[_sel];
                _wait = 0f;
                Log("Travel: " + _pending.Name + " -> " + _pending.Scene + " queued");
                try { UIManager.instance.UIClosePauseMenu(); Log("pause menu closed"); }
                catch (Exception e) { Log("close pause failed: " + e.Message); }
                try { gm.isPaused = false; } catch (Exception e) { Log("isPaused failed: " + e.Message); }
                try { gm.TimePasses(); Log("time resumed"); } catch (Exception e) { Log("TimePasses failed: " + e.Message); }
                try { Time.timeScale = 1f; } catch (Exception e) { Log("timeScale failed: " + e.Message); }
                try { gm.SetState(GlobalEnums.GameState.PLAYING); } catch (Exception e) { Log("SetState failed: " + e.Message); }
            }
            catch (Exception e) { Log("Go failed: " + e); _pending = null; }
        }

        string WantedGate()
        {
            return _mode == 1 ? "left1" : _mode == 2 ? "right1" : "door_stagExit";
        }

        void Probe()
        {
            if (_probeStep < 0 || _probeStep >= 4) return;
            _probeT += Time.unscaledDeltaTime;
            if (_probeT < 3f) return;
            _probeT = 0f;
            _probeStep++;
            try
            {
                var gm = GameManager.instance;
                var hc = HeroController.instance;
                var pos = hc.transform.position;
                Log("state +" + (_probeStep * 3) + "s: gameState=" + gm.gameState + " timeScale=" + Time.timeScale +
                    " heroActive=" + hc.gameObject.activeSelf + " heroPos=" + pos.x.ToString("F1") + "," + pos.y.ToString("F1") +
                    " scene=" + gm.sceneName);
            }
            catch (Exception e) { Log("probe failed: " + e.Message); }
            if (_probeStep == 1) Rescue();
        }

        void Rescue()
        {
            try
            {
                var gm = GameManager.instance;
                var hc = HeroController.instance;
                if (gm.gameState == GlobalEnums.GameState.PLAYING) { Log("rescue: state already PLAYING, nothing to do"); return; }
                Log("rescue: state is " + gm.gameState + ", finishing the entry by hand");
                try { Time.timeScale = 1f; } catch (Exception e) { Log("rescue timeScale failed: " + e.Message); }
                try { if (_haveGate) { hc.transform.position = _gatePos + new Vector3(0f, 1f, 0f); Log("rescue: hero moved to gate"); } }
                catch (Exception e) { Log("rescue move failed: " + e.Message); }
                try { hc.gameObject.SetActive(true); } catch (Exception e) { Log("rescue activate failed: " + e.Message); }
                try { hc.RegainControl(); Log("rescue: RegainControl ok"); } catch (Exception e) { Log("rescue RegainControl failed: " + e.Message); }
                try { hc.StartAnimationControl(); Log("rescue: StartAnimationControl ok"); } catch (Exception e) { Log("rescue StartAnimationControl failed: " + e.Message); }
                try { gm.FadeSceneIn(); Log("rescue: FadeSceneIn ok"); } catch (Exception e) { Log("rescue FadeSceneIn failed: " + e.Message); }
                try { gm.FinishedEnteringScene(); Log("rescue: FinishedEnteringScene ok"); } catch (Exception e) { Log("rescue FinishedEnteringScene failed: " + e.Message); }
                try { gm.SetState(GlobalEnums.GameState.PLAYING); Log("rescue: state set to PLAYING"); } catch (Exception e) { Log("rescue SetState failed: " + e.Message); }
            }
            catch (Exception e) { Log("rescue failed: " + e); }
        }

        void Tick()
        {
            Probe();
            if (_pending == null) return;
            try
            {
                _wait += Time.unscaledDeltaTime;
                if (_wait < 0.8f) return;
                var st = _pending;
                _pending = null;
                Log("Travel: starting transition to " + st.Scene + " via " + WantedGate());
                _awaiting = st;
                GameManager.instance.entryGateName = WantedGate();
                Time.timeScale = 1f;
                GameManager.instance.BeginSceneTransition(new GameManager.SceneLoadInfo
                {
                    SceneName = st.Scene,
                    EntryGateName = WantedGate(),
                    HeroLeaveDirection = GlobalEnums.GatePosition.door,
                    EntryDelay = 0f,
                    Visualization = GameManager.SceneLoadVisualizations.Default,
                    AlwaysUnloadUnusedAssets = true,
                    PreventCameraFadeOut = false,
                    WaitForSceneTransitionCameraFade = true,
                });
            }
            catch (Exception e) { Log("transition failed: " + e); _pending = null; }
        }
        void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (_awaiting == null || scene.name != _awaiting.Scene) return;
            _awaiting = null;
            try
            {
                var gm = GameManager.instance;
                string chosen = null, firstDoor = null, first = null;
                var list = TransitionPoint.TransitionPoints;
                Log("gates in " + scene.name + ": " + (list == null ? 0 : list.Count));
                if (list != null)
                {
                    foreach (var tp in list)
                    {
                        if (tp == null || tp.gameObject.scene.name != scene.name) continue;
                        Log("  gate: " + tp.name);
                        if (first == null) first = tp.name;
                        if (firstDoor == null && tp.name.StartsWith("door")) firstDoor = tp.name;
                        if (tp.name == WantedGate()) { chosen = tp.name; _gatePos = tp.transform.position; _haveGate = true; }
                    }
                }
                if (chosen == null) chosen = firstDoor ?? first;
                Log("entryGateName was '" + gm.entryGateName + "', using '" + chosen + "'");
                if (chosen != null) gm.entryGateName = chosen;
                _probeStep = 0;
                _probeT = 0f;
            }
            catch (Exception e) { Log("gate check failed: " + e); }
        }
    }
}
