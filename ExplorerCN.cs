// Explorer CN Lite | ScriptHookRDR2DotNet-V2 2.2.0 | offline story mode only
using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using RDR2;
using RDR2.Native;

public sealed class ExplorerCN : Script
{
    readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RDR2ExplorerCN");
    readonly string tempName = "position-" + Guid.NewGuid().ToString("N") + ".tmp";
    readonly UTF8Encoding utf8 = new UTF8Encoding(false);
    int busy;
    long last;
    double x,y,z,h;
    bool directoryReady;
    public ExplorerCN()
    {
        Interval = 500;
        Tick += Sample;
    }
    void Sample(object sender, EventArgs args)
    {
        if (Interlocked.CompareExchange(ref busy,0,0) != 0) return;
        if (Function.Call<bool>(0x9DE624D2FC4B603FUL) || Function.Call<bool>(0x10FAB35428CCC9D7UL)) return;
        var ped = Game.Player.Character;
        if (ped == null || !ped.Exists()) return;
        int model = ped.Model.Hash;
        if (model != 0x0D7114C9 && model != 0x00B69710) return;
        var pos = ped.Position;
        double heading = ped.Heading;
        long time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double dx=pos.X-x, dy=pos.Y-y, dz=pos.Z-z;
        double rotation=System.Math.Abs(heading-h);
        if (time>=last && time-last<1900 && dx*dx+dy*dy+dz*dz<0.16 &&
            System.Math.Min(rotation,360-rotation)<3) return;
        string json = string.Format(CultureInfo.InvariantCulture,
            "{{\"x\":{0:R},\"y\":{1:R},\"z\":{2:R},\"heading\":{3:R},\"ts\":{4}}}",
            pos.X,pos.Y,pos.Z,heading,time);
        x=pos.X; y=pos.Y; z=pos.Z; h=heading; last=time;
        Interlocked.Exchange(ref busy,1);
        if (!ThreadPool.QueueUserWorkItem(WritePosition,json)) Interlocked.Exchange(ref busy,0);
    }
    // No RDR2 calls on the worker. Only one write may be pending at a time.
    void WritePosition(object state)
    {
        try
        {
            if (!directoryReady) { Directory.CreateDirectory(folder); directoryReady=true; }
            string tmp=Path.Combine(folder,tempName);
            string target=Path.Combine(folder,"live.json");
            File.WriteAllText(tmp,(string)state,utf8);
            if (File.Exists(target)) File.Replace(tmp,target,null);
            else File.Move(tmp,target);
        }
        catch (IOException) { directoryReady=false; }
        catch (UnauthorizedAccessException) { directoryReady=false; }
        catch (System.Security.SecurityException) { directoryReady=false; }
        finally { Interlocked.Exchange(ref busy,0); }
    }
}