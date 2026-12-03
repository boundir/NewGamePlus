using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class PersistentStore
    {
        public const int MaxProfileNameLength = 40;

        private const string FirstProfileName = "Main";

        private static readonly string[] ReservedFileNames =
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        private static PersistentData data;
        private static readonly List<Profile> profiles = new List<Profile>();
        private static Profile active;
        private static bool loaded;
        private static bool prunedOnLoad;

        // Set while the contents of a data file from before profiles exist only in memory. That file is not rewritten until they are in a profile file.
        private static Profile unsavedLegacy;

        /// <summary>
        /// Called from PostLoadInit when entries pointing to removed mods were dropped, so the load rewrites the file once and the errors do not repeat every launch.
        /// </summary>
        public static void NotifyPrunedOnLoad()
        {
            prunedOnLoad = true;
        }

        public static PersistentData Data
        {
            get
            {
                EnsureLoaded();
                return data;
            }
        }

        public static Profile Profile
        {
            get
            {
                EnsureLoaded();
                return active;
            }
        }

        public static GeneralSettings General => Profile.general;

        public static List<Profile> Profiles
        {
            get
            {
                EnsureLoaded();
                return profiles;
            }
        }

        public static string FolderPath
        {
            get
            {
                // Mirrors the private GenFilePaths.FolderUnderSaveData.
                string folder = Path.Combine(GenFilePaths.SaveDataFolderPath, "NewGamePlus");
                Directory.CreateDirectory(folder);
                return folder;
            }
        }

        public static string FilePath => Path.Combine(FolderPath, "NewGamePlusData.xml");

        public static string ProfilesFolderPath
        {
            get
            {
                string folder = Path.Combine(FolderPath, "Profiles");
                Directory.CreateDirectory(folder);
                return folder;
            }
        }

        private static string ProfilePath(string name)
        {
            return Path.Combine(ProfilesFolderPath, name + ".xml");
        }

        public static void EnsureLoaded()
        {
            if (loaded)
            {
                return;
            }

            loaded = true;
            profiles.Clear();

            bool sharedPruned = LoadShared();
            LoadProfiles();

            bool sharedNeedsSave = sharedPruned;
            if (data.legacyProfile != null)
            {
                BackUpFileWrittenBeforeProfiles();
                sharedNeedsSave = true;
            }

            if (profiles.Count == 0)
            {
                CreateFirstProfile();
            }

            data.legacyProfile = null;
            MarkGeneralValuesMoved();

            active = Find(data.activeProfile) ?? profiles[0];
            if (data.activeProfile != active.id)
            {
                data.activeProfile = active.id;
                sharedNeedsSave = true;
            }

            if (RememberProfileNames())
            {
                sharedNeedsSave = true;
            }

            if (sharedNeedsSave)
            {
                SaveShared();
            }
        }

        private static bool LoadShared()
        {
            data = new PersistentData();
            prunedOnLoad = false;

            try
            {
                if (!File.Exists(FilePath))
                {
                    return false;
                }

                Scribe.loader.InitLoading(FilePath);
                try
                {
                    PersistentData loadedData = null;
                    Scribe_Deep.Look(ref loadedData, "data");
                    Scribe.loader.FinalizeLoading();

                    if (loadedData != null)
                    {
                        data = loadedData;
                    }
                }
                catch
                {
                    Scribe.ForceStop();
                    throw;
                }
            }
            catch (Exception e)
            {
                string backupPath = BackupUnreadableFile();
                Log.Warning("[NewGamePlus] Could not load persistent data from " + FilePath + ", starting fresh."
                    + (backupPath != null ? " The unreadable file was kept as " + backupPath + "." : "") + " " + e);
                data = new PersistentData();
                return false;
            }

            return prunedOnLoad;
        }

        private static void LoadProfiles()
        {
            string[] paths;
            try
            {
                paths = Directory.GetFiles(ProfilesFolderPath, "*.xml");
            }
            catch (Exception e)
            {
                Log.Warning("[NewGamePlus] Could not list the profiles in " + ProfilesFolderPath + ". " + e.Message);
                return;
            }

            foreach (string path in paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                Profile profile = ReadProfileFile(path, out bool needsSave);
                if (profile == null)
                {
                    continue;
                }

                Profile holder = Find(profile.id);
                if (profile.id.NullOrEmpty())
                {
                    profile.id = NewId();
                    needsSave = true;
                }
                else if (holder != null)
                {
                    // Two files carry one id, so one of them was copied by hand. The file last seen under that id keeps it.
                    if (IsKnownUnderItsId(profile) && !IsKnownUnderItsId(holder))
                    {
                        holder.id = NewId();
                        SaveProfile(holder);
                    }
                    else
                    {
                        profile.id = NewId();
                        needsSave = true;
                    }
                }

                profiles.Add(profile);
                if (needsSave)
                {
                    SaveProfile(profile);
                }
            }
        }

        private static bool IsKnownUnderItsId(Profile profile)
        {
            return data.profileNames.TryGetValue(profile.id, out string name) && string.Equals(name, profile.name, StringComparison.OrdinalIgnoreCase);
        }

        private static bool RememberProfileNames()
        {
            bool changed = data.profileNames.Count != profiles.Count;
            for (int i = 0; i < profiles.Count && !changed; i++)
            {
                changed = !data.profileNames.TryGetValue(profiles[i].id, out string name) || name != profiles[i].name;
            }

            if (changed)
            {
                data.profileNames.Clear();
                foreach (Profile profile in profiles)
                {
                    data.profileNames[profile.id] = profile.name;
                }
            }

            return changed;
        }

        /// <summary>
        /// Reads a profile file that appeared after startup. A profile already listed keeps its id over the newcomer.
        /// </summary>
        private static Profile TryLoadProfile(string path)
        {
            Profile profile = ReadProfileFile(path, out bool needsSave);
            if (profile == null)
            {
                return null;
            }

            if (profile.id.NullOrEmpty() || Find(profile.id) != null)
            {
                profile.id = NewId();
                needsSave = true;
            }

            profiles.Add(profile);
            if (needsSave)
            {
                SaveProfile(profile);
            }

            return profile;
        }

        private static Profile ReadProfileFile(string path, out bool pruned)
        {
            Profile profile = null;
            prunedOnLoad = false;
            pruned = false;

            try
            {
                Scribe.loader.InitLoading(path);
                try
                {
                    Scribe_Deep.Look(ref profile, "profile");
                    Scribe.loader.FinalizeLoading();
                }
                catch
                {
                    Scribe.ForceStop();
                    throw;
                }
            }
            catch (Exception e)
            {
                Log.Warning("[NewGamePlus] Could not read the profile file " + path + ". It is left as it is and not listed. " + e);
                return null;
            }

            if (profile == null)
            {
                Log.Warning("[NewGamePlus] The file " + path + " does not hold a profile. It is left as it is and not listed.");
                return null;
            }

            profile.name = Path.GetFileNameWithoutExtension(path);
            pruned = prunedOnLoad;
            return profile;
        }

        private static void CreateFirstProfile()
        {
            Settings modSettings = NewGamePlus.settings;
            bool fromOlderVersion = data.legacyProfile != null || modSettings?.legacyGeneral != null;

            Profile first = data.legacyProfile ?? new Profile();
            if (modSettings?.legacyGeneral != null)
            {
                first.general = modSettings.legacyGeneral;
            }

            first.name = FirstProfileName;
            first.id = NewId();
            profiles.Add(first);
            data.activeProfile = first.id;

            if (!SaveProfile(first))
            {
                if (data.legacyProfile != null)
                {
                    unsavedLegacy = first;
                }

                return;
            }

            if (fromOlderVersion)
            {
                Log.Message("[NewGamePlus] Moved the stored setup into the profile \"" + FirstProfileName + "\" (" + ProfilePath(FirstProfileName) + ").");
            }
        }

        private static void MarkGeneralValuesMoved()
        {
            Settings modSettings = NewGamePlus.settings;
            if (modSettings == null || modSettings.generalMovedToProfile)
            {
                return;
            }

            // Only once a profile file holds them; until then the settings file keeps writing them.
            if (!profiles.Any(p => File.Exists(ProfilePath(p.name))))
            {
                return;
            }

            modSettings.generalMovedToProfile = true;
            modSettings.legacyGeneral = null;

            try
            {
                modSettings.Write();
            }
            catch (Exception e)
            {
                Log.Warning("[NewGamePlus] Could not update the mod settings file after moving the General values into a profile. " + e.Message);
            }
        }

        private static void BackUpFileWrittenBeforeProfiles()
        {
            try
            {
                string backupPath = Path.Combine(FolderPath, "NewGamePlusData.before-profiles.bak.xml");
                if (!File.Exists(backupPath))
                {
                    File.Copy(FilePath, backupPath);
                    Log.Message("[NewGamePlus] Kept the data file from before profiles as " + backupPath + ".");
                }
            }
            catch (Exception e)
            {
                Log.Warning("[NewGamePlus] Could not back up " + FilePath + " before moving its contents into a profile. " + e.Message);
            }
        }

        private static string BackupUnreadableFile()
        {
            try
            {
                string backupPath = Path.Combine(
                    Path.GetDirectoryName(FilePath),
                    "NewGamePlusData-corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".xml.bak");
                File.Copy(FilePath, backupPath, overwrite: true);
                return backupPath;
            }
            catch
            {
                return null;
            }
        }

        private static string NewId()
        {
            return Guid.NewGuid().ToString("N");
        }

        public static Profile Find(string id)
        {
            if (id.NullOrEmpty())
            {
                return null;
            }

            for (int i = 0; i < profiles.Count; i++)
            {
                if (profiles[i].id == id)
                {
                    return profiles[i];
                }
            }

            return null;
        }

        private static bool ScribeIsBusy(string what)
        {
            if (Scribe.mode == LoadSaveMode.Inactive)
            {
                return false;
            }

            Log.Warning("[NewGamePlus] Skipped " + what + ": another scribe operation is in progress.");
            return true;
        }

        /// <summary>
        /// Writes what every profile shares, and the active profile.
        /// </summary>
        public static void Save()
        {
            EnsureLoaded();

            if (ScribeIsBusy("saving persistent data"))
            {
                return;
            }

            SaveShared();
            SaveProfile(active);
        }

        public static void SaveIfLoaded()
        {
            if (loaded)
            {
                Save();
            }
        }

        public static bool SaveShared()
        {
            if (ScribeIsBusy("saving persistent data"))
            {
                return false;
            }

            if (unsavedLegacy != null)
            {
                if (!SaveProfile(unsavedLegacy))
                {
                    return false;
                }

                unsavedLegacy = null;
            }

            RememberProfileNames();

            try
            {
                SafeSaver.Save(FilePath, "NewGamePlusData", delegate
                {
                    PersistentData toSave = data;
                    Scribe_Deep.Look(ref toSave, "data");
                });
                return true;
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Failed to save persistent data to " + FilePath + ": " + e);
                return false;
            }
        }

        public static bool SaveProfile(Profile profile)
        {
            if (profile == null || ScribeIsBusy("saving the profile \"" + profile.name + "\""))
            {
                return false;
            }

            string path = ProfilePath(profile.name);
            try
            {
                SafeSaver.Save(path, "NewGamePlusProfile", delegate
                {
                    Profile toSave = profile;
                    Scribe_Deep.Look(ref toSave, "profile");
                });
                return true;
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Failed to save the profile to " + path + ": " + e);
                return false;
            }
        }

        /// <summary>
        /// Makes a profile the active one. What was already given to pawns, maps or buildings stays as it is.
        /// </summary>
        public static void Activate(Profile profile)
        {
            EnsureLoaded();
            if (profile == null || profile == active || !profiles.Contains(profile))
            {
                return;
            }

            SaveProfile(active);

            active = profile;
            data.activeProfile = profile.id;
            SaveShared();

            try
            {
                StorageDefaults.Refresh();
                GrowerDefaults.Refresh();
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not apply the stored storage settings of the profile \"" + profile.name + "\": " + e);
            }

            NewGamePlusGameComponent.Remember(profile);
        }

        /// <summary>
        /// Why a name cannot be given to a profile, as a translation key, or null when it can.
        /// </summary>
        public static string NameProblem(string name, Profile renaming = null)
        {
            if (name.NullOrEmpty() || name.Trim().Length == 0)
            {
                return "NGP_ProfileNameEmpty";
            }

            if (name != name.Trim() || name.EndsWith(".") || name.Length > MaxProfileNameLength
                || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || ReservedFileNames.Contains(name.ToUpperInvariant()))
            {
                return "NGP_ProfileNameInvalid";
            }

            for (int i = 0; i < profiles.Count; i++)
            {
                if (profiles[i] != renaming && string.Equals(profiles[i].name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return "NGP_ProfileNameTaken";
                }
            }

            // A file that is not listed, because it could not be read, must not be overwritten.
            if ((renaming == null || !string.Equals(renaming.name, name, StringComparison.OrdinalIgnoreCase)) && File.Exists(ProfilePath(name)))
            {
                return "NGP_ProfileNameTaken";
            }

            return null;
        }

        public static string UnusedName(string wanted)
        {
            if (NameProblem(wanted) == null)
            {
                return wanted;
            }

            for (int i = 2; i < 1000; i++)
            {
                string candidate = wanted + " " + i;
                if (NameProblem(candidate) == null)
                {
                    return candidate;
                }
            }

            return wanted;
        }

        public static Profile Create(string name)
        {
            EnsureLoaded();
            if (NameProblem(name) != null)
            {
                return null;
            }

            Profile profile = new Profile { id = NewId(), name = name };
            if (!SaveProfile(profile))
            {
                return null;
            }

            profiles.Add(profile);
            SortProfiles();
            Activate(profile);
            return profile;
        }

        public static Profile Duplicate(Profile source, string name)
        {
            EnsureLoaded();
            if (source == null || NameProblem(name) != null || ScribeIsBusy("duplicating a profile") || !SaveProfile(source))
            {
                return null;
            }

            Profile copy;
            try
            {
                File.Copy(ProfilePath(source.name), ProfilePath(name));
                copy = TryLoadProfile(ProfilePath(name));
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not duplicate the profile \"" + source.name + "\": " + e);
                return null;
            }

            if (copy == null)
            {
                return null;
            }

            SortProfiles();
            Activate(copy);
            return copy;
        }

        public static bool Rename(Profile profile, string name)
        {
            EnsureLoaded();
            if (profile == null || NameProblem(name, profile) != null)
            {
                return false;
            }

            try
            {
                string oldPath = ProfilePath(profile.name);
                string newPath = ProfilePath(name);
                if (File.Exists(oldPath))
                {
                    // Two steps, so that changing only the letter case works on a file system that ignores it.
                    string temporaryPath = oldPath + ".renaming";
                    File.Move(oldPath, temporaryPath);
                    File.Move(temporaryPath, newPath);
                }

                profile.name = name;
                SortProfiles();
                return SaveProfile(profile) && SaveShared();
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not rename the profile \"" + profile.name + "\": " + e);
                return false;
            }
        }

        public static bool Delete(Profile profile)
        {
            EnsureLoaded();
            if (profile == null || profiles.Count <= 1 || !profiles.Contains(profile))
            {
                return false;
            }

            if (profile == active)
            {
                Activate(profiles.First(p => p != profile));
            }

            try
            {
                string path = ProfilePath(profile.name);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not delete the profile \"" + profile.name + "\": " + e);
                return false;
            }

            profiles.Remove(profile);
            SaveShared();
            return true;
        }

        /// <summary>
        /// Lists profile files added to the folder since the last look, and forgets profiles whose file is gone.
        /// </summary>
        public static void Rescan()
        {
            EnsureLoaded();
            if (Scribe.mode != LoadSaveMode.Inactive)
            {
                return;
            }

            string[] paths;
            try
            {
                paths = Directory.GetFiles(ProfilesFolderPath, "*.xml");
            }
            catch
            {
                return;
            }

            bool changed = false;
            foreach (string path in paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (!profiles.Any(p => string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase)) && TryLoadProfile(path) != null)
                {
                    changed = true;
                }
            }

            for (int i = profiles.Count - 1; i >= 0; i--)
            {
                // The active profile is kept: its file comes back at the next save.
                if (profiles[i] != active && !File.Exists(ProfilePath(profiles[i].name)))
                {
                    profiles.RemoveAt(i);
                    changed = true;
                }
            }

            if (changed)
            {
                SortProfiles();
                SaveShared();
            }
        }

        private static void SortProfiles()
        {
            profiles.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Called once a saved game has finished loading, with the profile it recorded. Returns the profile the game uses from now on.
        /// </summary>
        public static string OnGameLoaded(string recordedId)
        {
            EnsureLoaded();

            if (recordedId.NullOrEmpty() || recordedId == active.id)
            {
                return active.id;
            }

            Profile recorded = Find(recordedId);
            if (recorded == null)
            {
                string activeName = active.name;
                LongEventHandler.ExecuteWhenFinished(() =>
                    Messages.Message("NGP_ProfileOfGameMissing".Translate(activeName), MessageTypeDefOf.CautionInput, historical: false));
                return active.id;
            }

            LongEventHandler.ExecuteWhenFinished(() =>
            {
                Activate(recorded);
                Messages.Message("NGP_ProfileOfGameActivated".Translate(recorded.name), MessageTypeDefOf.NeutralEvent, historical: false);
            });
            return recorded.id;
        }
    }
}
