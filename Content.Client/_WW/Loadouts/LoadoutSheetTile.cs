// Rebuilt from fallout14-template's loadout sheet (https://github.com/fallout14/fallout14-template):
// Content.Client/_Misfits/LoadoutKit/LoadoutSheet.cs (slot tiles).
using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;
using Robust.Shared.Prototypes;

namespace Content.Client._WW.Loadouts;

/// <summary>
/// One slot on the loadout sheet: the inventory slot picture when it's empty, the picked item when it isn't, and a
/// dim item when the slot shows the job's own gear. Left click selects it, right click clears the pick.
/// </summary>
public sealed class LoadoutSheetTile : ContainerButton
{
    private static readonly Color Fill = Color.FromHex("#1b1b1f");
    private static readonly Color Border = Color.FromHex("#3c3c44");
    private static readonly Color SelectedBorder = Color.FromHex("#d4b25a");

    private readonly StyleBoxFlat _style;
    private readonly TextureRect _slotPicture;
    private readonly EntityPrototypeView _item;

    /// <summary>The sheet slot this tile shows.</summary>
    public readonly string Slot;

    /// <summary>Raised on a right click.</summary>
    public event Action<LoadoutSheetTile>? OnCleared;

    /// <summary>
    /// Makes a tile for <paramref name="slot"/> with the slot picture <paramref name="picture"/>.
    /// </summary>
    public LoadoutSheetTile(string slot, string picture, string label)
    {
        Slot = slot;
        MinSize = new Vector2(68, 68);
        ToolTip = label;

        _style = new StyleBoxFlat { BackgroundColor = Fill, BorderColor = Border, BorderThickness = new Thickness(2) };
        _slotPicture = new TextureRect
        {
            TexturePath = $"/Textures/Interface/Default/Slots/{picture}.png",
            Stretch = TextureRect.StretchMode.KeepAspectCentered,
            Modulate = Color.White.WithAlpha(0.35f),
        };
        _item = new EntityPrototypeView
        {
            Scale = new Vector2(2, 2),
            HorizontalAlignment = HAlignment.Center,
            VerticalAlignment = VAlignment.Center,
        };

        AddChild(new PanelContainer { PanelOverride = _style, Children = { _slotPicture, _item } });

        OnKeyBindDown += args =>
        {
            if (args.Function != EngineKeyFunctions.UIRightClick)
                return;

            OnCleared?.Invoke(this);
            args.Handle();
        };
    }

    /// <summary>
    /// Shows <paramref name="item"/>, dimmed when it's the job's own gear rather than a pick.
    /// </summary>
    public void SetItem(EntProtoId? item, bool picked, string tooltip)
    {
        _item.SetPrototype(item);
        _item.Modulate = picked ? Color.White : Color.White.WithAlpha(0.45f);
        _slotPicture.Visible = item == null;
        ToolTip = tooltip;
    }

    /// <summary>
    /// Outlines the tile when its slot is the one being picked for.
    /// </summary>
    public void SetSelected(bool selected)
    {
        _style.BorderColor = selected ? SelectedBorder : Border;
    }
}
