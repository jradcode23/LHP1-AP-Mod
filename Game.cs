namespace LHP1_AP_Mod;

public class Game
{
    private uint MapID = 0;
    private string MapName = string.Empty;
    // Used to check if the game menu is loaded before connecting and trying to set up hooks
    public static unsafe void IsGameLoaded()
    {
        Helper.PrintToLog("Checking to see if save file is loaded");
        int rewriteNumber = 0;
        while (!IsPlayerLoaded())
        {
            if (rewriteNumber % 10 == 0)
                Helper.PrintToLog("Waiting for save file to load");
            rewriteNumber++;
            Thread.Sleep(500);
        }
        Helper.PrintToLog("Game Loaded");
        // SetupHooks(Mod._hooks!);
        byte* n0CutFlag = (byte*)(Mod.BaseAddress + 0xB762F8);
        if (n0CutFlag == null)
        {
            Helper.PrintToLog("NoCut Flag is null");
            return;
        }
        *n0CutFlag = 1;
        byte* mapID = (byte*)(Mod.BaseAddress + 0xB761E0);
        if (mapID == null)
        {
            Helper.PrintToLog($"Cannot Update Map ID. Map ID is null");
            return;
        }
        Mod.GameInstance!.MapID = *mapID;
        Helper.PrintToLog($"Initial Map ID is: {Mod.GameInstance!.MapID}");
    }


    // Checks to see if the Player has loaded in
    private static unsafe bool IsPlayerLoaded()
    {
        try
        {
            byte** P1Health = (byte**)(Mod.BaseAddress + 0xB71DA0);
            if (P1Health == null || *P1Health == null)
                return false;

            byte* finalPtr = *P1Health + 0x12FB;
            if (finalPtr == null)
                return false;

            return finalPtr != null; // Sometimes this is loading early
        }
        catch (Exception ex)
        {
            Helper.PrintToLog($"Error in checking if menu is loaded: {ex.Message}");
            return false;
        }
    }
}
