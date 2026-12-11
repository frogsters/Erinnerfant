using System.ComponentModel;
using System.Windows.Input;
using Erinnerfant.ViewModels;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;

namespace Erinnerfant.Controls;

/// <summary>
/// The square board of the picture puzzle: every piece shows its part of one photo, turned by its rotation. A tap selects
/// a piece and a second tap swaps it; a piece can also be dragged onto another place.
/// </summary>
public sealed class PuzzleBoardView : ContentView
{
    /// <summary>Identifies the <see cref="Pieces"/> property.</summary>
    public static readonly BindableProperty PiecesProperty =
        BindableProperty.Create(nameof(Pieces), typeof(IReadOnlyList<PuzzlePieceViewModel>), typeof(PuzzleBoardView), propertyChanged: OnBoardChanged);

    /// <summary>Identifies the <see cref="GridSize"/> property.</summary>
    public static readonly BindableProperty GridSizeProperty =
        BindableProperty.Create(nameof(GridSize), typeof(int), typeof(PuzzleBoardView), 3, propertyChanged: OnBoardChanged);

    /// <summary>Identifies the <see cref="PhotoFile"/> property.</summary>
    public static readonly BindableProperty PhotoFileProperty =
        BindableProperty.Create(nameof(PhotoFile), typeof(string), typeof(PuzzleBoardView), propertyChanged: OnBoardChanged);

    /// <summary>Identifies the <see cref="SelectCommand"/> property.</summary>
    public static readonly BindableProperty SelectCommandProperty =
        BindableProperty.Create(nameof(SelectCommand), typeof(ICommand), typeof(PuzzleBoardView));

    /// <summary>Identifies the <see cref="MoveCommand"/> property.</summary>
    public static readonly BindableProperty MoveCommandProperty =
        BindableProperty.Create(nameof(MoveCommand), typeof(ICommand), typeof(PuzzleBoardView));

    private const double PieceGap = 2;
    private const string SlotKey = "slot";

    private readonly AbsoluteLayout _board = new();
    private readonly List<PieceView> _pieceViews = [];
    private double _boardSize;

    /// <summary>
    /// Initializes a new instance of the <see cref="PuzzleBoardView"/> class.
    /// </summary>
    public PuzzleBoardView()
    {
        Content = _board;
        _board.SizeChanged += (_, _) => LayoutPieces();
    }

    /// <summary>Gets or sets the pieces, in place order.</summary>
    public IReadOnlyList<PuzzlePieceViewModel>? Pieces
    {
        get => (IReadOnlyList<PuzzlePieceViewModel>?)GetValue(PiecesProperty);
        set => SetValue(PiecesProperty, value);
    }

    /// <summary>Gets or sets the number of rows and columns.</summary>
    public int GridSize
    {
        get => (int)GetValue(GridSizeProperty);
        set => SetValue(GridSizeProperty, value);
    }

    /// <summary>Gets or sets the photo file the pieces are cut from.</summary>
    public string? PhotoFile
    {
        get => (string?)GetValue(PhotoFileProperty);
        set => SetValue(PhotoFileProperty, value);
    }

    /// <summary>Gets or sets the command run with the tapped <see cref="PuzzlePieceViewModel"/>.</summary>
    public ICommand? SelectCommand
    {
        get => (ICommand?)GetValue(SelectCommandProperty);
        set => SetValue(SelectCommandProperty, value);
    }

