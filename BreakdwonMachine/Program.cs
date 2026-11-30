using BreakdwonMachine.Extensions;
using BreakdwonMachine.Testing.DataGenerators;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplicationServices(builder.Configuration, builder.Environment);

var app = builder.Build();

await app.UseApplicationPipelineAsync();

const bool ENABLE_DUMMY_DATA_GENERATOR = false;

if (ENABLE_DUMMY_DATA_GENERATOR)
{
    if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
    {
        await using var scope = app.Services.CreateAsyncScope();
        var generatorService = scope.ServiceProvider.GetRequiredService<TestDataGeneratorService>();
        await generatorService.GenerateAsync();
    }
    else
    {
        app.Logger.LogWarning(
            "ENABLE_DUMMY_DATA_GENERATOR bernilai true, namun dilewati karena environment saat ini adalah '{Environment}'.",
            app.Environment.EnvironmentName);
    }
}

await app.RunAsync();