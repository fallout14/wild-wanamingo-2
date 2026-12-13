using System.Numerics;
using Content.Shared._WW.Roles;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._WW.Roles;

/// <summary>
/// A collapsible row holding one job tier's jobs in a department's job list.
/// </summary>
public sealed class JobTierRow : BoxContainer
{
    private readonly Button _header;
    private readonly string _name;

    /// <summary>
    /// The tier this row shows.
    /// </summary>
    public readonly JobTierPrototype Tier;

    /// <summary>
    /// Where the tier's job entries go.
    /// </summary>
    public readonly BoxContainer Body;

    /// <summary>
    /// Builds a collapsed row titled with the tier's name and its first job's icon.
    /// </summary>
    public JobTierRow(JobTierPrototype tier, IPrototypeManager prototypes, SpriteSystem sprites)
    {
        Orientation = LayoutOrientation.Vertical;
        Tier = tier;
        _name = Loc.GetString(tier.Name);

        var headerBox = new BoxContainer { Orientation = LayoutOrientation.Horizontal };
        if (tier.Jobs.Count > 0 && prototypes.TryIndex(tier.Jobs[0], out var first)
            && prototypes.TryIndex(first.Icon, out var icon))
        {
            headerBox.AddChild(new TextureRect
            {
                Texture = sprites.Frame0(icon.Icon),
                TextureScale = new Vector2(2, 2),
                VerticalAlignment = VAlignment.Center,
            });
        }

        var label = new Label { Margin = new Thickness(5f, 0, 0, 0) };
        headerBox.AddChild(label);
        _header = new Button { Margin = new Thickness(0, 3f, 0, 0), ToggleMode = true };
        _header.AddChild(headerBox);
        AddChild(_header);

        Body = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            Margin = new Thickness(16f, 0, 0, 0),
            Visible = false,
        };
        AddChild(Body);

        _header.OnToggled += args =>
        {
            Body.Visible = args.Pressed;
            label.Text = Title();
        };
        label.Text = Title();
        return;

        string Title() => Loc.GetString(Body.Visible ? "job-tier-row-open" : "job-tier-row-closed", ("name", _name));
    }

    /// <summary>
    /// Opens or closes the row.
    /// </summary>
    public void SetOpen(bool open)
    {
        _header.Pressed = open;
        Body.Visible = open;
    }

    /// <summary>
    /// The container a job's entry goes in: its tier's row (made on first use, where the tier's first job sits), or
    /// the department itself for a job outside any tier.
    /// </summary>
    public static Control ContainerFor(
        BoxContainer department,
        Dictionary<string, JobTierRow> rows,
        ProtoId<Content.Shared.Roles.JobPrototype> job,
        IPrototypeManager prototypes,
        SpriteSystem sprites)
    {
        if (JobTierPrototype.ForJob(prototypes, job) is not { } tier)
            return department;

        if (!rows.TryGetValue(tier.ID, out var row))
        {
            row = new JobTierRow(tier, prototypes, sprites);
            rows[tier.ID] = row;
            department.AddChild(row);
        }

        return row.Body;
    }
}
