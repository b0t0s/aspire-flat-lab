namespace apphost.cs.src;

internal sealed partial class LabDependencies
{
    public IResourceBuilder<ContainerResource> AtuinDb => Once(() => Postgres("atuin-db", "16-alpine", "atuin", "atuin", "ATUIN_DB_PASSWORD",
        Settings.Development.DataPath("ATUIN_DB_DATA", "../services-data/system/atuin/postgres")));

    public string TermixDataPath => Settings.SmartHome.DataPath("TERMIX_DATA", "../services-data/system/termix");

    public IResourceBuilder<ContainerResource> Guacd => Once(() => Builder.AddContainer("guacd", "guacamole/guacd", "1.6.0")
        .WithContainerName("guacd")
        .WithDefaultMode(LabMode.Auto)
        .WithBindMount(TermixDataPath, "/termix-data"));

    public IResourceBuilder<ContainerResource> UsertourDb => Once(() => Postgres("usertour-db", "16-alpine", "usertour", "postgres", "USERTOUR_DB_PASSWORD",
        Settings.Development.DataPath("USERTOUR_DB_DATA", "../services-data/system/usertour/postgres")));

    public IResourceBuilder<ContainerResource> UsertourRedis => Once(() => Redis("usertour-redis", Settings.Development.DataPath("USERTOUR_REDIS_DATA", "../services-data/system/usertour/redis")));

    public IResourceBuilder<ContainerResource> CalagopusRedis => Once(() => Builder.AddContainer("calagopus-redis", "ghcr.io/calagopus/valkey", "latest")
        .WithContainerName("calagopus-redis")
        .WithArgs("--protected-mode", "no", "--save", "900", "1")
        .WithBindMount(Settings.Development.DataPath("CALAGOPUS_REDIS_DATA", "../services-data/system/calagopus-redis"), "/data"));

    public IResourceBuilder<ContainerResource> CalagopusDb => Once(() => Builder.AddContainer("calagopus-db", "ghcr.io/calagopus/pgautoupgrade", "18-alpine")
        .WithContainerName("calagopus-db")
        .WithEnvironment("TZ", Settings.Shared.TimeZone)
        .WithEnvironment("POSTGRES_USER", "panel")
        .WithEnvironment("POSTGRES_PASSWORD", Settings.Secret("CALAGOPUS_DB_PASSWORD"))
        .WithEnvironment("POSTGRES_DB", "panel")
        .WithEnvironment("PGDATA", "/data")
        .WithBindMount(Settings.Development.DataPath("CALAGOPUS_DB_DATA", "../services-data/system/calagopus-db"), "/data")
        .WithHealthcheck("pg_isready -U panel"));
}
