var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors();
var app = builder.Build();

app.UseCors(x => x.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
app.UseDefaultFiles();
app.UseStaticFiles();

var allowedExtensions = new HashSet<string> {
    ".cs", ".js", ".ts", ".html", ".css", ".json", ".md",
    ".txt", ".xml", ".yaml", ".yml", ".sql", ".py", ".go",
    ".java", ".cpp", ".c", ".h", ".razor", ".csproj", ".sln",
    ".sh", ".bat", ".env", ".gitignore", ".config"
};

var ignoredFolders = new HashSet<string> {
    "bin", "obj", ".git", "node_modules", ".vs",
    "packages", ".idea", "dist", "build", "__pycache__"
};

app.MapGet("/api/tree", (string path) =>
{
    if (!Directory.Exists(path))
        return Results.BadRequest(new { error = "Папка не найдена: " + path });
    var tree = TreeHelper.Build(path, path, allowedExtensions, ignoredFolders);
    return Results.Ok(tree);
});

app.MapGet("/api/file", (string path) =>
{
    if (!File.Exists(path))
        return Results.BadRequest(new { error = "Файл не найден" });
    var ext = Path.GetExtension(path).ToLower();
    if (!allowedExtensions.Contains(ext))
        return Results.BadRequest(new { error = "Тип файла не поддерживается" });
    var content = File.ReadAllText(path);
    return Results.Ok(new { path, content });
});

app.MapPost("/api/file", async (HttpContext ctx) =>
{
    var body = await System.Text.Json.JsonSerializer.DeserializeAsync<SaveRequest>(ctx.Request.Body);
    if (body == null || string.IsNullOrEmpty(body.Path))
        return Results.BadRequest(new { error = "Нет пути" });
    try
    {
        File.WriteAllText(body.Path, body.Content ?? "");
        return Results.Ok(new { success = true, path = body.Path });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/api/create", async (HttpContext ctx) =>
{
    var body = await System.Text.Json.JsonSerializer.DeserializeAsync<SaveRequest>(ctx.Request.Body);
    if (body == null || string.IsNullOrEmpty(body.Path))
        return Results.BadRequest(new { error = "Нет пути" });
    if (File.Exists(body.Path))
        return Results.BadRequest(new { error = "Файл уже существует: " + body.Path });
    try
    {
        var dir = Path.GetDirectoryName(body.Path);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(body.Path, body.Content ?? "");
        return Results.Ok(new { success = true, path = body.Path });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

Console.WriteLine("=================================");
Console.WriteLine("  DeepSeek Chat сервер запущен!");
Console.WriteLine("  Открой браузер: http://localhost:5000");
Console.WriteLine("=================================");

app.Run("http://localhost:5000");

public record SaveRequest(string Path, string? Content);
public record FileNode(string Name, string Path, string Type, List<FileNode>? Children);

public static class TreeHelper
{
    public static FileNode Build(string rootPath, string currentPath, HashSet<string> allowed, HashSet<string> ignored)
    {
        var name = Path.GetFileName(currentPath);
        if (string.IsNullOrEmpty(name)) name = currentPath;
        var children = new List<FileNode>();
        try
        {
            foreach (var dir in Directory.GetDirectories(currentPath).OrderBy(d => d))
            {
                var dirName = Path.GetFileName(dir);
                if (ignored.Contains(dirName.ToLower())) continue;
                children.Add(Build(rootPath, dir, allowed, ignored));
            }
            foreach (var file in Directory.GetFiles(currentPath).OrderBy(f => f))
            {
                var ext = Path.GetExtension(file).ToLower();
                if (!allowed.Contains(ext)) continue;
                children.Add(new FileNode(Path.GetFileName(file), file, "file", null));
            }
        }
        catch { }
        return new FileNode(name, currentPath, "folder", children);
    }
}
