namespace apphost.cs.src;

internal sealed partial class LabDependencies
{
    public IResourceBuilder<ContainerResource> InfisicalDb => Once(() => Postgres("infisical-db", "16-alpine", "infisical", "infisical", "INFISICAL_DB_PASSWORD",
        Settings.Secrets.DataPath("INFISICAL_DB_DATA", "../services-data/system/infisical/postgres")));

    public IResourceBuilder<ContainerResource> InfisicalRedis => Once(() => Redis("infisical-redis"));

    public IResourceBuilder<ContainerResource> DocumensoDb => Once(() => Postgres("documenso-db", "16-alpine", "documenso", "documenso", "DOCUMENSO_DB_PASSWORD",
        Settings.Secrets.DataPath("DOCUMENSO_DB_DATA", "../services-data/system/documenso-db")));

    public IResourceBuilder<ContainerResource> DocumensoRedis => Once(() => Redis("documenso-redis"));
}
