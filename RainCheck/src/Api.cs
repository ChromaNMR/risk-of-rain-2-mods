// A way for other mods to keep their own data inside a RainCheck save. A mod calls Register once at startup
// (by reflection, so it needs no reference to RainCheck): onSave returns the data to store, onLoad gets it back
// when a save is loaded. The data sits in the save's <extras> element under the mod's id, so loading any save
// brings back that save's data, not a later one's. A handler that throws is logged and skipped; it can never
// stop a save or a load.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace RainCheck
{
    public static class Api
    {
        class Handler
        {
            public string Id;
            public Func<XElement> OnSave;
            public Action<XElement> OnLoad;
        }

        static readonly List<Handler> handlers = new List<Handler>();

        public static void Register(string id, Func<XElement> onSave, Action<XElement> onLoad)
        {
            if (string.IsNullOrEmpty(id)) return;
            handlers.RemoveAll(h => h.Id == id);
            handlers.Add(new Handler { Id = id, OnSave = onSave, OnLoad = onLoad });
            Plugin.Log.LogInfo("Registered save data for " + id);
        }

        // The player name a loaded character was saved under, or null if it didn't come from a save. It differs from the player's
        // own name when they changed it or took over someone else's character. Ready before onLoad is called.
        public static string SavedName(RoR2.CharacterMaster master) { return Loader.SavedName(master); }

        // Called by RainCheck when it writes a save. Returns null when no mod has anything to store.
        internal static XElement Collect()
        {
            var extras = new XElement("extras");
            foreach (var h in handlers.ToList())
            {
                if (h.OnSave == null) continue;
                try
                {
                    var data = h.OnSave();
                    if (data == null) continue;
                    var wrap = new XElement("mod", new XAttribute("id", h.Id));
                    wrap.Add(data);
                    extras.Add(wrap);
                }
                catch (Exception e) { Plugin.Log.LogError("Save data from " + h.Id + " failed and is left out: " + e); }
            }
            return extras.HasElements ? extras : null;
        }

        // Called by RainCheck once a loaded run has started. Mods with nothing in the save are not called.
        internal static void Restore(XElement extras)
        {
            if (extras == null) return;
            foreach (var h in handlers.ToList())
            {
                if (h.OnLoad == null) continue;
                var wrap = extras.Elements("mod").FirstOrDefault(m => (string)m.Attribute("id") == h.Id);
                var data = wrap == null ? null : wrap.Elements().FirstOrDefault();
                if (data == null) continue;
                try { h.OnLoad(data); }
                catch (Exception e) { Plugin.Log.LogError("Loading save data for " + h.Id + " failed: " + e); }
            }
        }
    }
}
