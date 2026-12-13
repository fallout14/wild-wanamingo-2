// Rebuilt from fallout14-template's loadout sheet (https://github.com/fallout14/fallout14-template):
// Content.Client/_Misfits/LoadoutKit/LoadoutSheet.cs and LoadoutKitWindow.cs. The picks are Wizden role loadout
// picks, so saving, validation and the old tabbed window's events all stay as they were.
using System.Linq;
using System.Numerics;
using Content.Client.Lobby.UI.ProfileEditorControls;
using Content.Client.UserInterface.Controls;
using Content.Shared._WW.Loadouts;
using Content.Shared.Clothing;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Client._WW.Loadouts;

/// <summary>
/// The loadout window for a role whose groups are sheet slots: the character in the middle wearing the picks, clothing
/// slots down both sides as in the inventory, weapons and supplies underneath, and the options for the selected slot on
/// the right. Gear above the character's rank shows locked with what it needs.
/// </summary>
public sealed class LoadoutSheetWindow : FancyWindow
{
    private const string Primary = LoadoutSheetStorageSlots.Primary;
    private const string Sidearm = LoadoutSheetStorageSlots.Sidearm;
    private const string Melee = LoadoutSheetStorageSlots.Melee;
    private const string Supplies = LoadoutSheetStorageSlots.Supplies;

    private static readonly (string Slot, string Picture)[] LeftSlots =
        { ("head", "head"), ("eyes", "glasses"), ("mask", "mask"), ("ears", "ears"), ("neck", "neck") };

    private static readonly (string Slot, string Picture)[] RightSlots =
    {
        ("jumpsuit", "uniform"), ("outerClothing", "suit"), ("gloves", "gloves"), ("belt", "belt"),
        ("shoes", "shoes"), ("back", "back"),
    };

    private static readonly (string Slot, string Picture)[] BottomSlots =
        { (Primary, "hand_r"), (Sidearm, "hand_l"), (Melee, "hand_m"), (Supplies, "pocket") };

    private static readonly Color LockedColor = Color.FromHex("#ff6666");

    private readonly IPrototypeManager _proto;
    private readonly LoadoutSystem _loadouts;
    private readonly IDependencyCollection _collection;
    private readonly ICommonSession _session;
    private readonly JobPrototype? _job;
    private readonly Dictionary<string, LoadoutGroupPrototype> _groups = new();
    private readonly Dictionary<string, LoadoutSheetTile> _tiles = new();
    private readonly ProfilePreviewSpriteView _preview;
    private readonly Label _pickerTitle;
    private readonly BoxContainer _options;

    private HumanoidCharacterProfile _profile;
    private RoleLoadout _loadout;
    private string? _selected;

    /// <summary>Raised when the loadout's custom name changes.</summary>
    public event Action<string>? OnNameChanged;

    /// <summary>Raised when an option is picked.</summary>
    public event Action<ProtoId<LoadoutGroupPrototype>, ProtoId<LoadoutPrototype>>? OnLoadoutPressed;

    /// <summary>Raised when a pick is taken off.</summary>
    public event Action<ProtoId<LoadoutGroupPrototype>, ProtoId<LoadoutPrototype>>? OnLoadoutUnpressed;

    /// <summary>
    /// Whether <paramref name="proto"/> should open as a sheet: any of its groups names a sheet slot.
    /// </summary>
    public static bool IsSheet(RoleLoadoutPrototype proto, IPrototypeManager protoMan)
    {
        return proto.Groups.Any(g => protoMan.TryIndex(g, out var group) && group.SheetSlot != null);
    }

