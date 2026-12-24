using Aspire.Hosting.Docker.Resources.ServiceNodes;
using Aspire.Hosting.Yarp.Transforms;
using Yarp.ReverseProxy.Transforms;

const string apiPathPrefix = "/api";
const string databaseName = "conduit-db";

var builder = DistributedApplication.CreateBuilder(args);

builder.AddDockerComposeEnvironment("compose");

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume(isReadOnly: false)
    .PublishAsDockerComposeService((_, service) =>
    {
        // Docker Compose, unlike Aspire, does not create the database or wait until it is ready.
        service.Environment["POSTGRES_DB"] = databaseName;
        service.Healthcheck = new Healthcheck
        {
            Test = ["CMD-SHELL", $"pg_isready -h 127.0.0.1 -U postgres -d {databaseName}"],
            Interval = "2s",
            Timeout = "5s",
            Retries = 30,
            StartPeriod = "5s",
        };
    });
var conduitDb = postgres.AddDatabase(databaseName);

var rabbitMq = builder.AddRabbitMQ("rabbitmq")
    .WithDataVolume(isReadOnly: false)
    .WithManagementPlugin();

// The API's launch profile is for running it without Aspire, which assigns its own endpoints.
var api = builder.AddDotnetProject(
        "api",
        "../WebApi/Conduit.Host.WebApi.csproj",
        options => options.ExcludeLaunchProfile = true)
    .WithEnvironment("DATABASE_PROVIDER", "postgresql")
    .WithHttpsEndpoint()
    .WithReference(conduitDb)
    .WaitFor(conduitDb)
    .WithReference(rabbitMq)
    .WaitFor(rabbitMq);

AddModuleMigrations(
    "identity-migrations",
    "Conduit.Identity.Infrastructure.Persistence.IdentityNpgsqlDbContext",
    "../../Modules/Identity/Infrastructure/Conduit.Identity.Infrastructure.csproj");
AddModuleMigrations(
    "tags-migrations",
    "Conduit.Tags.Core.Infrastructure.Persistence.TagsNpgsqlDbContext",
    "../../Modules/Tags/Core/Conduit.Tags.Core.csproj");
AddModuleMigrations(
    "articles-migrations",
    "Conduit.Articles.Infrastructure.Persistence.ArticlesNpgsqlDbContext",
    "../../Modules/Articles/Infrastructure/Conduit.Articles.Infrastructure.csproj");

#pragma warning disable ASPIRECERTIFICATES001
var viteApp = builder.AddViteApp("ui", "../../../frontend")
    .WithHttpsDeveloperCertificate()
    .WithReference(api);

var gateway = builder.AddYarp("gateway")
    .WithHttpsDeveloperCertificate()
    .WithConfiguration(yarp =>
    {
        yarp.AddRoute($"{apiPathPrefix}/{{**catch-all}}", api)
            .WithTransformPathRemovePrefix(apiPathPrefix)
            .WithTransformXForwarded()
            .WithTransformRequestHeader("X-Forwarded-Prefix", apiPathPrefix, append: false);
        if (builder.ExecutionContext.IsRunMode)
        {
            var viteAppCluster = yarp.AddCluster(viteApp);
            yarp.AddRoute("/{**catch-all}", viteAppCluster);
        }
    })
    .PublishWithStaticFiles(viteApp);
#pragma warning restore ASPIRECERTIFICATES001

builder.Build().Run();

// Applies the module's migrations before the API starts: locally with dotnet ef, published with a
// migration bundle in its own container.
void AddModuleMigrations(string name, string dbContextTypeName, string projectPath)
{
    // The default image has .NET 10. The bundles need .NET 11 and ASP.NET Core.
    const string bundleBaseImage = "mcr.microsoft.com/dotnet/aspnet:11.0";

    var migrations = api.AddEFMigrations(name, dbContextTypeName)
        .WithMigrationsProject(projectPath)
        .WaitFor(conduitDb)
        .RunDatabaseUpdateOnStart()
        .PublishAsMigrationBundle(publishContainer: true, baseImage: bundleBaseImage)
        .PublishAsDockerComposeService((_, service) =>
        {
            service.Restart = "no";
            service.DependsOn[postgres.Resource.Name].Condition = "service_healthy";
        });

    api.WaitForCompletion(migrations);
}
