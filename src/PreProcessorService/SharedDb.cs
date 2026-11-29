// Shared SQLite database used by the Server, the PreProcessorService and the Web UI.
// Override the location with the OCEAN_DB_PATH environment variable.
static class SharedDb
{
    public static string FilePath { get; } = Resolve();

    private static string Resolve()
    {
        var path = System.Environment.GetEnvironmentVariable("OCEAN_DB_PATH")
                   ?? System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ocean-monitoring", "dados_nova.sqlite");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        return path;
    }
}
