namespace apphost.cs.src;

internal sealed partial class LabDependencies
{
    public IResourceBuilder<ContainerResource> Ollama => Once(() => Add("ollama", "ollama/ollama", "latest")
        .WithEnvironment("OLLAMA_ORIGINS", "*")
        .WithEnvironment("OLLAMA_HOST", "0.0.0.0")
        .WithEnvironment("OLLAMA_KEEP_ALIVE", "5m")
        .WithEnvironment("OLLAMA_API_KEY", Settings.Chat.Value("OLLAMA_API_KEY"))
        .WithBindMount(Settings.Chat.DataPath("OLLAMA_DATA", "../services-data/system/ollama"), "/root/.ollama")
        .WithPublishedPort(11434, 11434));
}
