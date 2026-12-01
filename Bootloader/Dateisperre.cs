namespace Bootloader;

public static class Dateisperre
{
    private const int SharingViolation = unchecked((int)0x80070020);
    private const int LockViolation = unchecked((int)0x80070021);

    public static bool IstGesperrt(string pfad)
    {
        try
        {
            using var _ = new FileStream(pfad, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            return false;
        }
        catch (IOException fehler) when (fehler.HResult is SharingViolation or LockViolation)
        {
            return true;
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
