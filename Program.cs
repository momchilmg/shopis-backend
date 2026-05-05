using Microsoft.EntityFrameworkCore;
using ShopIS.Data;
using ShopIS.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// ATTENTION! CORS policy is configured to allow all origins, methods, and headers for development purposes only.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<OrderService>();

var app = builder.Build();

app.UseCors("AllowAll");
app.MapControllers();

app.Run();
