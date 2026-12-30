using AIClothingConsultant.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddSingleton<MlClassifierService>();
builder.Services.AddSingleton<KnowledgeRagService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddHttpClient<OllamaService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();

// Minimal API endpoints for Chat & Cart AJAX
app.MapPost("/api/chat", async (ChatRequest req, OllamaService ollama, ILogger<Program> logger, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Message))
        return Results.BadRequest(new { error = "Tin nhắn không được để trống." });

    if (req.Message.Length > 2000)
        return Results.BadRequest(new { error = "Tin nhắn quá dài (tối đa 2000 ký tự)." });

    try
    {
        var opts = new OllamaService.ChatCallOptions(
            Version: string.IsNullOrWhiteSpace(req.Version) ? "v5" : req.Version.Trim(),
            Temperature: req.Temperature,
            Provider: req.Provider,
            RetrievalMode: req.RetrievalMode);

        var res = await ollama.SendMessageWithMetaAsync(req.Message, req.SessionId, opts, ct);
        return Results.Ok(new
        {
            reply = res.Reply,
            citations = res.Citations,
            mode = res.Mode,
            tin = res.Tin,
            tout = res.Tout,
            t_ret = Math.Round(res.TRetMs, 2),
            t_total = Math.Round(res.TTotalMs, 2),
            provider = res.Provider,
            model = res.ModelUsed,
            rewrittenQuery = res.RewrittenQuery
        });
    }
    catch (OperationCanceledException) when (ct.IsCancellationRequested)
    {
        return Results.StatusCode(499);
    }
    catch (TaskCanceledException ex)
    {
        logger.LogWarning(ex, "AI request timed out.");
        return Results.Json(
            new { error = "AI phản hồi quá lâu (hết thời gian chờ). Bạn vui lòng thử gửi lại câu hỏi ngắn gọn hơn nhé!" },
            statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (HttpRequestException ex)
    {
        logger.LogWarning(ex, "Cannot connect to AI service.");
        return Results.Json(
            new { error = "Không thể kết nối tới dịch vụ AI." },
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Unexpected error while calling AI service.");
        return Results.Json(
            new { error = "Đã xảy ra lỗi khi xử lý câu hỏi. Vui lòng thử lại sau giây lát." },
            statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.MapPost("/api/chat/reset", (ResetChatRequest? req, OllamaService ollama) =>
{
    ollama.ResetSystemPrompt(req?.SessionId);
    return Results.Ok(new { message = "Lịch sử chat đã được làm mới." });
});

app.MapGet("/api/products", async (ProductService products) =>
{
    return Results.Ok(await products.GetAllProductsAsync());
});

app.MapGet("/api/products/search", async (
    string? category, string? color, string? size, int? maxPrice, int? minPrice, string? keyword, string? gender,
    ProductService products) =>
{
    var list = await products.SearchAsync(category, color, size, maxPrice, minPrice, keyword, gender);
    return Results.Ok(list);
});

app.MapRazorPages();

app.Run();

public record ChatRequest(
    string Message,
    string? SessionId = null,
    string? Version = null,
    double? Temperature = null,
    string? Provider = null,
    string? RetrievalMode = null);

public record ResetChatRequest(string? SessionId = null);
