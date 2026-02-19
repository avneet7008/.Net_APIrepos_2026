using Microsoft.AspNetCore.Builder;
using Swashbuckle.AspNetCore;
using Microsoft.AspNetCore.Http.HttpResults;
using System.ComponentModel.DataAnnotations; // Add this using directive

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        var app = builder.Build();

        app.Use(async (context, next) =>
        {
            if (context.Request.Path == "/unauthorized")
            {
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Unauthorized access");
                return;
            }
            await next();
        });

        app.Use(async (context, next) =>
        {
            var isAuthenticated = context.Request.Query["authenticated"] != "true";
            if (!isAuthenticated)
            {
                context.Response.StatusCode = 403;
                await context.Response.WriteAsync("Access Denied");
                await next();
            }
            context.Response.Cookies.Append("SecureCookie", "SecureData", new CookieOptions
            {
                HttpOnly = true,
                Secure = true
            });
            await next();
        });

        var users = new List<User>
        {
            new User { Id = 1, Name = "Alice", Email = "test@test.com" },
            new User { Id = 2, Name = "Bob", Email = "test2@test.com" },
            new User { Id = 3, Name = "Charlie", Email = "test3@test.com" }
        };
        // 1. Use Swagger UI if in development
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
         
        app.MapGet("/", () => "Open: http://localhost:5120/swagger/index.html").ExcludeFromDescription();
      
        app.MapGet("/api/Users", () => {
            return users;
        });

        app.MapGet("/blogs/{id}", Results<Ok<User>, NotFound> (int id) => {
            if (id < 0 || id >= users.Count)
            {
                return TypedResults.NotFound();
            }
            else
            {
                return TypedResults.Ok(users[id]);
            }
        });

        app.MapPost("/Users", (User newUser) => {
            users.Add(newUser);
            return Results.Created($"/api/Users/{users.Count - 1}", newUser);
        });

        app.MapDelete("/Users/{id}", (int id) => {
            if (id < 0 || id >= users.Count)
            {
                return Results.NotFound();
            }
            else
            {
                users.RemoveAt(id);
                return Results.NoContent();
            }
        });

        app.MapPut("/Users/{id}", (int id, User updatedUser) => {
            if (id < 0 || id >= users.Count)
            {
                return Results.NotFound();
            }
            else
            {
                users[id] = updatedUser;
                return Results.Ok(updatedUser);
            }
        });
        app.Run();
    }

    public class User
    {
        public required int Id { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [StringLength(50, MinimumLength = 3)]
        public string Name { get; set; }

        [Required]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }
    }
}
