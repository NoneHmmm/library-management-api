using System.Text;
using Library.Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var connection = config.GetConnectionString("Library") ?? throw new InvalidOperationException("Missing ConnectionStrings:Library");
var key = config["Jwt:Key"];
if (key is not { Length: >= 32 } || config["Librarian:Password"] is not { Length: >= 12 and <= 256 })
    throw new InvalidOperationException("Configure Jwt:Key (32+ characters) and Librarian:Password (12–256 characters).");

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
var services = builder.Services;
services.AddSingleton(signingKey);
services.AddDbContext<LibraryDb>(options => options.UseNpgsql(connection));
services.AddControllers();
services.AddProblemDetails();
services.AddExceptionHandler<ApiErrors>();
services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddFixedWindowLimiter("login", limit =>
    {
        limit.PermitLimit = 20;
        limit.Window = TimeSpan.FromMinutes(1);
    });
});
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
    options.TokenValidationParameters = new()
    {
        ValidateIssuerSigningKey = true, IssuerSigningKey = signingKey,
        ValidateIssuer = true, ValidIssuer = "Library.Api",
        ValidateAudience = true, ValidAudience = "Library.Staff",
        ValidateLifetime = true, ClockSkew = TimeSpan.Zero
    });
services.AddAuthorization();
services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Library Management API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(doc => new() { [new OpenApiSecuritySchemeReference("Bearer", doc)] = [] });
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.Run();
