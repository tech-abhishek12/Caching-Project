using Store.Api;
using Store.Data;
using Store.Data.Database;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<StoreExceptionHandler>();
builder.Services.AddStoreData(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync();
}

await app.RunAsync();
