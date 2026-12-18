using Erinnerfant.ViewModels;

namespace Erinnerfant.Controls;

/// <summary>Chooses the template of a row of the contacts page by its <see cref="ContactBookRowViewModel.Kind"/> (issue #146).</summary>
public sealed class ContactBookRowTemplateSelector : DataTemplateSelector
{
    /// <summary>Gets or sets the template of a heading.</summary>
    public DataTemplate? HeaderTemplate { get; set; }

    /// <summary>Gets or sets the template of a contact tile.</summary>
    public DataTemplate? ContactTemplate { get; set; }

    /// <summary>Gets or sets the template of a hint.</summary>
    public DataTemplate? MessageTemplate { get; set; }

    /// <summary>Gets or sets the template of the permission card.</summary>
    public DataTemplate? PermissionTemplate { get; set; }

    /// <inheritdoc />
    protected override DataTemplate? OnSelectTemplate(object item, BindableObject container) =>
        (item as ContactBookRowViewModel)?.Kind switch
        {
            ContactBookRowKind.Header => HeaderTemplate,
            ContactBookRowKind.Contact => ContactTemplate,
            ContactBookRowKind.Permission => PermissionTemplate,
            _ => MessageTemplate
        };
}
