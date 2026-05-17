using Diplom.DTO;
using Diplom.Entities;
using Diplom.Repositories;

namespace Diplom.Services;

public class BoardService : IBoardService
{
    private readonly IBoardRepository _boardRepository;
    private readonly IBoardColumnRepository _columnRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUserService _currentUser;

    public BoardService(
        IBoardRepository boardRepository,
        IBoardColumnRepository columnRepository,
        IProjectRepository projectRepository,
        ICurrentUserService currentUser)
    {
        _boardRepository = boardRepository;
        _columnRepository = columnRepository;
        _projectRepository = projectRepository;
        _currentUser = currentUser;
    }

    private async Task<ProjectAccessStatus> CheckProjectAccessAsync(int projectId, CancellationToken ct)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null) return ProjectAccessStatus.Forbidden;
        // Boss can view any project's board
        var role = _currentUser.GetCurrentUserRole();
        if (role == RoleConstants.Boss) return ProjectAccessStatus.Ok;
        return await _projectRepository.IsMemberAsync(projectId, userId.Value, ct)
            ? ProjectAccessStatus.Ok
            : ProjectAccessStatus.Forbidden;
    }

    private async Task<ProjectAccessStatus> CheckBoardAccessAsync(int boardId, CancellationToken ct)
    {
        var board = await _boardRepository.GetByIdAsync(boardId, ct);
        if (board == null) return ProjectAccessStatus.NotFound;
        return await CheckProjectAccessAsync(board.ProjectId, ct);
    }

    public async Task<ProjectResult<BoardDto>> GetByProjectIdAsync(int projectId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<BoardDto>(null, access);
        var board = await _boardRepository.GetByProjectIdAsync(projectId, ct);
        if (board == null)
            return new ProjectResult<BoardDto>(null, ProjectAccessStatus.NotFound);
        return new ProjectResult<BoardDto>(ToBoardDto(board), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<BoardDto>> GetByIdAsync(int boardId, CancellationToken ct = default)
    {
        var access = await CheckBoardAccessAsync(boardId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<BoardDto>(null, access);
        var board = await _boardRepository.GetByIdWithColumnsAsync(boardId, ct);
        if (board == null)
            return new ProjectResult<BoardDto>(null, ProjectAccessStatus.NotFound);
        return new ProjectResult<BoardDto>(ToBoardDto(board), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<BoardDto>> CreateAsync(int projectId, CreateBoardDto dto, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<BoardDto>(null, access);
        var existing = await _boardRepository.GetByProjectIdAsync(projectId, ct);
        if (existing != null)
            return new ProjectResult<BoardDto>(ToBoardDto(existing), ProjectAccessStatus.Ok);
        var board = new Board
        {
            ProjectId = projectId,
            Name = string.IsNullOrWhiteSpace(dto.Name) ? "Канбан" : dto.Name.Trim()
        };
        board = await _boardRepository.AddAsync(board, ct);
        return new ProjectResult<BoardDto>(ToBoardDto(board), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<BoardDto>> UpdateAsync(int boardId, UpdateBoardDto dto, CancellationToken ct = default)
    {
        var access = await CheckBoardAccessAsync(boardId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<BoardDto>(null, access);
        var board = await _boardRepository.UpdateAsync(boardId, b =>
        {
            if (dto.Name != null) b.Name = dto.Name.Trim();
        }, ct);
        if (board == null)
            return new ProjectResult<BoardDto>(null, ProjectAccessStatus.NotFound);
        return new ProjectResult<BoardDto>(ToBoardDto(board), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectOperationResult> DeleteAsync(int boardId, CancellationToken ct = default)
    {
        var access = await CheckBoardAccessAsync(boardId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectOperationResult(access);
        var deleted = await _boardRepository.DeleteAsync(boardId, ct);
        return deleted ? new ProjectOperationResult(ProjectAccessStatus.Ok) : new ProjectOperationResult(ProjectAccessStatus.NotFound);
    }

    public async Task<ProjectResult<IReadOnlyList<BoardColumnDto>>> GetColumnsAsync(int boardId, CancellationToken ct = default)
    {
        var access = await CheckBoardAccessAsync(boardId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<IReadOnlyList<BoardColumnDto>>(null, access);
        var columns = await _columnRepository.GetByBoardIdOrderedAsync(boardId, ct);
        var dtos = columns.Select(ToColumnDto).ToList();
        return new ProjectResult<IReadOnlyList<BoardColumnDto>>(dtos, ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<BoardColumnDto>> GetColumnByIdAsync(int boardId, int columnId, CancellationToken ct = default)
    {
        var access = await CheckBoardAccessAsync(boardId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<BoardColumnDto>(null, access);
        var column = await _columnRepository.GetByIdAsync(columnId, ct);
        if (column == null || column.BoardId != boardId)
            return new ProjectResult<BoardColumnDto>(null, ProjectAccessStatus.NotFound);
        return new ProjectResult<BoardColumnDto>(ToColumnDto(column), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<BoardColumnDto>> CreateColumnAsync(int boardId, CreateBoardColumnDto dto, CancellationToken ct = default)
    {
        var access = await CheckBoardAccessAsync(boardId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<BoardColumnDto>(null, access);
        var orderIndex = dto.OrderIndex ?? await _columnRepository.GetNextOrderIndexAsync(boardId, ct);
        var column = new BoardColumn
        {
            BoardId = boardId,
            Title = dto.Title.Trim(),
            OrderIndex = orderIndex
        };
        column = await _columnRepository.AddAsync(column, ct);
        return new ProjectResult<BoardColumnDto>(ToColumnDto(column), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<BoardColumnDto>> UpdateColumnAsync(int boardId, int columnId, UpdateBoardColumnDto dto, CancellationToken ct = default)
    {
        var access = await CheckBoardAccessAsync(boardId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<BoardColumnDto>(null, access);
        var column = await _columnRepository.GetByIdAsync(columnId, ct);
        if (column == null || column.BoardId != boardId)
            return new ProjectResult<BoardColumnDto>(null, ProjectAccessStatus.NotFound);
        await _columnRepository.UpdateAsync(columnId, c =>
        {
            if (dto.Title != null) c.Title = dto.Title.Trim();
            if (dto.OrderIndex.HasValue) c.OrderIndex = dto.OrderIndex.Value;
        }, ct);
        column = await _columnRepository.GetByIdAsync(columnId, ct);
        return new ProjectResult<BoardColumnDto>(ToColumnDto(column!), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectOperationResult> DeleteColumnAsync(int boardId, int columnId, CancellationToken ct = default)
    {
        var access = await CheckBoardAccessAsync(boardId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectOperationResult(access);
        var column = await _columnRepository.GetByIdAsync(columnId, ct);
        if (column == null || column.BoardId != boardId)
            return new ProjectOperationResult(ProjectAccessStatus.NotFound);
        var deleted = await _columnRepository.DeleteAsync(columnId, ct);
        return deleted ? new ProjectOperationResult(ProjectAccessStatus.Ok) : new ProjectOperationResult(ProjectAccessStatus.NotFound);
    }

    public async Task<ProjectResult<IReadOnlyList<BoardColumnDto>>> ReorderColumnsAsync(int boardId, ReorderColumnsDto dto, CancellationToken ct = default)
    {
        var access = await CheckBoardAccessAsync(boardId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<IReadOnlyList<BoardColumnDto>>(null, access);
        if (dto.ColumnIds == null || dto.ColumnIds.Count == 0)
            return new ProjectResult<IReadOnlyList<BoardColumnDto>>(null, ProjectAccessStatus.NotFound);
        var reordered = await _columnRepository.ReorderAsync(boardId, dto.ColumnIds, ct);
        if (!reordered)
            return new ProjectResult<IReadOnlyList<BoardColumnDto>>(null, ProjectAccessStatus.NotFound);
        var columns = await _columnRepository.GetByBoardIdOrderedAsync(boardId, ct);
        return new ProjectResult<IReadOnlyList<BoardColumnDto>>(columns.Select(ToColumnDto).ToList(), ProjectAccessStatus.Ok);
    }

    private static BoardDto ToBoardDto(Board b) =>
        new(b.Id, b.ProjectId, b.Name, b.CreatedAt);

    private static BoardColumnDto ToColumnDto(BoardColumn c) =>
        new(c.Id, c.BoardId, c.Title, c.OrderIndex, c.CreatedAt);
}