    /// <summary>Gets or sets the command run with a <see cref="PuzzleMove"/> when a piece is dropped onto another place.</summary>
    public ICommand? MoveCommand
    {
        get => (ICommand?)GetValue(MoveCommandProperty);
        set => SetValue(MoveCommandProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        var side = Math.Min(widthConstraint, heightConstraint);
        if (double.IsInfinity(side))
        {
            side = double.IsInfinity(widthConstraint) ? heightConstraint : widthConstraint;
        }

        if (double.IsInfinity(side) || side <= 0)
        {
            side = 300;
        }

        base.MeasureOverride(side, side);
        return new Size(side, side);
    }

    private static void OnBoardChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((PuzzleBoardView)bindable).Rebuild();

    private void Rebuild()
    {
        foreach (var view in _pieceViews)
        {
            view.Detach();
        }

        _pieceViews.Clear();
        _board.Children.Clear();
        _boardSize = 0;
        if (Pieces is not { Count: > 0 } pieces || string.IsNullOrEmpty(PhotoFile))
        {
            return;
        }

        foreach (var piece in pieces)
        {
            var view = new PieceView(this, piece, PhotoFile);
            _pieceViews.Add(view);
            _board.Children.Add(view.Root);
        }

        LayoutPieces();
    }

    private void LayoutPieces()
    {
        var side = Math.Min(_board.Width, _board.Height);
        if (side <= 0 || _pieceViews.Count == 0)
        {
            return;
        }

        _boardSize = side;
        var cell = side / Math.Max(1, GridSize);
        foreach (var view in _pieceViews)
        {
            view.Layout(cell, side);
        }
    }

    /// <summary>The view of one piece: a clipped cell that shows its part of the photo.</summary>
    private sealed class PieceView
    {
        private readonly PuzzleBoardView _owner;
        private readonly PuzzlePieceViewModel _piece;
        private readonly AbsoluteLayout _clip = new() { IsClippedToBounds = true };
        private readonly Image _image;
        private readonly Border _frame;

        public PieceView(PuzzleBoardView owner, PuzzlePieceViewModel piece, string photoFile)
        {
            _owner = owner;
            _piece = piece;
            _image = new Image
            {
                Source = ImageSource.FromFile(photoFile),
                Aspect = Aspect.AspectFill,
                InputTransparent = true,
            };
            AutomationProperties.SetIsInAccessibleTree(_image, false);
            _clip.Children.Add(_image);
            _frame = new Border
            {
                Content = _clip,
                StrokeShape = new RoundRectangle { CornerRadius = 4 },
                Padding = 0,
            };

            Root = new Grid { Children = { _frame } };
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Execute(_owner.SelectCommand, _piece);
            Root.GestureRecognizers.Add(tap);

            var drag = new DragGestureRecognizer();
            drag.DragStarting += (_, e) => e.Data.Properties[SlotKey] = _piece.Slot;
            Root.GestureRecognizers.Add(drag);

            var drop = new DropGestureRecognizer { AllowDrop = true };
            drop.Drop += (_, e) =>
            {
                if (e.Data.Properties.TryGetValue(SlotKey, out var value) && value is int from && from != _piece.Slot)
                {
                    Execute(_owner.MoveCommand, new PuzzleMove(from, _piece.Slot));
                }
            };
            Root.GestureRecognizers.Add(drop);

            _piece.PropertyChanged += OnPieceChanged;
            Update();
        }

        public Grid Root { get; }

        public void Detach() => _piece.PropertyChanged -= OnPieceChanged;

        public void Layout(double cell, double board)
        {
            AbsoluteLayout.SetLayoutBounds(Root, new Rect(_piece.Column * cell, _piece.Row * cell, cell, cell));
            AbsoluteLayout.SetLayoutFlags(Root, AbsoluteLayoutFlags.None);
            _frame.Margin = new Thickness(PieceGap / 2);
            PlaceImage(cell, board);
        }

        private static void Execute(ICommand? command, object parameter)
        {
            if (command?.CanExecute(parameter) == true)
            {
                command.Execute(parameter);
            }
        }

        private void PlaceImage(double cell, double board)
        {
            var inner = cell - PieceGap;
            var scale = inner / cell;
            AbsoluteLayout.SetLayoutBounds(
                _image,
                new Rect(-_piece.SourceColumn * cell * scale, -_piece.SourceRow * cell * scale, board * scale, board * scale));
            AbsoluteLayout.SetLayoutFlags(_image, AbsoluteLayoutFlags.None);
            _clip.AnchorX = 0.5;
            _clip.AnchorY = 0.5;
        }

        private void OnPieceChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(PuzzlePieceViewModel.PieceIndex) && _owner._boardSize > 0)
            {
                PlaceImage(_owner._boardSize / Math.Max(1, _owner.GridSize), _owner._boardSize);
            }

            Update();
        }

        private void Update()
        {
            _clip.Rotation = _piece.Rotation;
            SemanticProperties.SetDescription(Root, _piece.AccessibleText);
            if (_piece.IsSelected)
            {
                _frame.Stroke = Colors.Gold;
                _frame.StrokeThickness = 5;
                Root.Scale = 0.94;
            }
            else if (_piece.ShowsCorrectFrame)
            {
                _frame.Stroke = Color.FromArgb("#2E7D32");
                _frame.StrokeThickness = 3;
                Root.Scale = 1;
            }
            else
            {
                _frame.Stroke = Color.FromArgb("#5D4037");
                _frame.StrokeThickness = 1;
                Root.Scale = 1;
            }
        }
    }
}
