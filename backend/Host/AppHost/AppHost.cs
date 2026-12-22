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
        // Locally Aspire creates the database and waits until it is ready. Docker Compose has to be
        // told, or the migrations race against the server's startup and each other.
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

var api = builder.AddDotnetProject("api", "../WebApi/Conduit.Host.WebApi.csproj")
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

// Locally Aspire applies the migrations itself. Publishing turns them into an EF Core migration
// bundle in a container of its own. Either way the API only starts once they have succeeded.
void AddModuleMigrations(string name, string dbContextTypeName, string projectPath)
{
    // The integration would pick the .NET 10 runtime image. The bundles need .NET 11 and, because the
    // API is their startup project, ASP.NET Core.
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
