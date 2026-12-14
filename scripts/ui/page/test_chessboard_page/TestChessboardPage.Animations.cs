using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.ui.chessboard.tile;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

public partial class TestChessboardPage
{
    private bool CanAnimateMove(ChessboardChangedEvent @event)
    {
        var before = @event.PreviousView;
        if (before is null || _displayedView is null || @event.Movements.IsDefaultOrEmpty
            || before.Rows != _displayedView.Rows || before.Cols != _displayedView.Cols
            || @event.View.Rows != before.Rows || @event.View.Cols != before.Cols
            || !_displayedView.Cells.AsSpan().SequenceEqual(before.Cells.AsSpan())
            || _tiles.Length != before.CellCount)
            return false;

        var sources = new HashSet<int>();
        var targets = new HashSet<int>();
        foreach (var movement in @event.Movements)
        {
            if ((uint)movement.SourceIndex >= _tiles.Length || (uint)movement.TargetIndex >= _tiles.Length
                || _tiles[movement.SourceIndex] is not { } tile || !IsInstanceValid(tile)
                || !sources.Add(movement.SourceIndex)
                || (!movement.MergesIntoTarget && !targets.Add(movement.TargetIndex)))
                return false;
        }

        return sources.Count == _tiles.Count(static tile => tile is not null);
    }

    private void BeginMove(ChessboardChangedEvent @event)
    {
        _activeMove = @event;
        var generation = ++_presentationGeneration;
        var previous = _tiles;
        _tiles = new Tile?[@event.View.CellCount];
        var slides = new List<Task<bool>>();
        foreach (var movement in @event.Movements)
        {
            var tile = previous[movement.SourceIndex]!;
            if (movement.MergesIntoTarget)
                _mergingTiles.Add(tile);
            else
                _tiles[movement.TargetIndex] = tile;

            slides.Add(tile.SlideToAsync(_positions[movement.TargetIndex]));
        }

        _ = AwaitMoveAsync(generation, slides);
    }

    private async Task AwaitMoveAsync(int generation, List<Task<bool>> slides)
    {
        try
        {
            await Task.WhenAll(slides);
            // 子节点退出时也会结算等待；延后收尾，避开场景树正在删除子节点的阶段。
            Callable.From(() => FinishMoveIfCurrent(generation)).CallDeferred();
        }
        catch (Exception exception)
        {
            if (!IsInstanceValid(this) || !IsInsideTree() || generation != _presentationGeneration)
                return;

            _log.Error("Chessboard slide animation failed; applying the final view.", exception);
            Callable.From(() => FinishMoveIfCurrent(generation)).CallDeferred();
        }
    }

    private void FinishMoveIfCurrent(int generation)
    {
        if (IsInstanceValid(this) && IsInsideTree() && generation == _presentationGeneration)
            FinishMove();
    }

    private void FinishMove()
    {
        if (_activeMove is not { } @event)
            return;

        // 先使旧等待失效，再停止 Tween，避免取消回调重入本轮收尾。
        _activeMove = null;
        _presentationGeneration++;
        foreach (var tile in _mergingTiles)
            RetireTile(tile);
        _mergingTiles.Clear();

        for (var index = 0; index < _tiles.Length; index++)
        {
            if (_tiles[index] is { } tile && IsInstanceValid(tile))
            {
                tile.StopSlide();
                tile.Position = _positions[index];
                tile.Size = Board.Cells[index].Size;
                tile.SetValue(@event.View.Cells[index]);
            }
            else if (@event.View.Cells[index] > 0)
                CreateTile(index, @event.View.Cells[index]);
        }

        _displayedView = @event.View;
        UpdateBlueprintHud(@event.View);
        FlushRender();
    }

    private void CancelActiveMove()
    {
        _activeMove = null;
        _presentationGeneration++;
        foreach (var tile in _tiles)
            if (tile is not null && IsInstanceValid(tile))
                tile.StopSlide();
        foreach (var tile in _mergingTiles)
            RetireTile(tile);
        _mergingTiles.Clear();
    }
}
