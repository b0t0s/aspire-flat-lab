using apphost.cs.src;
using static EnvironmentSettings;

/// <summary>Homepage group "Knowledge" - host ports 12xxx (docs/ports.md).</summary>
internal static class KnowledgeServices
{
    public static void AddKnowledgeServices(this IDistributedApplicationBuilder builder, LabDependencies dependencies, EnvironmentSettings settings)
    {
        _ = builder.AddContainer("trilium", "triliumnext/trilium", "latest")
            .WithContainerName("outliner")
            .WithDefaultMode(LabMode.Auto)
            .WithEnvironment("TZ", settings.Shared.TimeZone)
            .WithEnvironment("USER_UID", settings.Shared.Uid)
            .WithEnvironment("USER_GID", settings.Shared.Gid)
            .WithBindMount(settings.Knowledge.DataPath("TRILIUM_DATA", "../services-data/system/trilium"), "/home/node/trilium-data")
            .WithLabPort(8080, "trilium")
            .WithHomepage("Knowledge", "Trilium", "mdi-file-tree", "Hierarchical notes", $"https://outliner.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("faved", "denho/faved", "latest")
            .WithContainerName("bookmarks")
            .WithDefaultMode(LabMode.Auto)
            .WithEnvironment("DATA_DIR", "/data")
            .WithEnvironment("SECRET_KEY", settings.Secret("FAVED_SECRET"))
            .WithBindMount(settings.Knowledge.DataPath("FAVED_DATA", "../services-data/system/faved"), "/var/www/html/storage/")
            .WithLabPort(80, "faved")
            .WithHomepage("Knowledge", "Bookmarks", "si-pocket", "Bookmarks", href: $"https://bookmarks.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("memos", "neosmemo/memos", "stable")
            .WithContainerName("favourites")
            .WithDefaultMode(LabMode.Auto)
            .WithBindMount(settings.Knowledge.DataPath("MEMOS_DATA", "../services-data/system/memos"), "/var/opt/memos")
            .WithLabPort(5230, "memos")
            .WithHomepage("Knowledge", "Favourites", "mdi-note-multiple", "Microblog", $"https://favourites.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("ghost", "ghost", "6-alpine")
            .WithContainerName("blog")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("database__client", "mysql")
            .WithEnvironment("database__connection__host", "ghost-db")
            .WithEnvironment("database__connection__user", "ghost")
            .WithEnvironment("database__connection__password", settings.Secret("GHOST_DB_PASS"))
            .WithEnvironment("database__connection__database", "ghost")
            .WithEnvironment("security__staffDeviceVerification", "false")
            .WithEnvironment("url", $"https://blog.{settings.Shared.DuckDnsDomain}")
            .WithBindMount(settings.Knowledge.DataPath("GHOST_DATA", "../services-data/system/ghost"), "/var/lib/ghost/content")
            .WithLabPort(2368, "ghost")
            .WaitFor(dependencies.GhostDb)
            .WithHomepage("Knowledge", "Blog", "si-ghost", "Blog and posts", $"https://blog.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("vaultisse", "ghcr.io/albertamat/vaultisse", "latest")
            .WithContainerName("lending")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("DB_HOST", "vaultisse-db")
            .WithEnvironment("DB_PORT", "5432")
            .WithEnvironment("DB_NAME", "lending")
            .WithEnvironment("DB_USER", "lending")
            .WithEnvironment("DB_PASSWORD", settings.Secret("VAULTISSE_DB_PASSWORD"))
            .WithBindMount(settings.Knowledge.DataPath("VAULTISSE_LOGS", "../services-data/system/vaultisse/logs"), "/app/logs")
            .WithLabPort(3000, "vaultisse")
            .WaitFor(dependencies.VaultisseDb)
            .WithHomepage("Knowledge", "Book lending", "mdi-bookshelf", "Lend and track books", $"https://lending.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("kiwix", "ghcr.io/kiwix/kiwix-serve", "latest")
            .WithContainerName("library")
            .WithDefaultMode(LabMode.Manual)
            .WithArgs("*.zim")
            .WithBindMount(dependencies.KiwixDataPath, "/data")
            .WithLabPort(8080, "kiwix")
            .WaitForCompletion(dependencies.KiwixFetch)
            .WithDockerExecCommand("list-zims", "List ZIM files", "ls -lh /data/*.zim", "Library")
            .WithHomepage("Knowledge", "Kiwix", "mdi-library", "Offline Wikipedia, PhET simulations, Stack Exchange", $"https://library.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("calibre-web", "lscr.io/linuxserver/calibre-web", "latest")
            .WithContainerName("archive")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("PUID", settings.Shared.Uid)
            .WithEnvironment("PGID", settings.Shared.Gid)
            .WithEnvironment("TZ", settings.Shared.TimeZone)
            .WithBindMount(settings.Knowledge.DataPath("CALIBRE_DATA", "../services-data/system/calibre-web"), "/config")
            .WithBindMount(settings.Knowledge.DataPath("CALIBRE_LIBRARY", "../services-data/public/books"), "/books")
            .WithLabPort(8083, "calibre-web")
            .WithHomepage("Knowledge", "Archive", "mdi-book-open-page-variant", "Ebook library", href: $"https://archive.{settings.Shared.DuckDnsDomain}")
            .WithHomepageWidget("calibreweb", "http://archive:8083",
                username: HomepageVar("CALIBRE_WIDGET_USER"),
                password: HomepageVar("CALIBRE_WIDGET_PASSWORD"));

        _ = builder.AddContainer("archivebox", "archivebox/archivebox", "latest")
            .WithContainerName("history")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("ALLOWED_HOSTS", "*")
            .WithEnvironment("ADMIN_USERNAME", settings.Knowledge.Value("ARCHIVEBOX_ADMIN_USER"))
            .WithEnvironment("ADMIN_PASSWORD", settings.Secret("ARCHIVEBOX_ADMIN_PASS"))
            .WithBindMount(settings.Knowledge.DataPath("ARCHIVEBOX_DATA", "../services-data/system/archivebox"), "/data")
            .WithLabPort(8000, "archivebox")
            .WithHomepage("Knowledge", "History", "mdi-archive", "Saved copies of web pages", href: $"https://history.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("joplin", "joplin/server", "latest")
            .WithContainerName("joplin-sync")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("APP_BASE_URL", $"https://joplin-sync.{settings.Shared.DuckDnsDomain}")
            .WithEnvironment("APP_PORT", "22300")
            .WithEnvironment("DB_CLIENT", "pg")
            .WithEnvironment("POSTGRES_HOST", "joplin-db")
            .WithEnvironment("POSTGRES_PORT", "5432")
            .WithEnvironment("POSTGRES_DATABASE", "joplin-sync")
            .WithEnvironment("POSTGRES_USER", "joplin-sync")
            .WithEnvironment("POSTGRES_PASSWORD", settings.Secret("JOPLIN_DB_PASSWORD"))
            .WithLabPort(22300, "joplin")
            .WaitFor(dependencies.JoplinDb)
            .WithHomepage("Knowledge", "Joplin", "si-joplin", "Notes sync server", $"https://joplin-sync.{settings.Shared.DuckDnsDomain}");

        _ = builder.AddContainer("linkwarden", "ghcr.io/linkwarden/linkwarden", "latest")
            .WithContainerName("pocket")
            .WithDefaultMode(LabMode.Off)
            .WithEnvironment("DATABASE_URL", ReferenceExpression.Create($"postgresql://linkwarden:{settings.Secret("LINKWARDEN_DB_PASSWORD")}@linkwarden-db:5432/linkwarden"))
            .WithEnvironment("MEILI_HOST", "http://linkwarden-meilisearch:7700")
            .WithEnvironment("MEILI_URL", "http://linkwarden-meilisearch:7700")
            .WithEnvironment("MEILI_MASTER_KEY", settings.Secret("LINKWARDEN_MEILI_KEY"))
            .WithEnvironment("NEXTAUTH_SECRET", settings.Secret("LINKWARDEN_SECRET"))
            .WithEnvironment("NEXTAUTH_URL", $"https://pocket.{settings.Shared.DuckDnsDomain}")
            .WithEnvironment("STORAGE_FOLDER", "/data/data")
            .WithBindMount(Path.Combine(settings.Knowledge.DataPath("LINKWARDEN_DATA", "../services-data/system/linkwarden/data"), "data"), "/data/data")
            .WithLabPort(3000, "linkwarden")
            .WaitFor(dependencies.LinkwardenDb)
            .WaitFor(dependencies.LinkwardenMeilisearch)
            .WithHomepage("Knowledge", "Pocket", "mdi-link-variant", "Saved links and snapshots", href: $"https://pocket.{settings.Shared.DuckDnsDomain}")
            .WithHomepageWidget("linkwarden", "http://pocket:3000", key: HomepageVar("LINKWARDEN_WIDGET_KEY"));

        _ = builder.AddContainer("paperless-ngx", "ghcr.io/paperless-ngx/paperless-ngx", "latest")
            .WithContainerName("documents")
            .WithDefaultMode(LabMode.Manual)
            .WithEnvironment("PAPERLESS_REDIS", "redis://paperless-redis:6379")
            .WithEnvironment("PAPERLESS_DBENGINE", "postgresql")
            .WithEnvironment("PAPERLESS_DBHOST", "paperless-db")
            .WithEnvironment("PAPERLESS_DBNAME", "paperless")
            .WithEnvironment("PAPERLESS_DBUSER", "paperless")
            .WithEnvironment("PAPERLESS_DBPASS", settings.Secret("PAPERLESS_DB_PASSWORD"))
            .WithEnvironment("PAPERLESS_SECRET_KEY", settings.Secret("PAPERLESS_SECRET", SecretKind.LongPassword))
            .WithEnvironment("PAPERLESS_TIME_ZONE", settings.Shared.TimeZone)
            .WithEnvironment("PAPERLESS_WEBSERVER_WORKERS", "1")
            .WithEnvironment("PAPERLESS_TASK_WORKERS", "1")
            .WithEnvironment("PAPERLESS_THREADS_PER_WORKER", "1")
            .WithEnvironment("PAPERLESS_ACCOUNT_ALLOW_SIGNUPS", "true")
            .WithEnvironment("PAPERLESS_URL", $"https://documents.{settings.Shared.DuckDnsDomain}")
            .WithEnvironment("USERMAP_UID", settings.Shared.Uid)
            .WithEnvironment("USERMAP_GID", settings.Shared.Gid)
            .WithBindMount(settings.SmartHome.DataPath("PAPERLESS_DATA", "../services-data/system/paperless/data"), "/usr/src/paperless/data")
            .WithBindMount(settings.SmartHome.DataPath("PAPERLESS_MEDIA", "../services-data/system/paperless/media"), "/usr/src/paperless/media")
            .WithBindMount(settings.SmartHome.DataPath("PAPERLESS_EXPORT", "../services-data/system/paperless/export"), "/usr/src/paperless/export")
            .WithBindMount(settings.SmartHome.DataPath("PAPERLESS_CONSUME", "../services-data/system/paperless/consume"), "/usr/src/paperless/consume")
            .WithLabPort(8000, "paperless-ngx")
            .WaitFor(dependencies.PaperlessRedis)
            .WaitFor(dependencies.PaperlessDb)
            .WithHomepage("Knowledge", "Documents", "mdi-file-pdf-box", "Scanned documents with search", href: $"https://documents.{settings.Shared.DuckDnsDomain}")
            .WithHomepageWidget("paperlessngx", "http://documents:8000", key: HomepageVar("PAPERLESS_WIDGET_KEY"));

    }
}
