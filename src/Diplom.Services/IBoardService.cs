using Diplom.DTO;

namespace Diplom.Services;

public interface IBoardService
{
    Task<ProjectResult<BoardDto>> GetByProjectIdAsync(int projectId, CancellationToken ct = default);
    Task<ProjectResult<BoardDto>> GetByIdAsync(int boardId, CancellationToken ct = default);
    Task<ProjectResult<BoardDto>> CreateAsync(int projectId, CreateBoardDto dto, CancellationToken ct = default);
    Task<ProjectResult<BoardDto>> UpdateAsync(int boardId, UpdateBoardDto dto, CancellationToken ct = default);
    Task<ProjectOperationResult> DeleteAsync(int boardId, CancellationToken ct = default);
    Task<ProjectResult<IReadOnlyList<BoardColumnDto>>> GetColumnsAsync(int boardId, CancellationToken ct = default);
    Task<ProjectResult<BoardColumnDto>> GetColumnByIdAsync(int boardId, int columnId, CancellationToken ct = default);
    Task<ProjectResult<BoardColumnDto>> CreateColumnAsync(int boardId, CreateBoardColumnDto dto, CancellationToken ct = default);
    Task<ProjectResult<BoardColumnDto>> UpdateColumnAsync(int boardId, int columnId, UpdateBoardColumnDto dto, CancellationToken ct = default);
    Task<ProjectOperationResult> DeleteColumnAsync(int boardId, int columnId, CancellationToken ct = default);
    /// <summary>Изменяет порядок колонок по списку id (пересчёт OrderIndex).</summary>
    Task<ProjectResult<IReadOnlyList<BoardColumnDto>>> ReorderColumnsAsync(int boardId, ReorderColumnsDto dto, CancellationToken ct = default);
}
