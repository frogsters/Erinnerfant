namespace Erinnerfant.Controls;

/// <summary>
/// A grid of <see cref="ColumnCount"/> equal-width columns that puts its children side by side, the n-th child into
/// the n-th column. Used for item templates, where a bound <c>ColumnDefinitions</c> string is not converted on Android
/// and every child would land in the one default column on top of each other.
/// </summary>
public sealed class UniformColumnGrid : Grid
{
    /// <summary>Identifies the <see cref="ColumnCount"/> property.</summary>
    public static readonly BindableProperty ColumnCountProperty = BindableProperty.Create(
        nameof(ColumnCount),
        typeof(int),
        typeof(UniformColumnGrid),
        1,
        propertyChanged: (bindable, _, _) => ((UniformColumnGrid)bindable).Rebuild());

    /// <summary>
    /// Initializes a new instance of the <see cref="UniformColumnGrid"/> class.
    /// </summary>
    public UniformColumnGrid()
    {
        ChildAdded += (_, _) => AssignColumns();
        ChildRemoved += (_, _) => AssignColumns();
        Rebuild();
    }

    /// <summary>Gets or sets the number of equal-width star columns; values below one count as one.</summary>
    public int ColumnCount
    {
        get => (int)GetValue(ColumnCountProperty);
        set => SetValue(ColumnCountProperty, value);
    }

    private void Rebuild()
    {
        var columns = new ColumnDefinitionCollection();
        for (var i = 0; i < Math.Max(1, ColumnCount); i++)
        {
            columns.Add(new ColumnDefinition(GridLength.Star));
        }

        ColumnDefinitions = columns;
        AssignColumns();
    }

    private void AssignColumns()
    {
        var index = 0;
        foreach (var child in Children)
        {
            if (child is BindableObject view)
            {
                SetColumn(view, index);
            }

            index++;
        }
    }
}
