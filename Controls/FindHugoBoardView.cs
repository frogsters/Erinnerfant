using System.ComponentModel;
using System.Windows.Input;
using Erinnerfant.ViewModels;
using Microsoft.Maui.Controls.Shapes;

namespace Erinnerfant.Controls;

/// <summary>
/// The card table of "Finde Hugo" (issue #28): up to 5×5 round beer coasters ("Bierdeckel") sized to the available
/// width and height (issue #36), so every coaster stays in view without scrolling. The coasters lie directly on the
/// wooden table: no board, frame or shadow behind them. A face-up coaster shows the portrait with the name on a small
/// label, a face-down coaster its warm back; found coasters get a green and missed coasters a red ring with a mark, so
/// the feedback never depends on color alone. Coasters turn without animation, which keeps the table calm for reduced
/// motion.
/// </summary>
public sealed class FindHugoBoardView : ContentView
{
    /// <summary>Identifies the <see cref="Cards"/> property.</summary>
    public static readonly BindableProperty CardsProperty =
        BindableProperty.Create(nameof(Cards), typeof(IReadOnlyList<FindHugoCardViewModel>), typeof(FindHugoBoardView), propertyChanged: OnBoardChanged);

    /// <summary>Identifies the <see cref="Columns"/> property.</summary>
    public static readonly BindableProperty ColumnsProperty =
        BindableProperty.Create(nameof(Columns), typeof(int), typeof(FindHugoBoardView), 2, propertyChanged: OnBoardChanged);

    /// <summary>Identifies the <see cref="RevealCommand"/> property.</summary>
    public static readonly BindableProperty RevealCommandProperty =
        BindableProperty.Create(nameof(RevealCommand), typeof(ICommand), typeof(FindHugoBoardView));

    private const double CoasterGap = 6;
    private const double CoasterAspect = 1;
    private static readonly Color CoasterBack = Color.FromArgb("#E65100");
    private static readonly Color CoasterFace = Color.FromArgb("#FFF8E1");
    private static readonly Color FoundColor = Color.FromArgb("#2E7D32");
    private static readonly Color MissedColor = Color.FromArgb("#C62828");
    private static readonly Color EdgeColor = Color.FromArgb("#5D4037");

    private readonly Grid _grid = new() { ColumnSpacing = CoasterGap, RowSpacing = CoasterGap };
    private readonly List<CoasterView> _coasterViews = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="FindHugoBoardView"/> class.
    /// </summary>
    public FindHugoBoardView()
    {
        Content = _grid;
        BackgroundColor = Colors.Transparent;
    }

    /// <summary>Gets or sets the cards, row by row.</summary>
    public IReadOnlyList<FindHugoCardViewModel>? Cards
    {
        get => (IReadOnlyList<FindHugoCardViewModel>?)GetValue(CardsProperty);
        set => SetValue(CardsProperty, value);
    }

