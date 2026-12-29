using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.Enums;
using Reloaded.Hooks.Definitions.X86;

namespace LHP1_AP_Mod;

public class Game
{
    private nuint MapID = 0;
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
        SetupHooks(Mod._hooks!);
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

            return finalPtr != null;
        }
        catch (Exception ex)
        {
            Helper.PrintToLog($"Error in checking if menu is loaded: {ex.Message}");
            return false;
        }
    }

    private static List<IAsmHook> AsmHooks = [];
    private static IReverseWrapper<MapUpdate> _reverseWrapOnMapUpdate = default!;
    private static IReverseWrapper<EnterMap> _reverseWrapOnEnterMap = default!;
    private static IReverseWrapper<CheckMapName> _reverseWrapOnCheckMapName = default!;

    public static unsafe void SetupHooks(IReloadedHooks hooks)
    {
        string[] mapUpdateHook =
        {
            "use32",
            "pushfd",
            "pushad",
            $"{hooks.Utilities.GetAbsoluteCallMnemonics(OnMapUpdate, out _reverseWrapOnMapUpdate)}",
            "popad",
            "popfd",
        };
        AsmHooks.Add(hooks.CreateAsmHook(mapUpdateHook, (int)(Mod.BaseAddress + 0x138627), AsmHookBehaviour.ExecuteAfter).Activate());

        string[] enterMapHook =
        {
            "use32",
            "pushfd",
            "pushad",
            $"{hooks.Utilities.GetAbsoluteCallMnemonics(OnEnterMap, out _reverseWrapOnEnterMap)}",
            "popad",
            "popfd",
        };
        AsmHooks.Add(hooks.CreateAsmHook(enterMapHook, (int)(Mod.BaseAddress + 0x359FF8), AsmHookBehaviour.ExecuteFirst).Activate());

        string[] checkMapNameHook =
        {
            "use32",
            "pushfd",
            "pushad",
            $"{hooks.Utilities.GetAbsoluteCallMnemonics(OnCheckMapName, out _reverseWrapOnCheckMapName)}",
            "popad",
            "popfd",
        };
        // AsmHooks.Add(hooks.CreateAsmHook(checkMapNameHook, (int)(Mod.BaseAddress + 0x5250F4), AsmHookBehaviour.ExecuteFirst).Activate()); // Code runs on non map items which causes a lot to print
    }

    // ECX is Level ID and edx is Map IDs
    [Function([FunctionAttribute.Register.ecx, FunctionAttribute.Register.edx],
    FunctionAttribute.Register.eax, FunctionAttribute.StackCleanup.Callee)]
    public delegate void MapUpdate(nuint ecx, nuint edx);
    public static void OnMapUpdate(nuint ecx, nuint edx)
    {
        Helper.PrintToLog($"Map ID was updated: {edx}");
        Helper.PrintToLog($"Level ID is: {ecx}");
        Mod.GameInstance!.MapID = edx;
    }

    // EAX is Map Offset
    [Function([FunctionAttribute.Register.eax],
    FunctionAttribute.Register.eax, FunctionAttribute.StackCleanup.Callee)]
    public delegate void EnterMap(nuint eax);
    public static void OnEnterMap(nuint eax)
    {
        Helper.PrintToLog($"Map Offset is: 0x{eax:X}");
    }

    // EAX is the address to where the map name is stored
    [Function([FunctionAttribute.Register.eax],
    FunctionAttribute.Register.eax, FunctionAttribute.StackCleanup.Callee)]
    public unsafe delegate void CheckMapName(byte* eax);
    public static unsafe void OnCheckMapName(byte* eax)
    {
        if (eax == null)
        {
            Helper.PrintToLog("Cannot check map name, eax is null");
            return;
        }
        string mapName = ReadTextFromMemory(eax);
        if (Mod.GameInstance!.MapName != mapName)
        {
            Mod.GameInstance!.MapName = mapName;
            Helper.PrintToLog($"Map name: {mapName}");
        }
    }

    private const int MaxMessageLength = 255;
    private static System.Text.Encoding TextEncoding => System.Text.Encoding.UTF8;
    private static unsafe string ReadTextFromMemory(byte* address)
    {
        int length = 0;
        while (length < MaxMessageLength && address[length] != 0)
            length++;
        return TextEncoding.GetString(address, length);
    }
}
