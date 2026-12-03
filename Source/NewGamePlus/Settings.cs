using Verse;

namespace Boundir.NewGamePlus
{
    public class Settings : ModSettings
    {
        public bool captureBillsOnSave = true;

        public bool generalMovedToProfile;

        public GeneralSettings legacyGeneral;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(value: ref captureBillsOnSave, label: "captureBillsOnSave", defaultValue: true);
            Scribe_Values.Look(value: ref generalMovedToProfile, label: "generalMovedToProfile", defaultValue: false);

            if (generalMovedToProfile)
            {
                return;
            }

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                legacyGeneral = new GeneralSettings();
            }

            legacyGeneral?.ExposeData();
        }
    }
}
