
using LSC.AgenticUserPortal.Api.Entities;
using LSC.AgenticUserPortal.Api.Repositories;
using LSC.AgenticUserPortal.Api.Services;
using LSC.PersonalNotes.API.Filters;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Logging;
using OpenAI;
using Serilog;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Serialization;

namespace LSC.AgenticUserPortal.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // Configure Serilog with the settings
            Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.Debug()
            .MinimumLevel.Information()
            .Enrich.FromLogContext()
            .CreateBootstrapLogger();

            try
            {
                var builder = WebApplication.CreateBuilder(args);


                Log.Information("Starting the Lsc agentic User Portal API...");

                // Add services to the container.

                //use this for real database on your sql server
                builder.Services.AddDbContext<LscagenticUserPortalContext>(options =>
                {
                    options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DbContext"),
                    providerOptions => providerOptions.EnableRetryOnFailure()
                    ).EnableSensitiveDataLogging().EnableDetailedErrors();
                }
                  );

                var openAiApiKey = builder.Configuration["OpenAI:ApiKey"];

                builder.Services.AddHttpClient("OpenAI", client =>
                {
                    client.BaseAddress = new Uri("https://api.openai.com/v1/");

                    // Don't crash startup if key missing; you'll handle it in controller.
                    if (!string.IsNullOrWhiteSpace(openAiApiKey))
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", openAiApiKey);
                });

                builder.Services.AddControllers(options =>
                {
                    options.Filters.Add<GlobalExceptionFilter>();
                }).ConfigureApiBehaviorOptions(options =>
                {
                    options.SuppressModelStateInvalidFilter = true; // Disable automatic validation
                })
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                });

                builder.Services.AddScoped<IUserRepository, UserRepository>();
                builder.Services.AddScoped<IUserService, UserService>();

                builder.Services.AddControllers();
                // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
                builder.Services.AddOpenApi();

                // ➡️ MISSING: Add SwaggerGen service registration for UI configuration
                builder.Services.AddSwaggerGen();

                // In production, modify this with the actual domains you want to allow
                builder.Services.AddCors(options =>
                {
                    options.AddPolicy("default", policy =>
                    {
                        policy.AllowAnyOrigin()
                              .AllowAnyHeader()
                              .AllowAnyMethod();
                    });
                });


                var app = builder.Build();

                // Configure the HTTP request pipeline.
                app.UseCors("default");

                app.UseExceptionHandler(errorApp =>
                {
                    errorApp.Run(async context =>
                    {
                        var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
                        var exception = exceptionHandlerPathFeature?.Error;

                        Log.Error(exception, "Unhandled exception occurred. {ExceptionDetails}", exception?.ToString());
                        Console.WriteLine(exception?.ToString());
                        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                        await context.Response.WriteAsync("An unexpected error occurred. Please try again later.");
                    });
                });

                // Configure the HTTP request pipeline.
                if (app.Environment.IsDevelopment())
                {
                    // ➡️ MISSING: Add middleware to serve Swagger JSON
                    app.UseSwagger();
                    // ➡️ MISSING: Add middleware to serve the Swagger UI page
                    app.UseSwaggerUI();
                    app.MapOpenApi();
                }

                app.UseHttpsRedirection();

                
                app.MapControllers();

                app.Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Host terminated unexpectedly");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}
