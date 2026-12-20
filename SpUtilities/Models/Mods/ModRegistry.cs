using GorillaGameModes;
using GorillaLocomotion;
using SpUtilities.Tools;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpUtilities.Models.Mods
{
    internal static class ModRegistry
    {
        private const float JoinGraceSeconds = 5f;

        private static readonly string[] JoinSensitive = { "Tag All", "Tag Self" };

        private static readonly List<ModDefinition> Mods = [];
        private static readonly HashSet<ModDefinition> Suspended = new HashSet<ModDefinition>();
        private static bool _registered;
        private static bool _wasInRoom;
        private static float _graceUntil;

        public static IReadOnlyList<ModDefinition> All => Mods;

        public static void RegisterDefaults()
        {
            if (_registered) return;

            _registered = true;
            ModCatalog.RegisterAll();
        }

        public static ModDefinition Register(string name, Action enable = null, Action disable = null, Action<bool> tick = null, bool hasToggle = true)
        {
            ModDefinition mod = new ModDefinition(name, enable, disable, tick, hasToggle);
            Mods.Add(mod);
            return mod;
        }

        public static void Toggle(ModDefinition mod) => SetEnabled(mod, !mod.Enabled, true);

        public static void SetEnabled(ModDefinition mod, bool enabled, bool persist = true)
        {
            if (mod == null || mod.Enabled == enabled) return;


            bool wasSuspended = Suspended.Remove(mod);

            mod.Enabled = enabled;

            try
            {
                if (enabled) mod.Enable?.Invoke();
                else if (!wasSuspended) mod.Disable?.Invoke();
            }
            catch (Exception ex)
            {
                Fault(mod, ex);
                return;
            }

            if (persist) ModConfig.SetModState(mod.Name, enabled);

            Logging.Info($"Mod '{mod.Name}' {(enabled ? "enabled" : "disabled")}.");
        }

        public static void RestoreSaved()
        {
            for (int i = 0; i < Mods.Count; i++)
            {
                ModDefinition mod = Mods[i];
                if (ModConfig.GetModState(mod.Name))
                    SetEnabled(mod, true, false);
            }
        }

        public static void Tick(bool uiOpen)
        {
            UpdateJoinGrace();

            for (int i = 0; i < Mods.Count; i++)
            {
                ModDefinition mod = Mods[i];
                if (!mod.Enabled || mod.Tick == null) continue;
                if (Suspended.Contains(mod)) continue;

                try
                {
                    mod.Tick(uiOpen);
                }
                catch (Exception ex)
                {
                    Fault(mod, ex);
                }
            }
        }

        private static void UpdateJoinGrace()
        {
            NetworkSystem network = NetworkSystem.Instance;
            bool inRoom = network != null && network.InRoom;

            if (inRoom && !_wasInRoom)
            {
                _graceUntil = Time.time + JoinGraceSeconds;
                SuspendJoinSensitive();
            }
            else if (!inRoom && _wasInRoom)
            {
                _graceUntil = 0f;
                ResumeSuspended();
            }
            else if (inRoom && Suspended.Count > 0 && Time.time >= _graceUntil)
            {
                ResumeSuspended();
            }

            _wasInRoom = inRoom;
        }

        private static bool IsJoinSensitive(ModDefinition mod)
        {
            for (int i = 0; i < JoinSensitive.Length; i++)
            {
                if (string.Equals(mod.Name, JoinSensitive[i], StringComparison.Ordinal)) return true;
            }

            return false;
        }

        private static void SuspendJoinSensitive()
        {
            for (int i = 0; i < Mods.Count; i++)
            {
                ModDefinition mod = Mods[i];
                if (!mod.Enabled || !IsJoinSensitive(mod) || Suspended.Contains(mod)) continue;

                try
                {
                    mod.Disable?.Invoke();
                    Suspended.Add(mod);
                }
                catch (Exception ex)
                {
                    Fault(mod, ex);
                }
            }
        }

        private static void ResumeSuspended()
        {
            if (Suspended.Count == 0) return;

            List<ModDefinition> resume = new List<ModDefinition>(Suspended);
            Suspended.Clear();

            for (int i = 0; i < resume.Count; i++)
            {
                ModDefinition mod = resume[i];
                if (!mod.Enabled) continue;

                try
                {
                    mod.Enable?.Invoke();
                }
                catch (Exception ex)
                {
                    Fault(mod, ex);
                }
            }
        }

        private static void Fault(ModDefinition mod, Exception ex)
        {
            Suspended.Remove(mod);
            mod.Enabled = false;

            try
            {
                mod.Disable?.Invoke();
            }
            catch
            {
            }

            Logging.Error($"Mod '{mod.Name}' failed and is off: {ex}");
        }
    }
}
