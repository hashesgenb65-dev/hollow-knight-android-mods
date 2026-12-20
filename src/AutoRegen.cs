using System;
using System.Collections.Generic;
using Modding;
using UnityEngine;
using UnityEngine.SceneManagement;

// Modding API port of "HollowKnight.AutoRegen" (original by Aaron Daw, BepInEx plugin).
// Rewritten from scratch: no BepInEx, no Harmony. Uses ModHooks only.
namespace AutoRegenAPI
{
    public class GlobalSettings
    {
        public bool Enabled = true;
        public int SecondsIndex = 1;      // index into Seconds[]
        public int SoulIndex = 0;         // index into SoulCosts[]
        public bool Environmental = true; // regen after hazard damage (spikes, acid...)
        public bool Enemy = true;         // regen after enemy damage
        public bool Boss = false;         // regen after damage in boss rooms
    }

    public class AutoRegenMod : Mod, IGlobalSettings<GlobalSettings>, IMenuMod
    {
        static readonly int[] Seconds = { 2, 4, 6, 8, 10 };
        static readonly int[] SoulCosts = { 0, 11, 33 };

        static readonly HashSet<string> BossScenes = new HashSet<string>
        {
            "Crossroads_04","Crossroads_09","Crossroads_10","Fungus1_04","Fungus2_15","Ruins1_24",
            "Mines_18","Mines_32","Waterways_12","Waterways_05","Abyss_19","Deepnest_East_Hornet",
            "Ruins2_03","Fungus3_archive_02","Deepnest_32","Fungus3_23","Grimm_Main_Tent","Ruins2_11",
            "Hive_05","Fungus2_32","RestingGrounds_02","Cliffs_02","Fungus3_40","Fungus1_35",
            "Deepnest_40","Deepnest_East_10","Dream_01_False_Knight","Dream_02_Mage_Lord",
            "Dream_03_Infected_Knight","Dream_04_White_Defender","Dream_Mighty_Zote",
            "Grimm_Nightmare","Dream_Final_Boss","Room_Final_Boss_Core"
        };

        GlobalSettings _s = new GlobalSettings();
        float _timer;
        bool _eligible; // last damage came from an enabled source

        public AutoRegenMod() : base("AutoRegen") { }
        public override string GetVersion() => "1.0.0-api";
        public bool ToggleButtonInsideMenu => false;

        public void OnLoadGlobal(GlobalSettings s) => _s = s ?? new GlobalSettings();
        public GlobalSettings OnSaveGlobal() => _s;

        public override void Initialize()
        {
            ModHooks.AfterTakeDamageHook += OnDamage;
            ModHooks.HeroUpdateHook += OnUpdate;
            ModHooks.BeforeSceneLoadHook += OnScene;
        }

        string OnScene(string name) { _timer = 0f; return name; }

        int OnDamage(int hazardType, int damage)
        {
            if (damage > 0)
            {
                bool boss = BossScenes.Contains(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                if (boss) _eligible = _s.Boss;
                else if (hazardType > 1) _eligible = _s.Environmental; // spikes, acid, lava, pits
                else _eligible = _s.Enemy;
                _timer = 0f;
            }
            return damage;
        }

        void OnUpdate()
        {
            if (!_s.Enabled || !_eligible) return;
            var gm = GameManager.instance;
            var hc = HeroController.instance;
            var pd = PlayerData.instance;
            if (gm == null || hc == null || pd == null || gm.isPaused) return;
            if (pd.GetInt("health") <= 0 || pd.GetInt("health") >= pd.GetInt("maxHealth")) { _eligible = false; return; }

            _timer += Time.deltaTime;
            float interval = Seconds[_s.SecondsIndex];
            if (pd.GetInt("health") == 1) interval *= 0.5f; // critical-health boost
            if (_timer < interval) return;

            int cost = SoulCosts[_s.SoulIndex];
            if (cost > 0)
            {
                if (pd.GetInt("MPCharge") < cost) return; // not enough SOUL, keep waiting
                hc.TakeMP(cost);
            }
            _timer = 0f;
            hc.AddHealth(1);
        }

        public List<IMenuMod.MenuEntry> GetMenuData(IMenuMod.MenuEntry? toggle)
        {
            string[] onOff = { "Off", "On" };
            return new List<IMenuMod.MenuEntry>
            {
                new IMenuMod.MenuEntry("Auto Regeneration", onOff, "", i => _s.Enabled = i == 1, () => _s.Enabled ? 1 : 0),
                new IMenuMod.MenuEntry("Seconds per Mask", new[]{"2","4","6","8","10"}, "", i => _s.SecondsIndex = i, () => _s.SecondsIndex),
                new IMenuMod.MenuEntry("SOUL per Mask", new[]{"0","11","33"}, "", i => _s.SoulIndex = i, () => _s.SoulIndex),
                new IMenuMod.MenuEntry("Environmental Damage", onOff, "", i => _s.Environmental = i == 1, () => _s.Environmental ? 1 : 0),
                new IMenuMod.MenuEntry("Enemy Damage", onOff, "", i => _s.Enemy = i == 1, () => _s.Enemy ? 1 : 0),
                new IMenuMod.MenuEntry("Boss Damage", onOff, "", i => _s.Boss = i == 1, () => _s.Boss ? 1 : 0),
            };
        }
    }
}