    /// <summary>
    /// Builds the sheet for <paramref name="loadout"/>, worn by <paramref name="profile"/> as <paramref name="job"/>.
    /// </summary>
    public LoadoutSheetWindow(
        HumanoidCharacterProfile profile,
        RoleLoadout loadout,
        RoleLoadoutPrototype proto,
        JobPrototype? job,
        ICommonSession session,
        IDependencyCollection collection)
    {
        _proto = collection.Resolve<IPrototypeManager>();
        _loadouts = collection.Resolve<IEntityManager>().System<LoadoutSystem>();
        _collection = collection;
        _session = session;
        _profile = profile;
        _loadout = loadout;
        _job = job;
        MinSize = new Vector2(980, 640);

        foreach (var id in proto.Groups)
        {
            if (_proto.TryIndex(id, out var group) && group is { SheetSlot: { } slot, Hidden: false })
                _groups.TryAdd(slot, group);
        }

        _preview = new ProfilePreviewSpriteView
        {
            Scale = new Vector2(6, 6),
            MinSize = new Vector2(220, 320),
            OverrideDirection = Direction.South,
            HorizontalAlignment = HAlignment.Center,
            VerticalAlignment = VAlignment.Center,
            VerticalExpand = true,
        };

        var center = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true,
            Children =
            {
                new PanelContainer
                {
                    VerticalExpand = true,
                    PanelOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex("#141417") },
                    Children = { _preview },
                },
            },
        };

        var paperdoll = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            MinWidth = 440,
            SeparationOverride = 8,
            Children =
            {
                new BoxContainer
                {
                    Orientation = BoxContainer.LayoutOrientation.Horizontal,
                    VerticalExpand = true,
                    SeparationOverride = 8,
                    Children = { Column(LeftSlots), center, Column(RightSlots) },
                },
                Row(BottomSlots),
                new Label
                {
                    Text = Loc.GetString("loadout-sheet-hint"),
                    HorizontalAlignment = HAlignment.Center,
                    StyleClasses = { "LabelSubText" },
                },
            },
        };

        if (proto.CanCustomizeName)
            paperdoll.AddChild(NameBox(loadout));

        _pickerTitle = new Label { StyleClasses = { "LabelHeading" } };
        _options = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 4 };

        var picker = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 6,
            Children =
            {
                _pickerTitle,
                new ScrollContainer { VerticalExpand = true, HScrollEnabled = false, Children = { _options } },
            },
        };

        ContentsContainer.AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 12,
            Margin = new Thickness(8),
            Children = { paperdoll, picker },
        });

        var first = BottomSlots.Select(s => s.Slot).Concat(LeftSlots.Select(s => s.Slot))
            .FirstOrDefault(_groups.ContainsKey);
        Select(first);
    }

    /// <summary>
    /// Redraws the tiles, the options and the character after the picks change.
    /// </summary>
    public void RefreshLoadouts(HumanoidCharacterProfile profile, RoleLoadout loadout)
    {
        _profile = profile;
        _loadout = loadout;

        foreach (var (slot, tile) in _tiles)
            RefreshTile(slot, tile);

        RebuildOptions();
        _preview.LoadPreview(_profile, _job);
    }

    private BoxContainer Column((string Slot, string Picture)[] slots)
    {
        var box = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
            VerticalAlignment = VAlignment.Top,
        };

        foreach (var (slot, picture) in slots)
            AddTile(box, slot, picture);

        return box;
    }

    private BoxContainer Row((string Slot, string Picture)[] slots)
    {
        var box = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 4,
            HorizontalAlignment = HAlignment.Center,
        };

        foreach (var (slot, picture) in slots)
            AddTile(box, slot, picture);

        return box;
    }

    private void AddTile(BoxContainer box, string slot, string picture)
    {
        // Slots the job's sheet has no group for don't show at all.
        if (!_groups.TryGetValue(slot, out var group))
            return;

        var tile = new LoadoutSheetTile(slot, picture, Loc.GetString(group.Name));
        tile.OnPressed += _ => Select(slot);
        tile.OnCleared += t =>
        {
            Select(t.Slot);
            ClearSlot(t.Slot);
        };

        _tiles[slot] = tile;
        box.AddChild(tile);
    }

    private BoxContainer NameBox(RoleLoadout loadout)
    {
        var edit = new LineEdit { HorizontalExpand = true, Text = loadout.EntityName ?? string.Empty };
        edit.OnTextChanged += args => OnNameChanged?.Invoke(args.Text);

        return new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            Children = { new Label { Text = Loc.GetString("loadout-name-edit-label") }, edit },
        };
    }

    private void Select(string? slot)
    {
        _selected = slot;
        foreach (var (id, tile) in _tiles)
            tile.SetSelected(id == slot);

        RebuildOptions();
    }

    private List<Loadout> Picks(LoadoutGroupPrototype group)
    {
        return _loadout.SelectedLoadouts.TryGetValue(group.ID, out var picks) ? picks : new List<Loadout>();
    }

    private void ClearSlot(string slot)
    {
        if (!_groups.TryGetValue(slot, out var group))
            return;

        foreach (var pick in Picks(group).ToList())
            OnLoadoutUnpressed?.Invoke(group.ID, pick.Prototype);
    }

    private void RefreshTile(string slot, LoadoutSheetTile tile)
    {
        var group = _groups[slot];
        var picks = Picks(group);

        if (picks.Count > 0 && _proto.TryIndex(picks[0].Prototype, out var first))
        {
            var names = picks.Select(p => _proto.TryIndex(p.Prototype, out var l) ? _loadouts.GetName(l) : p.Prototype.Id);
            tile.SetItem(Icon(first), true, $"{Loc.GetString(group.Name)}: {string.Join(", ", names)}");
            return;
        }

        if (JobGear(slot) is { } gear && _proto.TryIndex(gear, out var gearProto))
        {
            tile.SetItem(gear, false,
                Loc.GetString("loadout-sheet-job-gear-tooltip", ("slot", Loc.GetString(group.Name)), ("item", gearProto.Name)));
            return;
        }

        tile.SetItem(null, false, Loc.GetString("loadout-sheet-empty-tooltip", ("slot", Loc.GetString(group.Name))));
    }

    private void RebuildOptions()
    {
        _options.RemoveAllChildren();

        if (_selected == null || !_groups.TryGetValue(_selected, out var group))
        {
            _pickerTitle.Text = string.Empty;
            return;
        }

        _pickerTitle.Text = Loc.GetString("loadout-sheet-pick-for", ("slot", Loc.GetString(group.Name)));
        var picks = Picks(group);

        // An optional slot can go back to the job's own gear, or to nothing.
        if (group.MinLimit == 0)
        {
            var clear = Loc.GetString(JobGear(_selected) != null ? "loadout-sheet-job-gear" : "loadout-sheet-none");
            var none = OptionButton(JobGear(_selected), clear, picks.Count == 0, null);
            var slot = _selected;
            none.OnPressed += _ => ClearSlot(slot);
            _options.AddChild(none);
        }

        foreach (var id in group.Loadouts)
        {
            if (!_proto.TryIndex(id, out var loadout))
                continue;

            var picked = picks.Any(p => p.Prototype == id);
            var valid = _loadout.IsValid(_profile, _session, id, _collection, out var reason);
            var button = OptionButton(Icon(loadout), _loadouts.GetName(loadout), picked, valid ? null : reason?.ToString());

            button.OnPressed += _ =>
            {
                if (picked)
                    OnLoadoutUnpressed?.Invoke(group.ID, id);
                else
                    OnLoadoutPressed?.Invoke(group.ID, id);
            };

            _options.AddChild(button);
        }
    }

    private static Button OptionButton(EntProtoId? icon, string name, bool picked, string? lockedReason)
    {
        var view = new EntityPrototypeView { Scale = new Vector2(1.5f, 1.5f), MinSize = new Vector2(48, 48) };
        view.SetPrototype(icon);

        var label = new Label { Text = name, VerticalAlignment = VAlignment.Center, HorizontalExpand = true };
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            Children = { view, label },
        };

        var button = new Button { ToggleMode = true, Pressed = picked, HorizontalExpand = true };
        button.AddChild(row);

        if (lockedReason != null)
        {
            button.Disabled = !picked;
            button.ToolTip = lockedReason;
            label.FontColorOverride = LockedColor;
            label.Text = $"{name} ({lockedReason})";
        }

        return button;
    }

    /// <summary>
    /// What a loadout shows as: its dummy entity, else what it wears, else the first thing it carries.
    /// </summary>
    private static EntProtoId? Icon(LoadoutPrototype loadout)
    {
        if (loadout.DummyEntity is { } dummy)
            return dummy;

        if (loadout.Equipment.Count > 0)
            return loadout.Equipment.Values.First();

        foreach (var items in loadout.Storage.Values)
        {
            if (items.Count > 0)
                return items[0];
        }

        return null;
    }

    /// <summary>
    /// The job's own starting gear for a clothing slot, which an empty pick leaves on.
    /// </summary>
    private EntProtoId? JobGear(string slot)
    {
        if (_job?.StartingGear is not { } gearId || !_proto.TryIndex(gearId, out var gear))
            return null;

        var item = ((IEquipmentLoadout) gear).GetGear(slot);
        return string.IsNullOrEmpty(item) ? null : (EntProtoId?) new EntProtoId(item);
    }
}
