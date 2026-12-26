using apphost.cs.src;
using static EnvironmentSettings;

internal static class DevelopmentServices
{
    public static void AddDevelopmentServices(this IDistributedApplicationBuilder builder, LabDependencies dependencies, EnvironmentSettings settings)
    {
        var appsDataPath = Path.Combine(settings.Shared.DataRoot, "system", "apps");
        _ = builder.AddDockerfile("app-deployer", builder.RepoPath("src/containers/app-deployer"))
            .WithContainerName("app-deployer")
            .WithDefaultMode(LabMode.Auto)
            .WithEnvironment("APP_DATA_ROOT", appsDataPath)
            .WithEnvironment("LAB_DOMAIN", settings.Shared.DuckDnsDomain)
            .WithEnvironment("NTFY_URL", "http://notifications:80/lab-deploys")
            .WithBindMount(appsDataPath, "/apps")
            .WithDockerSocket(isReadOnly: false);

        _ = builder.AddContainer("it-tools", "corentinth/it-tools", "latest")
            .WithContainerName("toolbox")
            .WithDefaultMode(LabMode.Auto)
            .WithLabPort(80, "it-tools")
            .WithHomepage("Development", "Toolbox", "mdi-tools", "Developer utilities", href: $"https://tools.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("atuin", "ghcr.io/atuinsh/atuin", "latest")
            .WithContainerName("shell-history")
            .WithDefaultMode(LabMode.Off)
            .WithArgs("start")
            .WithEnvironment("ATUIN_HOST", "0.0.0.0")
            .WithEnvironment("ATUIN_OPEN_REGISTRATION", "true")
            .WithEnvironment("ATUIN_DB_URI", ReferenceExpression.Create($"postgres://atuin:{settings.Secret("ATUIN_DB_PASSWORD")}@atuin-db:5432/atuin"))
            .WithBindMount(settings.Development.DataPath("ATUIN_CONFIG", "../services-data/system/atuin/config"), "/config")
            .WithLabPort(8888, "atuin")
            .WaitFor(dependencies.AtuinDb)
            .WithHomepage("Infrastructure", "Shell history", "mdi-console-line", "Shell history sync", $"https://shell-history.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("zerobyte", "ghcr.io/nicotsx/zerobyte", "v0.46")
            .WithContainerName("backup")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("TZ", settings.Shared.TimeZone)
            .WithEnvironment("BASE_URL", $"https://backup.{settings.Shared.DuckDnsDomain}")
            .WithEnvironment("APP_SECRET", settings.Secret("ZEROBYTE_APP_SECRET", SecretKind.Hex32))
            .WithBindMount(settings.SmartHome.DataPath("ZEROBYTE_DATA", "../services-data/system/zerobyte"), "/var/lib/zerobyte")
            .WithBindMount(settings.Shared.DataRoot, "/mydata/services-data", isReadOnly: true)
            .WithRepoMount(".env", "/mydata/flat-lab.env", isReadOnly: true)
            .WithBindMount(settings.SmartHome.DataPath("ZEROBYTE_REPOSITORIES", "../backups"), "/repositories")
            .WithLabPort(4096, "zerobyte")
            .WithHomepage("Infrastructure", "Backups", "mdi-backup-restore", "Backups of services-data", $"https://backup.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("onedev", "1dev/server", "latest")
            .WithContainerName("projects")
            .WithDefaultMode(LabMode.Auto)
            .WithBindMount(settings.Development.DataPath("ONEDEV_DATA", "../services-data/system/onedev"), "/opt/onedev")
            .WithDockerSocket(isReadOnly: false)
            .WithLabPort(6610, "onedev-http")
            .WithLabPort(6611, "onedev-agent")
            .WithHomepage("Development", "Projects", "mdi-git", "Git, issues and CI", href: $"https://projects.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("container-hub", "ghcr.io/eznix86/docker-registry-ui", "latest")
            .WithContainerName("registry")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("REGISTRY_URL", settings.Development.Value("REGISTRY_URL"))
            .WithEnvironment("REGISTRY_AUTH", settings.Development.Value("REGISTRY_AUTH"))
            .WithLabPort(3000, "container-hub")
            .WithHomepage("Development", "Registry UI", "mdi-docker", "Container Hub", $"https://registry.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("opengist", "ghcr.io/thomiceli/opengist", "latest")
            .WithContainerName("snippets")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("OG_LISTEN_HOST", "0.0.0.0")
            .WithEnvironment("OG_LISTEN_PORT", "6157")
            .WithEnvironment("OG_REPOSITORY_PATH", "/app/repositories")
            .WithEnvironment("OG_SECRET_KEY", settings.Secret("OPENGIST_SECRET"))
            .WithBindMount(settings.Development.DataPath("OPENGIST_DATA", "../services-data/system/opengist"), "/opengist")
            .WithBindMount(settings.Development.DataPath("OPENGIST_REPOS", "../services-data/system/opengist-repos"), "/app/repositories")
            .WithLabPort(6157, "opengist")
            .WithHomepage("Development", "Snippets", "mdi-source-repository", "Code snippets", href: $"https://snippets.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddDockerfile("jupyter", builder.RepoPath("src/containers/jupyter"))
            .WithContainerName("notebooks")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("JUPYTER_TOKEN", settings.Secret("JUPYTER_TOKEN", SecretKind.Hex32))
            .WithEnvironment("NB_UID", settings.Shared.Uid)
            .WithEnvironment("NB_GID", settings.Shared.Gid)
            .WithEnvironment("CHOWN_HOME", "yes")
            .WithEnvironment("CHOWN_EXTRA", "/home/jovyan/work")
            .WithEnvironment("TZ", settings.Shared.TimeZone)
            .WithBindMount(settings.Knowledge.DataPath("JUPYTER_HOME", "../services-data/system/jupyter"), "/home/jovyan")
            .WithBindMount(settings.Knowledge.DataPath("JUPYTER_NOTEBOOKS", "../services-data/public/notebooks"), "/home/jovyan/work")
            .WithBindMount(settings.Shared.DataRoot + "/public", "/home/jovyan/public", isReadOnly: true)
            .WithLab(lab => lab.User = "root")
            .WithLabPort(8888, "jupyter")
            .WithHomepage("Development", "JupyterLab", "si-jupyter", "Notebooks: Python, C#, F#, Lua, LaTeX", $"https://notebooks.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("convertx", "ghcr.io/c4illin/convertx", "latest")
            .WithContainerName("converter")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("JWT_SECRET", settings.Secret("CONVERTX_JWT_SECRET"))
            .WithBindMount(settings.Development.DataPath("CONVERTX_DATA", "../services-data/system/convertx"), "/app/data")
            .WithLabPort(3000, "convertx")
            .WithHomepage("Development", "Converter", "mdi-file-convert", "Convert files between formats", href: $"https://convert.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("netronome", "ghcr.io/autobrr/netronome", "latest")
            .WithContainerName("netcheck")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("NETRONOME__HOST", "0.0.0.0")
            .WithBindMount(settings.SmartHome.DataPath("NETRONOME_DATA", "../services-data/system/netronome"), "/data")
            .WithLab(lab => lab.User = $"{settings.Shared.Uid}:{settings.Shared.Gid}")
            .WithLabPort(7575, "netronome")
            .WithHomepage("Infrastructure", "Network health", "mdi-speedometer-medium", "Speed tests and network health", $"https://netcheck.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("code-server", "linuxserver/code-server", "latest")
            .WithContainerName("ide")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("PUID", settings.Shared.Uid)
            .WithEnvironment("PGID", settings.Shared.Gid)
            .WithEnvironment("TZ", settings.Shared.TimeZone)
            .WithEnvironment("PASSWORD", settings.Secret("CODESERVER_PASSWORD"))
            .WithEnvironment("SUDO_PASSWORD", settings.Secret("CODESERVER_PASSWORD"))
            .WithBindMount(settings.Development.DataPath("CODESERVER_DATA", "../services-data/system/code-server/config"), "/config")
            .WithBindMount(settings.Development.DataPath("CODESERVER_PROJECTS", "../services-data/public"), "/projects")
            .WithLabPort(8443, "code-server")
            .WithHomepage("Development", "IDE", "mdi-microsoft-visual-studio-code", "VS Code in the browser", href: $"https://code.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("obscura", "h4ckf0r0day/obscura", "latest")
            .WithContainerName("stealth-browser")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("OBSCURA_CDP_TOKEN", settings.Secret("OBSCURA_CDP_TOKEN", SecretKind.Hex32))
            .WithLabPort(9222, "obscura")
            .WithHomepage("Development", "Obscura", "mdi-incognito", "Stealth headless browser (CDP)", $"https://stealth-browser.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("web-check", "lissy93/web-check", "latest")
            .WithContainerName("webcheck")
            .WithDefaultMode(LabMode.Off)
            .WithLabPort(3000, "web-check")
            .WithHomepage("Development", "Web Check", "mdi-shield-search", "Inspect any website", href: $"https://webcheck.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("usertour", "usertour/usertour", "latest")
            .WithContainerName("onboarding")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("DATABASE_URL", ReferenceExpression.Create($"postgresql://postgres:{settings.Secret("USERTOUR_DB_PASSWORD")}@usertour-db:5432/usertour?schema=usertour"))
            .WithEnvironment("DATABASE_DIRECT_URL", ReferenceExpression.Create($"postgresql://postgres:{settings.Secret("USERTOUR_DB_PASSWORD")}@usertour-db:5432/usertour?schema=usertour"))
            .WithEnvironment("Redis_HOST", "usertour-redis")
            .WithEnvironment("Redis_PORT", "6379")
            .WithEnvironment("JWT_SECRET", settings.Secret("USERTOUR_JWT_SECRET"))
            .WithEnvironment("NODE_ENV", "production")
            .WithEnvironment("EMAIL_AUTH_ENABLED", "true")
            .WithEnvironment("LOGIN_REDIRECT_URL", "/env/1/flows")
            .WithEnvironment("USERTOUR_COOKIE_DOMAIN", settings.Shared.DuckDnsDomain)
            .WithLabPort(80, "usertour")
            .WaitFor(dependencies.UsertourDb)
            .WaitFor(dependencies.UsertourRedis)
            .WithHomepage("Development", "Usertour", "mdi-cursor-default-click-outline", "Onboarding flows", $"https://onboarding.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("whois", "jinzeyang/whois", "latest")
            .WithContainerName("whois")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("WHOIS_PORT", "8043")
            .WithEnvironment("WHOIS_RATE_LIMIT", "100")
            .WithEnvironment("WHOIS_LOG_LEVEL", "info")
            .WithEnvironment("WHOIS_CACHE_EXPIRATION", "3600")
            .WithEnvironment("WHOIS_NEGATIVE_CACHE_EXPIRATION", "60")
            .WithEnvironment("WHOIS_REQUIRE_REDIS", "false")
            .WithEnvironment("WHOIS_MEMORY_MAX_SIZE", "10000")
            .WithEnvironment("WHOIS_MEMORY_CLEAN_INTERVAL", "300")
            .WithEnvironment("WHOIS_AUTH_KEYS", settings.Secret("WHOIS_API_KEY"))
            .WithLabPort(8043, "whois")
            .WithHomepage("Development", "Whois", "mdi-account-search", "WHOIS lookup", $"https://whois.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("super-productivity", "ghcr.io/super-productivity/supersync", "latest")
            .WithContainerName("tasks")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("NODE_ENV", "production")
            .WithEnvironment("PORT", "1900")
            .WithEnvironment("DATA_DIR", "/data")
            .WithEnvironment("RUN_MIGRATIONS_ON_STARTUP", "true")
            .WithEnvironment("JWT_SECRET", settings.Secret("SUPERPRODUCTIVITY_SYNC_SECRET"))
            .WithEnvironment("LOG_LEVEL", "info")
            .WithEnvironment("CORS_ENABLED", "true")
            .WithEnvironment("CORS_ORIGINS", $"https://tasks.{settings.Shared.DuckDnsDomain}")
            .WithEnvironment("WEBAUTHN_RP_NAME", "Super Productivity")
            .WithBindMount(settings.Development.DataPath("SUPERPRODUCTIVITY_DATA", "../services-data/system/super-productivity"), "/data")
            .WithLabPort(1900, "super-productivity")
            .WithHomepage("Development", "Super Productivity", "mdi-checkbox-marked-circle-outline", "Task tracker", $"https://tasks.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("kimai", "kimai/kimai2", "latest")
            .WithContainerName("invoicing")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("APP_ENV", "prod")
            .WithEnvironment("TRUSTED_PROXIES", "127.0.0.1,REMOTE_ADDR")
            .WithEnvironment("DATABASE_URL", "sqlite:///%kernel.project_dir%/var/data/kimai.sqlite")
            .WithBindMount(settings.Development.DataPath("KIMAI_DATA", "../services-data/system/kimai"), "/opt/kimai/var")
            .WithLabPort(80, "kimai")
            .WithHomepage("Development", "Kimai", "mdi-clock-outline", "Invoicing", $"https://invoicing.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("stirling-pdf", "stirlingtools/stirling-pdf", "latest")
            .WithContainerName("pdf")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("LANGS", "en_US")
            .WithEnvironment("SYSTEM_DEFAULTLOCALE", "en-US")
            .WithEnvironment("UI_APPNAME", "Lab PDF Editor")
            .WithEnvironment("UI_HOMEDESCRIPTION", "")
            .WithEnvironment("SECURITY_ENABLELOGIN", settings.Development.Value("STIRLING_SECURITY_ENABLELOGIN", "false"))
            .WithEnvironment("SECURITY_INITIALLOGIN_USERNAME", settings.Development.Value("STIRLING_USER"))
            .WithEnvironment("SECURITY_INITIALLOGIN_PASSWORD", settings.Secret("STIRLING_PASSWORD"))
            .WithBindMount(settings.Development.DataPath("STIRLING_TESSDATA", "../services-data/system/stirling-pdf/tessdata"), "/usr/share/tessdata")
            .WithBindMount(settings.Development.DataPath("STIRLING_CONFIGS", "../services-data/system/stirling-pdf/configs"), "/configs")
            .WithBindMount(settings.Development.DataPath("STIRLING_CUSTOM", "../services-data/system/stirling-pdf/customFiles"), "/customFiles")
            .WithBindMount(settings.Development.DataPath("STIRLING_LOGS", "../services-data/system/stirling-pdf/logs"), "/logs")
            .WithLabPort(8080, "stirling-pdf")
            .WithHomepage("Development", "PDF", "mdi-file-pdf-box", "Edit, merge and convert PDFs", href: $"https://pdf.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("termix", "ghcr.io/termix-ssh/termix", "latest")
            .WithContainerName("terminal")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("PORT", "8080")
            .WithEnvironment("GUACD_HOST", "guacd")
            .WithEnvironment("GUACD_TUNNEL_HOST", "terminal")
            .WithEnvironment("GUACD_RECORDING_PATH", "/termix-data/session_recordings/guacamole")
            .WithEnvironment("GUACD_DRIVE_PATH", "/termix-data/rdp-drive")
            .WithBindMount(dependencies.TermixDataPath, "/app/data")
            .WithBindMount(dependencies.TermixDataPath, "/termix-data")
            .WithLabPort(8080, "termix")
            .WaitFor(dependencies.Guacd)
            .WithHomepage("Development", "SSH terminal", "mdi-console", "SSH and RDP in the browser", $"https://terminal.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("webssh", "ghcr.io/bifrost0x/webssh", "latest")
            .WithContainerName("ssh")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("DEPLOYMENT_PROFILE", "homelab")
            .WithEnvironment("CORS_ORIGINS", $"https://ssh.{settings.Shared.DuckDnsDomain}")
            .WithEnvironment("TRUSTED_PROXIES", "1")
            .WithEnvironment("SESSION_COOKIE_SECURE", "true")
            .WithEnvironment("BACKUP_TEMP_DIR", "/app/recovery")
            .WithEnvironment("BACKUP_RECOVERY_DURABLE", "true")
            .WithBindMount(settings.Development.DataPath("WEBSSH_DATA", "../services-data/system/webssh/data"), "/app/data")
            .WithBindMount(settings.Development.DataPath("WEBSSH_RECOVERY", "../services-data/system/webssh/recovery"), "/app/recovery")
            .WithLabPort(5000, "webssh")
            .WithHomepage("Development", "Web SSH", "mdi-console-network", "SSH and SFTP workspace", $"https://ssh.{settings.Shared.DuckDnsDomain}");

    }
}
