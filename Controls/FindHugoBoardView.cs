using System.ComponentModel;
using System.Windows.Input;
using Erinnerfant.ViewModels;
using Microsoft.Maui.Controls.Shapes;

namespace Erinnerfant.Controls;

/// <summary>
/// The card table of "Finde Hugo" (issue #28): up to 5×5 portrait cards that share the available width, so even the
/// largest board fits a portrait phone. A face-up card shows the portrait and name, a face-down card the warm card back;
/// found cards get a green and missed cards a red frame with a mark, so the feedback never depends on color alone.
/// Cards turn without animation, which keeps the board calm for reduced motion.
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

    private const double CardGap = 6;
    private const double CardAspect = 1.3;
    private static readonly Color CardBack = Color.FromArgb("#E65100");
    private static readonly Color CardBackInner = Color.FromArgb("#FFB74D");
    private static readonly Color CardFace = Color.FromArgb("#FFF8E1");
    private static readonly Color FoundColor = Color.FromArgb("#2E7D32");
    private static readonly Color MissedColor = Color.FromArgb("#C62828");
    private static readonly Color EdgeColor = Color.FromArgb("#5D4037");

    private readonly Grid _grid = new() { ColumnSpacing = CardGap, RowSpacing = CardGap };
    private readonly List<CardView> _cardViews = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="FindHugoBoardView"/> class.
    /// </summary>
    public FindHugoBoardView()
    {
        Content = _grid;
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
        var width = double.IsInfinity(widthConstraint) || widthConstraint <= 0 ? 320 : widthConstraint;
        var columns = Math.Max(1, Columns);
        var rows = Math.Max(1, (int)Math.Ceiling((Cards?.Count ?? 0) / (double)columns));
        var cardWidth = (width - ((columns - 1) * CardGap)) / columns;
        var cardHeight = cardWidth * CardAspect;
        foreach (var view in _cardViews)
        {
            view.Resize(cardWidth);
        }

        var height = (rows * cardHeight) + ((rows - 1) * CardGap);
        base.MeasureOverride(width, height);
        return new Size(width, height);
    }

    private static void OnBoardChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((FindHugoBoardView)bindable).Rebuild();

    private void Rebuild()
    {
        foreach (var view in _cardViews)
        {
            view.Detach();
        }

        _cardViews.Clear();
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
            var view = new CardView(this, card);
            _cardViews.Add(view);
            Grid.SetColumn(view.Root, card.Index % columns);
            Grid.SetRow(view.Root, card.Index / columns);
            _grid.Children.Add(view.Root);
        }

        InvalidateMeasure();
    }

    /// <summary>The view of one card with its face and back.</summary>
    private sealed class CardView
    {
        private readonly FindHugoBoardView _owner;
        private readonly FindHugoCardViewModel _card;
        private readonly Grid _face;
        private readonly Grid _back;
        private readonly Label _name;
        private readonly Label _initials;
        private readonly Label _backMark;

        public CardView(FindHugoBoardView owner, FindHugoCardViewModel card)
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
                BackgroundColor = CardFace,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1,
                Padding = new Thickness(2, 1),
            };
            _face = new Grid
            {
                BackgroundColor = CardFace,
                RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) },
            };
            _face.Add(photo);
            _face.Add(_initials);
            _face.Add(_name, 0, 1);

            _backMark = new Label
            {
                Text = "?",
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            };
            _back = new Grid { BackgroundColor = CardBack, Padding = 5 };
            _back.Add(new Border
            {
                Stroke = CardBackInner,
                StrokeThickness = 2,
                StrokeShape = new RoundRectangle { CornerRadius = 6 },
                Background = Colors.Transparent,
                Content = _backMark,
                InputTransparent = true,
            });

            Mark = new Label
            {
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.White,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start,
                Margin = 3,
                InputTransparent = true,
            };
            Frame = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Padding = 0,
                Content = new Grid { Children = { _face, _back, Mark } },
            };
            Root = new Grid { Children = { Frame } };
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

        public void Resize(double cardWidth)
        {
            _name.FontSize = Math.Clamp(cardWidth * 0.16, 11, 20);
            _initials.FontSize = Math.Clamp(cardWidth * 0.35, 16, 44);
            _backMark.FontSize = Math.Clamp(cardWidth * 0.45, 18, 56);
            Mark.FontSize = Math.Clamp(cardWidth * 0.2, 12, 24);
            Mark.WidthRequest = Mark.HeightRequest = Mark.FontSize * 1.5;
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
                _ => (EdgeColor, 1d, string.Empty, Colors.Transparent, false)
            };
        }
    }
}
