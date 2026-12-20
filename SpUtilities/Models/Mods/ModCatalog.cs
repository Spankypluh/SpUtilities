using SpUtilities.Tools;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace SpUtilities.Models.Mods
{
    internal static class ModCatalog
    {
        private static bool _registered;

        public static void RegisterAll()
        {
            if (_registered) return;
            _registered = true;

            List<KeyValuePair<SpModAttribute, Type>> entries = [];

            try
            {
                foreach (Type type in typeof(ModCatalog).Assembly.GetTypes())
                {
                    SpModAttribute attribute = type.GetCustomAttribute<SpModAttribute>();
                    if (attribute == null) continue;

                    entries.Add(new KeyValuePair<SpModAttribute, Type>(attribute, type));
                }
            }
            catch (Exception ex)
            {
                Logging.Error($"[MODS] scan failed: {ex}");
                return;
            }

            entries.Sort(Compare);

            for (int i = 0; i < entries.Count; i++)
            {
                RegisterOne(entries[i].Key, entries[i].Value);
            }
        }

        private static void RegisterOne(SpModAttribute attribute, Type type)
        {
            try
            {
                MethodInfo enableMethod = Find(type, "Enable", Type.EmptyTypes);
                MethodInfo disableMethod = Find(type, "Disable", Type.EmptyTypes);
                MethodInfo tickMethod = Find(type, "Tick", new Type[] { typeof(bool) });

                if (enableMethod == null && disableMethod == null && tickMethod == null)
                {
                    Logging.Error($"[MODS] {attribute.Name} ({type.Name}) defines no Enable, Disable or Tick.");
                    return;
                }

                Action enable = enableMethod != null ? (Action)Delegate.CreateDelegate(typeof(Action), enableMethod) : null;
                Action disable = disableMethod != null ? (Action)Delegate.CreateDelegate(typeof(Action), disableMethod) : null;
                Action<bool> tick = tickMethod != null ? (Action<bool>)Delegate.CreateDelegate(typeof(Action<bool>), tickMethod) : null;

                ModRegistry.Register(attribute.Name, enable, disable, tick, attribute.HasToggle);
            }
            catch (Exception ex)
            {
                Logging.Error($"[MODS] {attribute.Name} could not be registered: {ex}");
            }
        }

        private static int Compare(KeyValuePair<SpModAttribute, Type> a, KeyValuePair<SpModAttribute, Type> b)
        {
            int byOrder = a.Key.Order.CompareTo(b.Key.Order);
            return byOrder != 0 ? byOrder : string.CompareOrdinal(a.Key.Name, b.Key.Name);
        }

        private static MethodInfo Find(Type type, string name, Type[] parameters)
        {
            return type.GetMethod(
                name,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                null,
                parameters,
                null);
        }
    }
}
