using apphost.cs.src;
using static EnvironmentSettings;

/// <summary>Homepage group "Messaging" - host ports 17xxx; IRC/XMPP/Matrix-federation/TURN keep their standard ports (docs/ports.md).</summary>
internal static class ChatServices
{
    public static void AddChatServices(this IDistributedApplicationBuilder builder, LabDependencies dependencies, EnvironmentSettings settings)
    {
        _ = builder.AddContainer("open-webui", "ghcr.io/open-webui/open-webui", "main")
            .WithContainerName("llm")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("TZ", settings.Shared.TimeZone)
            .WithEnvironment("ENABLE_SIGNUP", "True")
            .WithEnvironment("OLLAMA_BASE_URL", "http://ollama:11434")
            .WithBindMount(settings.Chat.DataPath("OPEN_WEBUI_DATA", "../services-data/system/open-webui"), "/app/backend/data")
            .WithEndpoint(10007, 8080, name: "open-webui")
            .WaitFor(dependencies.Ollama)
            .WithHomepage("Development", "LLM", "mdi-robot", "Chat with local AI models", href: $"https://llm.{settings.Shared.DuckDnsDomain}");

        var hermesDataPath = settings.Chat.DataPath("HERMES_DATA_PATH", "../services-data/system/hermes");
        var hermesWorkspacePath = settings.Chat.DataPath("HERMES_WORKSPACE_PATH", "../services-data/public/agents_workspace");
        var hermesPublicPath = settings.Chat.DataPath("HERMES_PUBLIC_PATH", "../services-data/public");

        //   First start:
        //   docker run -it --rm \
        //   -v ../services-data/system/hermes:/opt/data \
        //   nousresearch/hermes-agent setup
        _ = builder.AddContainer("hermes", "nousresearch/hermes-agent", "latest")
            .WithContainerName("agent")
            .WithDefaultMode(LabMode.Off)
            .WithArgs("gateway", "run")
            .WithEnvironment("HERMES_DASHBOARD", "1")
            .WithEnvironment("HERMES_DASHBOARD_HOST", "0.0.0.0")
            .WithEnvironment("HERMES_DASHBOARD_PUBLIC_URL", $"https://agent.{settings.Shared.DuckDnsDomain}")
            .WithEnvironment("HERMES_DASHBOARD_BASIC_AUTH_USERNAME", settings.Chat.Value("HERMES_DASHBOARD_BASIC_AUTH_USERNAME"))
            .WithEnvironment("HERMES_DASHBOARD_BASIC_AUTH_PASSWORD", settings.Chat.Value("HERMES_DASHBOARD_BASIC_AUTH_PASSWORD"))
            .WithEnvironment("HERMES_DASHBOARD_BASIC_AUTH_SECRET", settings.Chat.Value("HERMES_DASHBOARD_BASIC_AUTH_SECRET"))
            .WithEnvironment("HERMES_HOME_MODE", "0700")
            .WithEnvironment("HERMES_UID", settings.Shared.Uid)
            .WithEnvironment("HERMES_GID", settings.Chat.Value("DOCKER_GID", settings.Shared.Gid))
            .WithEnvironment("HOMEPAGE_MCP_TOKEN", settings.Secret("HOMEPAGE_MCP_TOKEN"))
            .WithDockerSocket()
            .WithGroupAdd(settings.Chat.Value("DOCKER_GID", "124"))
            .WithEnvironment("TERMINAL_DOCKER_RUN_AS_HOST_USER", "true")
            .WithEnvironment("TERMINAL_DOCKER_VOLUMES", System.Text.Json.JsonSerializer.Serialize(new[]
            {
                $"{hermesWorkspacePath}:/workspace",
                $"{hermesPublicPath}:/public:ro",
            }))
            .WithBindMount(hermesDataPath, "/opt/data")
            .WithBindMount(hermesWorkspacePath, "/workspace")
            .WithBindMount(hermesPublicPath, "/public", isReadOnly: true)
            .WithHomepage("Messaging", "Agent", "mdi-robot", "AI agent with tools", $"https://agent.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("pingvin-share", "smp46/pingvin-share-x", "latest")
            .WithContainerName("sharing")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("TZ", settings.Shared.TimeZone)
            .WithEnvironment("TRUST_PROXY", "true")
            .WithBindMount(Path.Combine(settings.Chat.DataPath("PINGVIN_DATA", "../services-data/system/pingvin-share"), "data"), "/opt/app/backend/data")
            .WithBindMount(Path.Combine(settings.Chat.DataPath("PINGVIN_DATA", "../services-data/system/pingvin-share"), "images"), "/opt/app/frontend/public/img")
            .WithLabPort(3000, "pingvin-share")
            .WithHomepage("Messaging", "Sharing", "mdi-share-variant", "Send large files by link", href: $"https://sharing.{settings.Shared.DuckDnsDomain}");

        // XMPP
        _ = builder.AddDockerfile("conversejs", builder.RepoPath("src/containers/xmpp-web"), "Dockerfile")
            .WithContainerName("xmpp")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("XMPP_DOMAIN", settings.Shared.DuckDnsDomain)
            .WithEnvironment("XMPP_WS_URL", settings.Chat.Value("XMPP_WS_URL", $"wss://xmpp.{settings.Shared.DuckDnsDomain}/ws"))
            .WithEnvironment("XMPP_BOSH_URL", settings.Chat.Value("XMPP_BOSH_URL", $"https://xmpp.{settings.Shared.DuckDnsDomain}/bosh"))
            .WithLabPort(80, "conversejs")
            .WithHomepage("Messaging", "XMPP", "mdi-chat", href: $"https://xmpp.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("xmpp-ejabberd", "ghcr.io/processone/ejabberd", "latest")
            .WithContainerName("xmpp-server")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("EJABBERD_MACRO_HOST", settings.Shared.DuckDnsDomain)
            .WithEnvironment("EJABBERD_MACRO_ADMIN", $"admin@{settings.Shared.DuckDnsDomain}")
            .WithEnvironment("REGISTER_ADMIN_PASSWORD", settings.Secret("EJABBERD_ADMIN_PASSWORD"))
            .WithEnvironment("XMPP_DOMAIN", settings.Shared.DuckDnsDomain)
            .WithBindMount(settings.Chat.DataPath("EJABBERD_DATA", "../services-data/system/ejabberd"), "/opt/ejabberd/database")
            .WithConfigFile("configs/ejabberd/ejabberd.yml", "/opt/ejabberd/conf/ejabberd.yml", settings.Chat.DataPath("EJABBERD_CONFIG", "../services-data/system/ejabberd/conf/ejabberd.yml"))
            .WithEndpoint(5222, 5222, name: "xmpp-client")
            .WithEndpoint(5223, 5223, name: "xmpp-client-tls")
            .WithEndpoint(5269, 5269, name: "xmpp-s2s")
            .WithLabPort(5280, "xmpp-http")
            .WithLab(lab => lab.Hostname = $"xmpp.{settings.Shared.DuckDnsDomain}")
            .WithHomepage("Messaging", "XMPP", "mdi-server-network", "SERVER", $"https://xmpp.{settings.Shared.DuckDnsDomain}");

        var snikketDataPath = settings.Chat.DataPath("SNIKKET_DATA_PATH", "../services-data/system/snikket");
        var snikketAcmePath = Path.Combine(snikketDataPath, "acme-challenge");
        IResourceBuilder<ContainerResource> Snikket(string name, string image)
        {
            return builder.AddContainer(name, image, "stable")
                .WithContainerName(name)
                .WithDefaultMode(LabMode.Off)
                .WithHostNetwork()
                .WithSnikketSettings(settings)
                .WithBindMount(snikketDataPath, "/snikket");
        }

        _ = Snikket("snikket-server", "snikket/snikket-server");
        _ = Snikket("snikket-proxy", "snikket/snikket-web-proxy")
            .WithBindMount(snikketAcmePath, "/var/www/html/.well-known/acme-challenge");
        _ = Snikket("snikket-certs", "snikket/snikket-cert-manager")
            .WithBindMount(snikketAcmePath, "/var/www/.well-known/acme-challenge");

        _ = builder.AddContainer("snikket-portal", "snikket/snikket-web-portal", "stable")
            .WithContainerName("chat")
            .WithDefaultMode(LabMode.Manual)
            .WithSnikketSettings(settings)
            .WithHomepage("Messaging", "Portal", "mdi-chat", "XMPP chat accounts", href: $"https://chat.{settings.Shared.DuckDnsDomain}");

        // IRC
        var ergochat = builder.AddContainer("ergochat", "ghcr.io/ergochat/ergo", "latest")
            .WithContainerName("irc-server")
            .WithDefaultMode(LabMode.Manual)
            .WithBindMount(settings.Chat.DataPath("ERGO_DATA", "../services-data/system/ergo"), "/ircd")
            .WithEndpoint(6667, 6667, name: "irc")
            .WithLabPort(8080, "irc-web")
            .WithHomepage("Messaging", "IRC", "mdi-server-network", "SERVER", $"https://irc.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("thelounge", "ghcr.io/thelounge/thelounge", "latest")
            .WithContainerName("irc")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("HOST", "0.0.0.0")
            .WithEnvironment("PORT", "9000")
            .WithBindMount(settings.Chat.DataPath("THELOUNGE_DATA", "../services-data/system/thelounge"), "/var/opt/thelounge")
            .WithConfigFile("configs/thelounge/config.js", "/var/opt/thelounge/config.js", Path.Combine(settings.Chat.DataPath("THELOUNGE_DATA", "../services-data/system/thelounge"), "config.js"))
            .WithLabPort(9000, "thelounge")
            .WaitFor(ergochat)
            .WithHomepage("Messaging", "IRC", "mdi-chat", "IRC in the browser", href: $"https://irc.{settings.Shared.DuckDnsDomain}");

        // EMAIL
        _ = builder.AddContainer("stalwart", "stalwartlabs/stalwart", "v1")
            .WithContainerName("mail")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("STALWART_RECOVERY_ADMIN", ReferenceExpression.Create($"admin:{settings.Secret("STALWART_ADMIN_PASSWORD")}"))
            .WithBindMount(settings.Chat.DataPath("STALWART_DATA", "../services-data/system/stalwart/data"), "/var/lib/stalwart")
            .WithBindMount(settings.Chat.DataPath("STALWART_CONFIG", "../services-data/system/stalwart/config"), "/etc/stalwart")
            .WithEndpoint(25, 25, name: "smtp")
            .WithEndpoint(465, 465, name: "smtps")
            .WithEndpoint(993, 993, name: "imaps")
            .WithLabPort(8080, "stalwart-web")
            .WithHomepage("Messaging", "Mail", "mdi-email", "Stalwart mail server", $"https://mail.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("email-signature", "ghcr.io/clarkemedia/email-signature-generator", "latest")
            .WithContainerName("letterhead")
            .WithDefaultMode(LabMode.Off)
            .WithLabPort(80, "email-signature")
            .WithHomepage("Messaging", "Email signature", "mdi-email-edit", "Email signature generator", $"https://letterhead.{settings.Shared.DuckDnsDomain}");
    }

    public static IResourceBuilder<ContainerResource> WithSnikketSettings(this IResourceBuilder<ContainerResource> resource, EnvironmentSettings settings)
    {
        return resource.WithEnvironment("SNIKKET_DOMAIN", settings.Chat.Value("SNIKKET_DOMAIN", $"chat.{settings.Shared.DuckDnsDomain}"))
            .WithEnvironment("SNIKKET_ADMIN_EMAIL", settings.Chat.Value("SNIKKET_ADMIN_EMAIL", $"admin@{settings.Shared.DuckDnsDomain}"));
    }

}
