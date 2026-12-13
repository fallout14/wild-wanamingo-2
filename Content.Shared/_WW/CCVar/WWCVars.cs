using Robust.Shared.Configuration;

namespace Content.Shared._WW.CCVar;

/// <summary>
/// Wild Wanamingo CVars.
/// </summary>
[CVarDefs]
public sealed class WWCVars
{
    /// <summary>
    /// New Vegas amber-on-black UI colours. Off = Wizden's navy/slate. Applied live.
    /// </summary>
    public static readonly CVarDef<bool> VegasUiColors =
        CVarDef.Create("ww.ui_vegas_colors", true, CVar.ARCHIVE | CVar.CLIENTONLY);

    /// <summary>
    /// Bark voices (sounds while characters talk, picked in the character editor).
    /// </summary>
    public static readonly CVarDef<bool> BarksEnabled =
        CVarDef.Create("ww.barks_enabled", true, CVar.SERVER | CVar.REPLICATED | CVar.ARCHIVE);

    /// <summary>
    /// Client volume for barks, 0-1 (options menu).
    /// </summary>
    public static readonly CVarDef<float> BarksVolume =
        CVarDef.Create("ww.barks_volume", 0.5f, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Seconds between admin-chat reminders about unclaimed AHelp tickets. 0 turns the reminder off.
    /// </summary>
    public static readonly CVarDef<float> AHelpTicketReminderSeconds =
        CVarDef.Create("ww.ahelp_ticket_reminder_seconds", 120f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Seconds a player must wait after their AHelp ticket is resolved before opening a new one.
    /// </summary>
    public static readonly CVarDef<float> AHelpTicketCooldownSeconds =
        CVarDef.Create("ww.ahelp_ticket_cooldown_seconds", 60f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Pictures shown in the Message of the Day window: semicolon-separated paths relative to /Textures.
    /// </summary>
    public static readonly CVarDef<string> MotdImages =
        CVarDef.Create("ww.motd_images", "", CVar.SERVERONLY | CVar.ARCHIVE);
}
