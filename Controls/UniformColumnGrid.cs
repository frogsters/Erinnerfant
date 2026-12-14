namespace Erinnerfant.Controls;

/// <summary>
/// A grid of <see cref="ColumnCount"/> equal-width columns that puts its children side by side, the n-th child into
/// the n-th column. Used for item templates, where a bound <c>ColumnDefinitions</c> string is not converted on Android
/// and every child would land in the one default column on top of each other.
/// </summary>
/// <remarks>
/// Columns and column indexes are only written when they really change, because every write invalidates the layout of
/// the row (issue #54).
/// </remarks>
public sealed class UniformColumnGrid : Grid
{
    /// <summary>Identifies the <see cref="ColumnCount"/> property.</summary>
    public static readonly BindableProperty ColumnCountProperty = BindableProperty.Create(
        nameof(ColumnCount),
        typeof(int),
        typeof(UniformColumnGrid),
        1,
        propertyChanged: (bindable, _, _) => ((UniformColumnGrid)bindable).Rebuild());

    /// <summary>Identifies the <see cref="FirstColumn"/> property.</summary>
    public static readonly BindableProperty FirstColumnProperty = BindableProperty.Create(
        nameof(FirstColumn),
        typeof(int),
        typeof(UniformColumnGrid),
        0,
        propertyChanged: (bindable, _, _) => ((UniformColumnGrid)bindable).AssignColumns());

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

    /// <summary>Gets or sets the column of the first child, e.g. to put a single child into the last column; 0 by default.</summary>
    public int FirstColumn
    {
        get => (int)GetValue(FirstColumnProperty);
        set => SetValue(FirstColumnProperty, value);
    }

    private void Rebuild()
    {
        var count = Math.Max(1, ColumnCount);
        if (!HasUniformColumns(count))
        {
            var columns = new ColumnDefinitionCollection();
            for (var i = 0; i < count; i++)
            {
                columns.Add(new ColumnDefinition(GridLength.Star));
            }

            ColumnDefinitions = columns;
        }

        AssignColumns();
    }

    private bool HasUniformColumns(int count) =>
        ColumnDefinitions.Count == count && ColumnDefinitions.All(c => c.Width == GridLength.Star);

    private void AssignColumns()
    {
        var index = Math.Max(0, FirstColumn);
        foreach (var child in Children)
        {
            if (child is BindableObject view && GetColumn(view) != index)
            {
                SetColumn(view, index);
            }

            index++;
        }
    }
}
