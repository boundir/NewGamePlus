using System.Collections.Generic;
using Verse;

namespace Boundir.NewGamePlus
{
    /// <summary>
    /// What every profile shares: the bills, and which profile is active.
    /// </summary>
    public class PersistentData : IExposable
    {
        public const int CurrentVersion = 2;

        private const int FirstVersionWithProfiles = 2;

        public int version = CurrentVersion;

        public string activeProfile;

        /// <summary>
        /// Profile id to file name, as last seen. Tells the original from a file copied by hand, which carries the same id.
        /// </summary>
        public Dictionary<string, string> profileNames = new Dictionary<string, string>();

        public List<BenchBillPreset> billLibrary = new List<BenchBillPreset>();

        public List<ColonyBillCapture> billCaptures = new List<ColonyBillCapture>();

        public int billStamp;

        public List<NamedStorageSettings> storageLibrary = new List<NamedStorageSettings>();

        // True in a fresh instance, false when loading a file written before open filters existed.
        public bool openFiltersMigrated = true;

        /// <summary>
        /// The profile contents of a file written before profiles existed. Null otherwise, and never written back.
        /// </summary>
        public Profile legacyProfile;

        public void ExposeData()
        {
            // Files written before profiles carry no version at all.
            Scribe_Values.Look(ref version, "version", 1, forceSave: true);
            Scribe_Values.Look(ref activeProfile, "activeProfile");
            Scribe_Collections.Look(ref profileNames, "profileNames", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref billLibrary, "billLibrary", LookMode.Deep);
            Scribe_Collections.Look(ref billCaptures, "billCaptures", LookMode.Deep);
            Scribe_Collections.Look(ref storageLibrary, "storageLibrary", LookMode.Deep);
            Scribe_Values.Look(ref openFiltersMigrated, "openFiltersMigrated", false);

            if (Scribe.mode == LoadSaveMode.LoadingVars && version < FirstVersionWithProfiles)
            {
                legacyProfile = new Profile();
            }

            if (Scribe.mode != LoadSaveMode.Saving)
            {
                legacyProfile?.ExposeData();
            }

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                version = CurrentVersion;
                profileNames = profileNames ?? new Dictionary<string, string>();

                billLibrary = billLibrary ?? new List<BenchBillPreset>();
                if (billLibrary.RemoveAll(p => p == null || p.benchDef == null || p.bills.Count == 0) > 0)
                {
                    PersistentStore.NotifyPrunedOnLoad();
                }

                billCaptures = billCaptures ?? new List<ColonyBillCapture>();
                if (billCaptures.RemoveAll(c => c == null || c.benches.Count == 0) > 0)
                {
                    PersistentStore.NotifyPrunedOnLoad();
                }

                storageLibrary = storageLibrary ?? new List<NamedStorageSettings>();
                storageLibrary.RemoveAll(e => e == null || e.name.NullOrEmpty());

                billStamp++;
            }
        }
    }
}
