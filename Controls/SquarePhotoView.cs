namespace Erinnerfant.Controls;

/// <summary>
/// A photo shown as a square, as large as the available width, cropped from the center like the pieces of the picture
/// puzzle. Without borders or gaps, so the finished puzzle picture is seen whole.
/// </summary>
public sealed class SquarePhotoView : ContentView
{
    /// <summary>Identifies the <see cref="PhotoFile"/> property.</summary>
    public static readonly BindableProperty PhotoFileProperty =
        BindableProperty.Create(nameof(PhotoFile), typeof(string), typeof(SquarePhotoView), propertyChanged: OnPhotoChanged);

    private readonly Image _image = new() { Aspect = Aspect.AspectFill, InputTransparent = true };

    /// <summary>
    /// Initializes a new instance of the <see cref="SquarePhotoView"/> class.
    /// </summary>
    public SquarePhotoView()
    {
        AutomationProperties.SetIsInAccessibleTree(_image, false);
        Content = _image;
    }

    /// <summary>Gets or sets the local file of the photo.</summary>
    public string? PhotoFile
    {
        get => (string?)GetValue(PhotoFileProperty);
        set => SetValue(PhotoFileProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        var side = double.IsInfinity(widthConstraint) ? heightConstraint : widthConstraint;
        if (double.IsInfinity(side) || side <= 0)
        {
            side = 300;
        }

        base.MeasureOverride(side, side);
        return new Size(side, side);
    }

    private static void OnPhotoChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((SquarePhotoView)bindable)._image.Source = string.IsNullOrEmpty((string?)newValue) ? null : ImageSource.FromFile((string)newValue);
}
