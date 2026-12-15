// Companion to ExplorerCN.cs. Story mode only. Reads native state, no game writes.
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Globalization;
using System.Collections.Generic;
using RDR2;
using RDR2.Native;

public sealed class ExplorerSync : Script
{
    const ulong Count=0x62CAB7DB62EAD434UL, Item=0x126CBEBBA46693CFUL;
    const ulong Found=0xF83D3DDA4D3C8169UL, Sent=0x9A03F22AD446EEACUL;
    const ulong Location=0x1F1DD794908C2BFAUL, Discovered=0x3F81EA4275D39D6FUL;
    const ulong Inventory=0x13D234A2A3F66E63UL, Quantity=0xE787F05DFC977BDEUL;
    static readonly int[] dreams={1280505101,437457038,787823186,-22914651,-207797345,152333965,-705591224,-307775564,-1166159519,-164804701,-1562042092,-1717629304,-1669917636,-884608551,-1143188730,1856092306,1445824426,-2082446577,2030128465,-597126414};
    static readonly uint[] herbs={0x636CF4B2u,0xF445FC2Cu,0xA0796423u,0x89532F4Au,0xF11964B1u,0xE83BA5F0u,0xC068C78Bu,0x83B6120Cu,0x7B14D38Du,0x198BA470u,0x9F62B6B9u,0x9CC945E1u,0xF8EC0A7Eu,0x8865B6DEu,0xDC699CC0u,0x07ABD793u,0x85BB2799u,0x209A4790u,0x87FE30D6u,0x0DA5145Du,0xD37EA59Cu,0x23C12A9Du,0xFC9D3563u,0x779D8473u,0xFA9A6085u,0x4881A617u,0x2C7BA5D1u,0xE61255CEu,0xDACC61F8u,0xE06E5D84u};
    static readonly int[] categories={0,2,5,6,8,4};
    static readonly uint[] types={0xE5C3465Fu,0x7D613448u,0x291F51A6u,0xBCAE7386u,0x84388B75u,0x69F0D043u};
    readonly Dictionary<string,string> rows=new Dictionary<string,string>();
    readonly int[] counts=new int[herbs.Length];
    readonly long[] when=new long[herbs.Length];
    readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RDR2ExplorerCN");
    readonly string temp="sync-"+Guid.NewGuid().ToString("N")+".tmp";
    readonly Queue<string> plants=new Queue<string>();
    readonly int[] sizes=new int[categories.Length];
    int group,index,size,busy,quick,herb,passes,errors;
    long lastWrite,lastSample;
    int lastHandle,lastModel;
    bool changed=true;
    public ExplorerSync(){Interval=500; Tick+=Sample;}
    static string Row(int k,int i,double x,double y){
        return string.Format(CultureInfo.InvariantCulture,"[{0},{1},{2:F2},{3:F2}]",k,i,x,y);
    }
    void Capture(int k,int i,string row){
        string id=k+"-"+i;
        if(row==null){if(rows.Remove(id))changed=true;return;}
        string prior;
        if(!rows.TryGetValue(id,out prior)||prior!=row){rows[id]=row;changed=true;}
    }
    bool Has(uint id){
        return id!=0 && (Function.Call<int>(Found,id)>0 || Function.Call<int>(Sent,id)>0);
    }
    void Scan(){
        // Split work across ticks. Never assume that map numbering equals the game's indices.
        for(int n=0;n<14;n++){
            if(index==0){
                // Only retain records that still exist in this category.
                int priorSize=sizes[group];
                size=Function.Call<int>(Count,types[group],0);
                if(size<0||size>512){size=0;errors++;}
                for(int j=size;j<priorSize;j++)Capture(categories[group],j,null);
                sizes[group]=size;
            }
            if(index<size){
                int i=index++, k=categories[group];
                uint id=Function.Call<uint>(Item,i,types[group],0);
                string row=null;
                if(Has(id)){
                    var pos=Function.Call<RDR2.Math.Vector3>(Location,id);
                    double x=pos.X,y=pos.Y;
                    if(x>-7200&&x<4200&&y>-5200&&y<4100&&(x!=0||y!=0))row=Row(k,i,x,y);
                }
                Capture(k,i,row);
            }
            if(index>=size){
                index=0;
                if(++group==categories.Length){group=0;passes++;}
            }
        }
        for(int j=0;j<5;j++){
            int i=quick;quick=(quick+1)%33;
            if(i<20)Capture(1,i,Function.Call<bool>(Discovered,unchecked((uint)dreams[i]))?Row(1,i,0,0):null);
            else {
                int fish=i-19;
                uint hash=Game.Joaat("LEGENDARY_FISH_"+fish.ToString("D2",CultureInfo.InvariantCulture));
                Capture(15,fish,Has(hash)?Row(15,fish,0,0):null);
            }
        }
    }
    void Herbs(int handle,long now,double x,double y){
        int inv=Function.Call<int>(Inventory,handle);
        if(inv!=1)return;
        for(int j=0;j<10;j++){
            int i=herb;herb=(herb+1)%herbs.Length;
            int amount=Function.Call<int>(Quantity,inv,herbs[i],false);
            if(amount<0||amount>100000){when[i]=0;continue;}
            if(when[i]>0 && now-when[i]<3000 && now>=when[i] && amount>counts[i] && amount-counts[i]<=5){
                plants.Enqueue(Row(17,i,x,y));if(plants.Count>256)plants.Dequeue();changed=true;
            }
            counts[i]=amount;when[i]=now;
        }
    }
    void Sample(object sender,EventArgs args){
        try {
            if(Function.Call<bool>(0x9DE624D2FC4B603FUL)||Function.Call<bool>(0x10FAB35428CCC9D7UL))return;
            var ped=Game.Player.Character;
            if(ped==null||!ped.Exists())return;
            int model=ped.Model.Hash;
            if(model!=0x0D7114C9 && model!=0x00B69710)return;
            long now=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if(lastHandle!=ped.Handle || lastModel!=model || now-lastSample>15000 || now<lastSample){
                rows.Clear();plants.Clear();Array.Clear(when,0,when.Length);
                group=index=quick=herb=passes=errors=0;changed=true;
                lastHandle=ped.Handle;lastModel=model;
            }
            lastSample=now;
            try {Scan();}catch(Exception){errors++;index=0;group=(group+1)%categories.Length;}
            try {var pos=ped.Position; Herbs(ped.Handle,now,pos.X,pos.Y);}catch(Exception){errors++;}
            if(!changed && now-lastWrite<4000)return;
            if(Interlocked.CompareExchange(ref busy,0,0)!=0)return;
            var records=new List<string>(rows.Values);
            records.AddRange(plants);
            string data="{\"schema\":1,\"ts\":"+now+",\"passes\":"+passes+",\"errors\":"+errors+",\"rows\":["+string.Join(",",records.ToArray())+"]}";
            lastWrite=now;changed=false;
            Interlocked.Exchange(ref busy,1);
            if(!ThreadPool.QueueUserWorkItem(Write,data))Interlocked.Exchange(ref busy,0);
        } catch(Exception){errors++;}
    }
    void Write(object data){
        try {
            Directory.CreateDirectory(folder);
            string f=Path.Combine(folder,"collected.json"),tmp=Path.Combine(folder,temp);
            File.WriteAllText(tmp,(string)data,new UTF8Encoding(false));
            if(File.Exists(f))File.Replace(tmp,f,null);else File.Move(tmp,f);
        } catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
        finally {Interlocked.Exchange(ref busy,0);}
    }
}