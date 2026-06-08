using MyApp.Application;
using MyApp.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// 合成ルート（Composition Root）。
// 具体実装の結線は Api（最外殻）だけが知る。Application/Domain は実装を知らない。
builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
builder.Services.AddScoped<PlaceOrderUseCase>();

var app = builder.Build();

app.MapPost("/orders", async (PlaceOrderCommand command, PlaceOrderUseCase useCase, CancellationToken ct) =>
{
    var id = await useCase.ExecuteAsync(command, ct);
    return Results.Created($"/orders/{id}", new { id });
});

app.Run();

// 統合テスト等から参照できるよう公開（NetArchTest のサンプルでは未使用）。
public partial class Program;
