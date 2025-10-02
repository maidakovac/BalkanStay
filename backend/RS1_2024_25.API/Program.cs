using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Helper;
using RS1_2024_25.API.Helper.Auth;
using RS1_2024_25.API.Services;
using StackExchange.Redis;

var config = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", false)
    .AddEnvironmentVariables() 
    .Build();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(config.GetConnectionString("db1")));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(x => x.OperationFilter<MyAuthorizationSwaggerHeader>());
builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<TwoFactorAuthService>();
builder.Services.AddScoped<MyAuthService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddTransient<MyTokenGenerator>();
builder.Services.AddTransient<PasswordHasherService>();

// Configure Redis
var redisConnectionString = config["Redis:ConnectionString"] ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = ConfigurationOptions.Parse(redisConnectionString, true);
    configuration.AbortOnConnectFail = false; // Allow app to start even if Redis is not available
    return ConnectionMultiplexer.Connect(configuration);
});

// Register Cache Service
builder.Services.AddScoped<ICacheService, CacheService>();



builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigin",

      builder => builder.WithOrigins("http://localhost:4200") 

                        .AllowAnyMethod() 

                        .AllowAnyHeader()); 


});

builder.Services.AddControllers();

//builder.Services.AddMailKit(config => config.UseMailKit(builder.Configuration.GetSection("MailKitOptions").Get<MailKitOptions>()));


var app = builder.Build();

app.UseCors("AllowSpecificOrigin");

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}



app.UseSwagger();
app.UseSwaggerUI();


app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapControllers();



using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var dbContext = services.GetRequiredService<ApplicationDbContext>();
    var passwordHasherService = new PasswordHasherService(dbContext);

    passwordHasherService.HashPasswordsForAllUsers();
}


app.Run();
