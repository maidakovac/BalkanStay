using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using RS1_2024_25.API.Data;
using RS1_2024_25.API.Helper;
using RS1_2024_25.API.Helper.Auth;
using RS1_2024_25.API.Services;
using Stripe;

var config = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", false)
    .AddEnvironmentVariables() 
    .Build();

// Configure Stripe
var stripeSecretKey = config["Stripe:SecretKey"];
if (!string.IsNullOrWhiteSpace(stripeSecretKey))
{
    Stripe.StripeConfiguration.ApiKey = stripeSecretKey;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(config.GetConnectionString("db1")));

// redis caching configuration
var redisConfiguration = config["Redis:Configuration"];
if (!string.IsNullOrEmpty(redisConfiguration))
{
    try
    {
        builder.Services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConfiguration;
            options.InstanceName = config["Redis:InstanceName"] ?? "BalkanStay:";
        });
    }
    catch (Exception ex)
    {
        // ako redis ne moze da se konfiguriše, koristi in-memory cache
        Console.WriteLine($"Warning: Redis configuration failed: {ex.Message}. Using in-memory cache.");
        builder.Services.AddDistributedMemoryCache();
    }
}
else
{
    // fallback na in-memory cache ako redis nije konfigurisan
    builder.Services.AddDistributedMemoryCache();
}

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(x => x.OperationFilter<MyAuthorizationSwaggerHeader>());
builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<TwoFactorAuthService>();
builder.Services.AddScoped<MyAuthService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<IRedisCacheService, RedisCacheService>();
builder.Services.AddScoped<IApartmentCacheInvalidationService, ApartmentCacheInvalidationService>();
builder.Services.AddScoped<PaymentIntentService>(provider =>
{
    var configuration = provider.GetRequiredService<IConfiguration>();
    var apiKey = configuration["Stripe:SecretKey"];
    if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Contains("YourTestKeyHere"))
    {
        throw new InvalidOperationException("Stripe API key is not configured.");
    }

    return new PaymentIntentService(new StripeClient(apiKey));
});
builder.Services.AddScoped<RefundService>(provider =>
{
    var configuration = provider.GetRequiredService<IConfiguration>();
    var apiKey = configuration["Stripe:SecretKey"];
    if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Contains("YourTestKeyHere"))
    {
        throw new InvalidOperationException("Stripe API key is not configured.");
    }

    return new RefundService(new StripeClient(apiKey));
});
builder.Services.AddScoped(provider =>
    new Lazy<PaymentIntentService>(() => provider.GetRequiredService<PaymentIntentService>()));
builder.Services.AddScoped(provider =>
    new Lazy<RefundService>(() => provider.GetRequiredService<RefundService>()));
builder.Services.AddScoped<StripeService>();
builder.Services.AddScoped<ReservationCheckoutService>();
builder.Services.AddTransient<MyTokenGenerator>();
builder.Services.AddTransient<PasswordHasherService>();



builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigin",

      builder => builder.WithOrigins("http://localhost:4200") 

                        .AllowAnyMethod() 

                        .AllowAnyHeader()); 


});

//builder.Services.AddMailKit(config => config.UseMailKit(builder.Configuration.GetSection("MailKitOptions").Get<MailKitOptions>()));


var app = builder.Build();

app.UseCors("AllowSpecificOrigin");

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}



app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("AllowAngular"); 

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