    /// <summary>Gets or sets the number of columns.</summary>
    public int Columns
    {
        get => (int)GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    /// <summary>Gets or sets the command run with the tapped <see cref="FindHugoCardViewModel"/>.</summary>
    public ICommand? RevealCommand
    {
        get => (ICommand?)GetValue(RevealCommandProperty);
        set => SetValue(RevealCommandProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        var board = GameBoardLayout.FitCards(widthConstraint, heightConstraint, Columns, Cards?.Count ?? 0, CoasterGap, CoasterAspect);
        var side = Math.Min(board.CardWidth, board.CardHeight);
        foreach (var view in _coasterViews)
        {
            view.Resize(side);
        }

        base.MeasureOverride(board.Width, board.Height);
        return new Size(board.Width, board.Height);
    }

    private static void OnBoardChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((FindHugoBoardView)bindable).Rebuild();

    private void Rebuild()
    {
        foreach (var view in _coasterViews)
        {
            view.Detach();
        }

        _coasterViews.Clear();
        _grid.Children.Clear();
        _grid.ColumnDefinitions.Clear();
        _grid.RowDefinitions.Clear();
        if (Cards is not { Count: > 0 } cards)
        {
            InvalidateMeasure();
            return;
        }

        var columns = Math.Max(1, Columns);
        var rows = (int)Math.Ceiling(cards.Count / (double)columns);
        for (var c = 0; c < columns; c++)
        {
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        for (var r = 0; r < rows; r++)
        {
            _grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        }

        foreach (var card in cards)
        {
            var view = new CoasterView(this, card);
            _coasterViews.Add(view);
            Grid.SetColumn(view.Root, card.Index % columns);
            Grid.SetRow(view.Root, card.Index / columns);
            _grid.Children.Add(view.Root);
        }

        InvalidateMeasure();
    }

    /// <summary>The view of one round coaster with its face and back, kept a perfect circle inside its cell.</summary>
    private sealed class CoasterView
    {
        private readonly FindHugoBoardView _owner;
        private readonly FindHugoCardViewModel _card;
        private readonly Grid _face;
        private readonly Grid _back;
        private readonly Border _nameLabel;
        private readonly Label _name;
        private readonly Label _initials;
        private readonly Label _backMark;
        private readonly RoundRectangle _shape = new();

        public CoasterView(FindHugoBoardView owner, FindHugoCardViewModel card)
        {
            _owner = owner;
            _card = card;
            var photo = new Image { Aspect = Aspect.AspectFill, InputTransparent = true, IsVisible = card.HasPhoto };
            if (card.HasPhoto)
            {
                photo.Source = ImageSource.FromFile(card.PhotoFile);
            }

            AutomationProperties.SetIsInAccessibleTree(photo, false);
            _initials = new Label
            {
                Text = card.Initials,
                FontAttributes = FontAttributes.Bold,
                TextColor = EdgeColor,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                IsVisible = !card.HasPhoto,
            };
            _name = new Label
            {
                Text = card.Name,
                TextColor = Colors.Black,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1,
            };
            _nameLabel = new Border
            {
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 6 },
                BackgroundColor = CoasterFace,
                Padding = new Thickness(6, 0),
                Content = _name,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.End,
                InputTransparent = true,
            };
            _face = new Grid { BackgroundColor = CoasterFace };
            _face.Add(photo);
            _face.Add(_initials);
            _face.Add(_nameLabel);

            _backMark = new Label
            {
                Text = "?",
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            };
            _back = new Grid { BackgroundColor = CoasterBack };
            _back.Add(_backMark);

            Mark = new Label
            {
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.White,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start,
                InputTransparent = true,
            };
            Frame = new Border
            {
                StrokeShape = _shape,
                Stroke = Colors.Transparent,
                StrokeThickness = 0,
                Padding = 0,
                BackgroundColor = Colors.Transparent,
                Content = new Grid { Children = { _face, _back, Mark } },
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            };
            Root = new Grid { BackgroundColor = Colors.Transparent, Children = { Frame } };
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                if (_owner.RevealCommand?.CanExecute(_card) == true)
                {
                    _owner.RevealCommand.Execute(_card);
                }
            };
            Root.GestureRecognizers.Add(tap);
            _card.PropertyChanged += OnCardChanged;
            Update();
        }

        public Grid Root { get; }

        private Border Frame { get; }

        private Label Mark { get; }

        public void Detach() => _card.PropertyChanged -= OnCardChanged;

        /// <summary>Makes the coaster a circle of <paramref name="side"/> and scales its text.</summary>
        public void Resize(double side)
        {
            Frame.WidthRequest = side;
            Frame.HeightRequest = side;
            _shape.CornerRadius = new CornerRadius(side / 2);
            _nameLabel.Margin = new Thickness(0, 0, 0, side * 0.1);
            _nameLabel.MaximumWidthRequest = side * 0.72;
            _name.FontSize = Math.Clamp(side * 0.15, 10, 18);
            _initials.FontSize = Math.Clamp(side * 0.35, 16, 44);
            _backMark.FontSize = Math.Clamp(side * 0.45, 18, 56);
            Mark.FontSize = Math.Clamp(side * 0.2, 12, 24);
            Mark.WidthRequest = Mark.HeightRequest = Mark.FontSize * 1.5;
            Mark.Margin = new Thickness(0, side * 0.08, side * 0.08, 0);
        }

        private void OnCardChanged(object? sender, PropertyChangedEventArgs e) => Update();

        private void Update()
        {
            _face.IsVisible = _card.IsFaceUp;
            _back.IsVisible = _card.IsFaceDown;
            SemanticProperties.SetDescription(Root, _card.AccessibleText);
            (Frame.Stroke, Frame.StrokeThickness, Mark.Text, Mark.BackgroundColor, Mark.IsVisible) = _card switch
            {
                { IsFound: true } => (FoundColor, 5d, "✓", FoundColor, true),
                { IsMissed: true } => (MissedColor, 5d, "✗", MissedColor, true),
                _ => ((Brush)Colors.Transparent, 0d, string.Empty, Colors.Transparent, false)
            };
        }
    }
}
