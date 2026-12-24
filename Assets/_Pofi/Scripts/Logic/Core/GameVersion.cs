namespace Pofi.Logic.Core
{
    /// <summary>
    /// Oyun sürümü: mağazadaki sürüm de (ProjectSetup.AppVersion) giriş ekranındaki yazı da buradan. Mantık katmanı Unity'ye bağlı değildir; aynı kod hem Unity'de
    /// hem de tests-dotnet altındaki .NET birim testlerinde derlenir.
    /// </summary>
    public static class GameVersion
    {
        public const int Major = 1;
        public const int Minor = 0;
        public const int Patch = 0;

        public static string Short => $"{Major}.{Minor}.{Patch}";

        public static string Display(string build) =>
            string.IsNullOrEmpty(build) ? $"v{Short}" : $"v{Short} · derleme {build}";
    }
}
