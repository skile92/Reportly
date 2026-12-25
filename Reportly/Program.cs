using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Reportly.BackgroundJobs;
using Reportly.Infrastructure;
using Reportly.Persistance;
using Reportly.Services;
using Reportly.Settings;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AwsCognitoSettings>(builder.Configuration.GetSection("AwsCognito"));
builder.Services.Configure<AwsStorageSettings>(builder.Configuration.GetSection("AwsStorage"));
builder.Services.Configure<PaymentSettings>(builder.Configuration.GetSection("Payment"));
builder.Services.Configure<PdfSettings>(builder.Configuration.GetSection("Pdf"));

// Configure Cognito Authentication
var cognitoSettings = builder.Configuration.GetSection("AwsCognito").Get<AwsCognitoSettings>();
builder.Services.AddCognitoIdentity();

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;

    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    //options.DefaultChallengeScheme = "Cognito";
})
.AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
});

// Existing services
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IStorageService, StorageService>();
builder.Services.AddSingleton<IPdfConverter, PdfConverter>();
builder.Services.AddScoped<IUserAccessor, UserAccessor>();
builder.Services.AddScoped<IAdministrationService, AdministrationService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped(x => x.GetRequiredService<IOptions<PaymentSettings>>().Value);

//TODO: uncomment in production
builder.Services.AddHostedService<ExtendSubscriptionJob>();

builder.Services.AddDbContext<ReportlyDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetValue<string>("ConnectionString")));


builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "GoReportly API", Version = "v1" });

    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        Name = "Authorization",
        In = ParameterLocation.Header,
        Description = "API Key authentication using the 'Authorization' header"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddControllersWithViews();

builder.Services.AddEndpointsApiExplorer();

//TODO: uncomment in production
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(80);
});

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.UseHsts();

using (var scope = app.Services.CreateScope())
{
    var pdfConverter = scope.ServiceProvider.GetRequiredService<IPdfConverter>();
    await pdfConverter.Initialize();
}

app.Run();