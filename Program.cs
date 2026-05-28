using CampusHub.ConfigCenter.Configuration;
using CampusHub.ConfigCenter.Middleware;
using CampusHub.ConfigCenter.Models;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Полностью пересобираем конфигурацию в понятном порядке
builder.Configuration.Sources.Clear();

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddXmlFile("portal.xml", optional: false, reloadOnChange: true)
    .AddIniFile("notifications.ini", optional: false, reloadOnChange: true)
    .AddTextFile("customsettings.txt")
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Notifications:Sender"] = "notifications-memory@campushub.local",
        ["FeatureFlags:MaintenanceWindow"] = "true"
    })
    .AddEnvironmentVariables()
    .AddCommandLine(args);

// Регистрация options
builder.Services.Configure<PortalOptions>(builder.Configuration.GetSection("Portal"));
builder.Services.Configure<NotificationOptions>(builder.Configuration.GetSection("Notifications"));

var app = builder.Build();

// Middleware с IOptions<PortalOptions>
app.UseMiddleware<PortalHeaderMiddleware>();

IConfigurationRoot configurationRoot = (IConfigurationRoot)app.Configuration;

static object BuildTree(IConfigurationSection section)
{
    var children = section.GetChildren().ToList();

    if (children.Count == 0)
    {
        return section.Value ?? string.Empty;
    }

    return children.ToDictionary(
        child => child.Key,
        child => BuildTree(child));
}

app.MapGet("/", () =>
{
    var html = """
               <h1>CampusHub.ConfigCenter</h1>
               <p>Учебный сервис диагностики и управления конфигурацией внутреннего портала колледжа.</p>
               <ul>
                   <li><a href="/config/raw">/config/raw</a></li>
                   <li><a href="/config/section/portal">/config/section/portal</a></li>
                   <li><a href="/config/tree">/config/tree</a></li>
                   <li><a href="/config/tree?section=Notifications">/config/tree?section=Notifications</a></li>
                   <li><a href="/config/connection">/config/connection</a></li>
                   <li><a href="/config/providers">/config/providers</a></li>
                   <li><a href="/config/custom">/config/custom</a></li>
                   <li><a href="/config/bind">/config/bind</a></li>
                   <li><a href="/config/options">/config/options</a></li>
                   <li><a href="/config/effective">/config/effective</a></li>
               </ul>
               """;

    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapGet("/config/raw", (IConfiguration config) =>
{
    return Results.Json(new
    {
        portalTitle = config["Portal:Title"],
        portalSupportEmail = config["Portal:SupportEmail"],
        portalSemester = config["Portal:Semester"],
        notificationsSender = config["Notifications:Sender"],
        portalBuilding = config["Portal:Building"],
        examMode = config["FeatureFlags:ExamMode"]
    });
});

app.MapGet("/config/section/portal", (IConfiguration config) =>
{
    var section = config.GetSection("Portal");

    var children = section.GetChildren()
        .Select(child => new
        {
            key = child.Key,
            value = child.Value,
            hasChildren = child.GetChildren().Any()
        });

    return Results.Json(new
    {
        path = section.Path,
        exists = section.Exists(),
        title = section["Title"],
        semester = section["Semester"],
        supportEmail = section["SupportEmail"],
        children
    });
});

app.MapGet("/config/tree", (IConfiguration config, string? section) =>
{
    var sectionName = string.IsNullOrWhiteSpace(section) ? "Portal" : section;
    var targetSection = config.GetSection(sectionName);

    if (!targetSection.Exists())
    {
        return Results.NotFound(new
        {
            message = "Section not found.",
            section = sectionName
        });
    }

    return Results.Json(new
    {
        section = sectionName,
        tree = BuildTree(targetSection)
    });
});

app.MapGet("/config/connection", (IConfiguration config) =>
{
    return Results.Json(new
    {
        defaultConnection = config.GetConnectionString("DefaultConnection")
    });
});

app.MapGet("/config/providers", () =>
{
    var providers = configurationRoot.Providers
        .Select((provider, index) => new
        {
            order = index + 1,
            providerType = provider.GetType().FullName,
            details = provider.ToString()
        });

    return Results.Json(providers);
});

app.MapGet("/config/custom", (IConfiguration config) =>
{
    return Results.Json(new
    {
        customWelcomeMessage = config["Custom:WelcomeMessage"],
        customOwner = config["Custom:Owner"],
        customMode = config["Custom:Mode"],
        portalBuildingFromFinalConfig = config["Portal:Building"]
    });
});

app.MapGet("/config/bind", (IConfiguration config) =>
{
    var portalOptions = new PortalOptions();
    config.GetSection("Portal").Bind(portalOptions);

    return Results.Json(portalOptions);
});

app.MapGet("/config/options", (IOptions<PortalOptions> portalOptions, IOptions<NotificationOptions> notificationOptions) =>
{
    return Results.Json(new
    {
        portal = portalOptions.Value,
        notifications = notificationOptions.Value
    });
});

app.MapGet("/config/effective", (IConfiguration config, IWebHostEnvironment environment) =>
{
    return Results.Json(new
    {
        environment = environment.EnvironmentName,
        finalValues = new
        {
            portalTitle = config["Portal:Title"],
            portalSupportEmail = config["Portal:SupportEmail"],
            notificationsSender = config["Notifications:Sender"],
            portalSemester = config["Portal:Semester"],
            portalBuilding = config["Portal:Building"]
        },
        explanation = new
        {
            portalTitle = "Итоговое значение приходит из command line, потому что AddCommandLine(args) подключен последним.",
            portalSupportEmail = "Итоговое значение приходит из environment variable Portal__SupportEmail, потому что AddEnvironmentVariables() идет позже JSON.",
            notificationsSender = "Итоговое значение приходит из in-memory коллекции, потому что AddInMemoryCollection(...) идет позже INI.",
            portalSemester = "Итоговое значение приходит из appsettings.Development.json, потому что оно переопределяет appsettings.json и позже не меняется.",
            portalBuilding = "Итоговое значение приходит из customsettings.txt, потому что custom provider подключен после XML."
        }
    });
});

app.Run();