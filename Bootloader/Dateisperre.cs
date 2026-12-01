namespace Bootloader;

public static class Dateisperre
{
    public static bool IstGesperrt(string pfad)
    {
        try
        {
            using var _ = new FileStream(pfad, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (Exception fehler) when (fehler is FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return true;
        }
    }
}
