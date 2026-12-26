namespace apphost.cs.src;

internal sealed partial class LabDependencies
{
    public IResourceBuilder<ContainerResource> AudiomuseDb => Once(() => Postgres("audiomuse-db", "16-alpine", "audiomusedb", "audiomuse", "AUDIOMUSE_DB_PASSWORD",
        Settings.Media.DataPath("AUDIOMUSE_DB_DATA", "../services-data/system/audiomuse/postgres")));

    public IResourceBuilder<ContainerResource> AudiomuseWorker => Once(() => WithAudiomuse(Builder.AddContainer("audiomuse-worker", "ghcr.io/neptunehub/audiomuse-ai", "latest")
            .WithContainerName("audiomuse-worker"), "worker")
        .WaitFor(AudiomuseDb));

    public IResourceBuilder<ContainerResource> WithAudiomuse(IResourceBuilder<ContainerResource> container, string serviceType)
    {
        var data = Settings.Media.DataPath("AUDIOMUSE_DATA", "../services-data/system/audiomuse");
        return container
            .WithEnvironment("SERVICE_TYPE", serviceType)
            .WithEnvironment("TZ", Settings.Shared.TimeZone)
            .WithEnvironment("POSTGRES_HOST", "audiomuse-db")
            .WithEnvironment("POSTGRES_PORT", "5432")
            .WithEnvironment("POSTGRES_DB", "audiomusedb")
            .WithEnvironment("POSTGRES_USER", "audiomuse")
            .WithEnvironment("POSTGRES_PASSWORD", Settings.Secret("AUDIOMUSE_DB_PASSWORD"))
            .WithEnvironment("TEMP_DIR", "/app/temp_audio")
            .WithBindMount(Path.Combine(data, serviceType, "temp_audio"), "/app/temp_audio")
            .WithBindMount(Path.Combine(data, serviceType, "plugins"), "/app/plugin/installed");
    }

    // Solves Cloudflare challenges for Prowlarr only, so it starts and stops with Prowlarr.
    public IResourceBuilder<ContainerResource> Flaresolverr => Once(() => Add("flaresolverr", "ghcr.io/flaresolverr/flaresolverr", "latest")
        .WithEnvironment("LOG_LEVEL", "warning")
        .WithLabPort(8191, "flaresolverr")
        .WithLab(lab => lab.PortGroup = "Media"));
}
