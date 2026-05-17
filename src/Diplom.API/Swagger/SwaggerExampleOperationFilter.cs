using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Diplom.API.Swagger;

/// <summary>Добавляет примеры тел запросов для DTO в Swagger.</summary>
public class SwaggerExampleOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var bodyParam = operation.RequestBody;
        if (bodyParam?.Content == null || !bodyParam.Content.TryGetValue("application/json", out var mediaType))
            return;

        var typeName = mediaType.Schema?.Reference?.Id
            ?? context.ApiDescription.ParameterDescriptions.FirstOrDefault(p => p.Source.Id == "Body")?.Type?.Name;
        if (string.IsNullOrEmpty(typeName))
            return;

        object? example = typeName switch
        {
            "LoginRequest" => SwaggerExamples.LoginRequest,
            "RefreshRequest" => SwaggerExamples.RefreshRequest,
            "CreateProjectDto" => SwaggerExamples.CreateProject,
            "UpdateProjectDto" => SwaggerExamples.UpdateProject,
            "AddProjectMemberDto" => SwaggerExamples.AddProjectMember,
            "CreateBoardDto" => SwaggerExamples.CreateBoard,
            "CreateBoardColumnDto" => SwaggerExamples.CreateBoardColumn,
            "ReorderColumnsDto" => SwaggerExamples.ReorderColumns,
            "CreateTaskDto" => SwaggerExamples.CreateTask,
            "UpdateTaskDto" => SwaggerExamples.UpdateTask,
            "MoveTaskDto" => SwaggerExamples.MoveTask,
            "CreateTaskCommentDto" => SwaggerExamples.CreateTaskComment,
            _ => null
        };

        if (example != null)
            mediaType.Example = OpenApiExampleFromObject(example);
    }

    private static OpenApiObject OpenApiExampleFromObject(object obj)
    {
        var type = obj.GetType();
        var result = new OpenApiObject();
        foreach (var prop in type.GetProperties())
        {
            var value = prop.GetValue(obj);
            result[ToCamelCase(prop.Name)] = value == null
                ? new OpenApiNull()
                : value switch
                {
                    string s => new OpenApiString(s),
                    int i => new OpenApiInteger(i),
                    long l => new OpenApiLong(l),
                    bool b => new OpenApiBoolean(b),
                    DateTime dt => new OpenApiString(dt.ToString("O")),
                    IReadOnlyList<int> list => CreateOpenApiArray(list),
                    _ => new OpenApiString(value.ToString())
                };
        }
        return result;
    }

    private static string ToCamelCase(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s[1..];

    private static OpenApiArray CreateOpenApiArray(IReadOnlyList<int> list)
    {
        var arr = new OpenApiArray();
        foreach (var x in list)
            arr.Add(new OpenApiInteger(x));
        return arr;
    }
}
