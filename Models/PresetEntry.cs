namespace DockPad.Models;

public enum PresetStatus { NotInstalled, UpToDate, UpdateAvailable }

public class PresetEntry
{
    public string DisplayName { get; set; } = "";
    public string RegistryKey { get; set; } = "";
    public string Command { get; set; } = "";
    public string IconPath { get; set; } = "";
    public ContextMenuTarget Target { get; set; }
    public string Description { get; set; } = "";
    public bool IsSelected { get; set; }
    public PresetStatus Status { get; set; } = PresetStatus.NotInstalled;

    public bool IsUpToDate => Status == PresetStatus.UpToDate;
    public bool CanSelect => Status != PresetStatus.UpToDate;

    public string BadgeText => Status switch
    {
        PresetStatus.UpToDate => Loc.T("Presets_Badge_UpToDate"),
        PresetStatus.UpdateAvailable => Loc.T("Presets_Badge_UpdateAvail"),
        _ => ""
    };
    public bool ShowBadge => Status != PresetStatus.NotInstalled;
}
