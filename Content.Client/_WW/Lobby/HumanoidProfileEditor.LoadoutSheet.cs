// Rebuilt from fallout14-template's loadout sheet (https://github.com/fallout14/fallout14-template):
// Content.Client/Lobby/UI/HumanoidProfileEditor.LoadoutSheet.cs.
using Content.Client._WW.Loadouts;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private LoadoutSheetWindow? _loadoutSheet;

    /// <summary>
    /// Closes the loadout sheet, if one is open.
    /// </summary>
    private void CloseLoadoutSheet()
    {
        _loadoutSheet?.Dispose();
        _loadoutSheet = null;
    }

    /// <summary>
    /// Opens the job's loadout as a sheet when its groups are sheet slots. Returns false to fall back to the tabbed
    /// loadout window.
    /// </summary>
    private bool TryOpenLoadoutSheet(JobPrototype? jobProto, RoleLoadout roleLoadout, RoleLoadoutPrototype proto)
    {
        CloseLoadoutSheet();

        var collection = IoCManager.Instance;
        var session = _playerManager.LocalSession;
        if (collection == null || session == null || Profile == null
            || !LoadoutSheetWindow.IsSheet(proto, _prototypeManager))
        {
            return false;
        }

        JobOverride = jobProto;
        var sheet = new LoadoutSheetWindow(Profile, roleLoadout, proto, jobProto, session, collection)
        {
            Title = Loc.GetString("loadout-window-title-loadout", ("job", $"{jobProto?.LocalizedName}")),
        };
        _loadoutSheet = sheet;

        sheet.OnNameChanged += name =>
        {
            roleLoadout.EntityName = name;
            Profile = Profile?.WithLoadout(roleLoadout);
            SetDirty();
        };

        sheet.OnLoadoutPressed += (group, loadout) =>
        {
            roleLoadout.AddLoadout(group, loadout, _prototypeManager);
            ApplySheetChange(sheet, roleLoadout);
        };

        sheet.OnLoadoutUnpressed += (group, loadout) =>
        {
            roleLoadout.RemoveLoadout(group, loadout, _prototypeManager);
            ApplySheetChange(sheet, roleLoadout);
        };

        sheet.OnClose += () =>
        {
            JobOverride = null;
            ReloadPreview();
        };

        sheet.RefreshLoadouts(Profile, roleLoadout);
        sheet.OpenCenteredLeft();
        ReloadPreview();
        UpdateJobPriorities();
        return true;
    }

    private void ApplySheetChange(LoadoutSheetWindow sheet, RoleLoadout roleLoadout)
    {
        Profile = Profile?.WithLoadout(roleLoadout);
        if (Profile != null)
            sheet.RefreshLoadouts(Profile, roleLoadout);

        ReloadPreview();
    }
}
