// ScriptHookRDR2DotNet-V2 source script. Offline story mode only.
using System;
using System.Globalization;
using System.IO;
using System.Text;
using RDR2;
using RDR2.Native;

public sealed class ExplorerCN : Script
{
    readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RDR2ExplorerCN");
    public ExplorerCN()
    {
        Interval = 250;
        Tick += Sample;
    }
    void Sample(object sender, EventArgs args)
    {
        if (Function.Call<bool>(0x9DE624D2FC4B603FUL) || Function.Call<bool>(0x10FAB35428CCC9D7UL)) return;
        var ped = Game.Player.Character;
        if (ped == null || !ped.Exists()) return;
        int model = ped.Model.Hash;
        if (model != 0x0D7114C9 && model != 0x00B69710) return;
        var pos = ped.Position;
        string json = string.Format(CultureInfo.InvariantCulture,
            "{{\"x\":{0:R},\"y\":{1:R},\"z\":{2:R},\"heading\":{3:R},\"ts\":{4}}}",
            pos.X, pos.Y, pos.Z, ped.Heading, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        try
        {
            Directory.CreateDirectory(folder);
            string tmp = Path.Combine(folder,"position.tmp");
            string target = Path.Combine(folder,"live.json");
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            if (File.Exists(target)) File.Replace(tmp,target,null);
            else File.Move(tmp,target);
        }
        catch (IOException) { /* reader busy, retry on the next tick */ }
        catch (UnauthorizedAccessException) { Interval = 3000; }
    }
}