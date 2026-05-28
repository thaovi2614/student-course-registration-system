
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using QLSINHVIEN2.Data;
using System.Text;
using System.Security.Claims;


var builder = WebApplication.CreateBuilder(args);

// Controllers + DbContext
builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// AuthN/Z (JWT)
builder.Services.AddAuthentication("Bearer").AddJwtBearer("Bearer", o =>
{
    o.TokenValidationParameters = new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!)),
        //
        NameClaimType = ClaimTypes.NameIdentifier, // hoặc JwtRegisteredClaimNames.Sub
        RoleClaimType = ClaimTypes.Role
        //
    };
});
builder.Services.AddAuthorization();

// CORS (cho frontend dev)
builder.Services.AddCors(p => p.AddPolicy("AllowAll",
    c => c.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

// Swagger + Bearer
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    var s = new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Nh?p: Bearer {token}"
    };
    c.AddSecurityDefinition("Bearer", s);
    c.AddSecurityRequirement(new()
    {
        { new Microsoft.OpenApi.Models.OpenApiSecurityScheme { Reference = new() {
              Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer"}}, Array.Empty<string>() }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(); app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.Run();

