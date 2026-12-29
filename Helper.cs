namespace LHP1_AP_Mod;

public static class Helper
{
    public static void PrintToLog(string message)
    {
        Mod._logger?.WriteLineAsync("[LHP1_AP_Mod] " + message);
    }
}