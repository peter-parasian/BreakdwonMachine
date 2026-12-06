using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;

namespace BreakdwonMachine.Extensions;

public static class ApplicationBuilderExtensions
{
    public static async Task UseApplicationPipelineAsync(this WebApplication app)
    {
        app.UseExceptionHandler();

        app.Use(async (context, next) =>
        {
            try
            {
                await next(context);
            }
            catch (Exception ex) when (!context.Response.HasStarted)
            {
                var exceptionHandler = context.RequestServices.GetRequiredService<IExceptionHandler>();
                if (!await exceptionHandler.TryHandleAsync(context, ex, context.RequestAborted))
                {
                    throw;
                }
            }
        });

        app.UseStatusCodePages();
        app.UseResponseCompression();

        var isDevOrTesting = app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing");

        if (!isDevOrTesting)
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        if (isDevOrTesting)
        {
            app.UseCors("DevAndTestingCors");
            app.UseSwagger();
            app.UseSwaggerUI();

            await using var scope = app.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            await DbSeeder.SeedAsync(context, passwordHasher);
        }

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapHealthChecks("/health");
    }
}