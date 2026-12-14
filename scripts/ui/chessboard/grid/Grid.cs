using System;
using System.Threading.Tasks;
using Godot;
using GFramework.Core.Abstractions.Controller;
using GFramework.Core.SourceGenerators.Abstractions.Logging;
using GFramework.Core.SourceGenerators.Abstractions.Rule;
using Bladesmith2048.global;
using Bladesmith2048.scripts.ui.chessboard.grid_cell;

namespace Bladesmith2048.scripts.ui.chessboard.grid;

[Log]
[ContextAware]
public partial class Grid : Control, IController
{
    /// <summary>
    ///     场景里预置的 4×4 格子节点，行优先（<c>index = row * 4 + col</c>）。
    ///     尺寸变化需要动态生成格子；页面在格子数与快照不一致时会直接报错跳过渲染。
    /// </summary>
    public GridCell[] Cells =>
    [
        GridCell11, GridCell12, GridCell13, GridCell14,
        GridCell21, GridCell22, GridCell23, GridCell24,
        GridCell31, GridCell32, GridCell33, GridCell34,
        GridCell41, GridCell42, GridCell43, GridCell44
    ];

    public override void _Ready()
    {
        __InjectGetNodes_Generated();
        _ = ReadyAsync();
    }

    private async Task ReadyAsync()
    {
        try
        {
            await GameEntryPoint.Architecture.WaitUntilReadyAsync();
            _log.Debug("Grid ready.");
        }
        catch (Exception ex)
        {
            _log.Error("Grid initialization failed.", ex);
        }
    }
}
