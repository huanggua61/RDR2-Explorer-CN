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
// Map data from Explorer CN. Card numbers follow the story-mode compendium.
    // Use a separate range of row IDs so card inventory never overwrites a native placement row.
    struct Spot {
        public uint Doc;
        public double X,Y;
        public Spot(uint doc,double x,double y){Doc=doc;X=x;Y=y;}
    }
    static readonly Spot[] cards={
        new Spot(0x57A4E7C3u,-1389.088,1152.149),
        new Spot(0x023615C0u,-809.648,-1501.446),
        new Spot(0xE5A274E9u,1401.295,-1294.694),
        new Spot(0x8CC74334u,1312.842,-2292.022),
        new Spot(0x7BEDA181u,-632.930,-75.216),
        new Spot(0x2AE69F9Fu,2837.527,1370.168),
        new Spot(0x70448A2Fu,2542.185,-1580.503),
        new Spot(0x4B313FFDu,-1305.321,403.073),
        new Spot(0xD2BA0120u,-3741.706,-2592.854),
        new Spot(0x46946D9Du,-2241.570,729.445),
        new Spot(0xF83BB033u,2639.446,-1253.756),
        new Spot(0xF0AA208Fu,2833.873,-1435.814),
        new Spot(0x1FB24793u,-2182.539,714.797),
        new Spot(0xA9028650u,-5424.930,-2982.321),
        new Spot(0xBC71AD2Eu,-727.942,-1259.954),
        new Spot(0x8B52672Eu,1512.236,433.870),
        new Spot(0xD7DDF9F7u,-2373.312,470.864),
        new Spot(0x0515E5D7u,-838.133,-1290.751),
        new Spot(0x23CA7896u,-2374.624,474.432),
        new Spot(0xC9985D6Cu,1458.452,-1729.605),
        new Spot(0xB35630E8u,2009.970,602.877),
        new Spot(0xFF91B371u,2554.366,764.936),
        new Spot(0x6E629BFEu,1337.767,-1342.204),
        new Spot(0xE747E9BAu,2727.336,-1138.456),
        new Spot(0x0DFDDBB7u,-692.148,1038.164),
        new Spot(0x127B55F8u,-5533.622,-2958.284),
        new Spot(0xA4ED9417u,2256.775,-1221.457),
        new Spot(0xA4CEEFC4u,-394.745,913.099),
        new Spot(0x70252A1Bu,1445.428,284.111),
        new Spot(0xA467995Cu,-1771.759,-439.895),
        new Spot(0x5D17846Cu,2241.596,-791.429),
        new Spot(0x69F86F19u,-318.473,796.860),
        new Spot(0xD210F4AEu,-5623.949,-2950.022),
        new Spot(0x5380509Bu,-826.139,348.240),
        new Spot(0x58ADCC84u,1902.965,-1872.134),
        new Spot(0x1A752B93u,1174.916,-104.698),
        new Spot(0xC3E29916u,1032.492,-1836.267),
        new Spot(0xE7BC4622u,-693.554,1042.013),
        new Spot(0x53561D58u,2873.695,1383.876),
        new Spot(0x4A6391C6u,2512.950,2289.002),
        new Spot(0xB489843Eu,-2184.226,709.915),
        new Spot(0x32732420u,-1773.445,-375.297),
        new Spot(0x24B9DAC7u,-1822.919,-377.926),
        new Spot(0xFA56FC85u,310.253,1488.473),
        new Spot(0xFA56FC85u,2485.590,-423.370),
        new Spot(0x5DCB4CE9u,-978.308,-1271.596),
        new Spot(0x180D2626u,-262.441,632.923),
        new Spot(0xDB6E7699u,-1025.720,1690.905),
        new Spot(0xF04814DEu,1283.233,-1301.830),
        new Spot(0x712FDF56u,1772.534,-473.884),
        new Spot(0x3C902D6Du,-251.009,813.572),
        new Spot(0x8F4840CBu,587.230,706.910),
        new Spot(0x23366C8Du,1114.386,485.511),
        new Spot(0xE54C8314u,-2229.951,734.515),
        new Spot(0x40CEC0D7u,1367.937,353.122),
        new Spot(0x30A4B1D8u,2251.341,-767.956),
        new Spot(0x6B24A086u,2084.555,-616.226),
        new Spot(0x8C9F0FE5u,2491.025,-423.182),
        new Spot(0x6745F0CBu,2358.534,-1474.405),
        new Spot(0x38EFAA5Du,2461.135,1996.901),
        new Spot(0xC0F2241Eu,2626.327,-932.456),
        new Spot(0x991E634Cu,1816.198,-1252.818),
        new Spot(0x16F86D2Bu,2790.302,-1169.629),
        new Spot(0xF0C90B2Eu,-3692.232,-2570.695),
        new Spot(0x790CC2A3u,2360.407,-868.985),
        new Spot(0xFD48DB07u,-2498.495,-2430.608),
        new Spot(0x84E64249u,2444.175,2096.146),
        new Spot(0x2B320EE2u,2741.204,1318.151),
        new Spot(0x7F005E7Cu,-383.501,719.680),
        new Spot(0x8B70B920u,1409.166,-1405.675),
        new Spot(0x54C45DD5u,-430.726,1731.655),
        new Spot(0x08EA4A4Fu,2942.096,565.320),
        new Spot(0xC4ADE9D6u,-5513.758,-2891.057),
        new Spot(0xE8A75926u,2691.918,-1066.535),
        new Spot(0xF1FC5283u,1260.370,-406.657),
        new Spot(0x0D66CF1Bu,-3651.379,-2641.303),
        new Spot(0x817ACD32u,333.865,-668.054),
        new Spot(0x05BA79FFu,887.820,265.239),
        new Spot(0x3B5187F6u,2827.970,-1257.512),
        new Spot(0xA01720A9u,1127.691,-983.534),
        new Spot(0x9BAB6FD3u,769.758,841.740),
        new Spot(0x7E271E8Du,358.790,1473.262),
        new Spot(0x7E271E8Du,-411.423,657.335),
        new Spot(0x1FF66225u,1697.012,-387.128),
        new Spot(0xBFCB5023u,2712.907,1307.072),
        new Spot(0x59B355A6u,2267.457,-1528.111),
        new Spot(0x54AE09D8u,2526.818,-1294.881),
        new Spot(0xFD9F1668u,1880.664,-1347.086),
        new Spot(0x6273FD65u,492.781,620.905),
        new Spot(0x48932279u,2306.624,-339.242),
        new Spot(0xA6917E7Fu,1313.030,-2284.510),
        new Spot(0xB9E92532u,-870.740,327.771),
        new Spot(0x12000475u,-355.204,694.141),
        new Spot(0x3177BE9Au,1825.943,-1427.458),
        new Spot(0x9E9CE6DFu,1304.972,-1362.109),
        new Spot(0x62B8F9BEu,-25.005,1229.517),
        new Spot(0x8B185569u,3011.434,1348.385),
        new Spot(0x8E0FE65Cu,2435.555,289.088),
        new Spot(0x260E965Bu,1872.043,-779.599),
        new Spot(0x3CB77017u,2797.798,-1069.539),
        new Spot(0x264BC2A3u,566.054,1687.149),
        new Spot(0xE17D39A4u,2529.255,710.291),
        new Spot(0xFD2BCC61u,2012.031,599.685),
        new Spot(0x7CA17641u,2624.079,-1236.668),
        new Spot(0xEC76F151u,2064.034,-1863.684),
        new Spot(0x44872B4Eu,1045.798,-1129.631),
        new Spot(0x122FC698u,2134.778,-635.380),
        new Spot(0x0F7DB04Fu,2904.617,1390.073),
        new Spot(0x0C328F0Eu,2231.289,-152.396),
        new Spot(0x2104DD33u,2949.218,1314.584),
        new Spot(0x7C26421Du,1296.539,-1222.021),
        new Spot(0x16A85371u,2601.778,-1037.616),
        new Spot(0xE8802CACu,-328.405,-335.298),
        new Spot(0x16731B6Cu,1287.918,-1146.156),
        new Spot(0x692E32D8u,2546.870,-1318.355),
        new Spot(0x4BFCD077u,-837.383,-1353.095),
        new Spot(0x8127DDF9u,2758.257,-1397.976),
        new Spot(0x97968AD6u,2455.981,274.253),
        new Spot(0x6035FFA5u,2994.943,477.436),
        new Spot(0xDF3D56DEu,1613.619,-366.847),
        new Spot(0x6D07EB62u,2818.787,276.881),
        new Spot(0x1ADD6A08u,1579.700,2193.794),
        new Spot(0x543FFA88u,215.242,983.142),
        new Spot(0x10C70350u,-1102.367,-583.551),
        new Spot(0xAD68B67Au,-331.966,-370.039),
        new Spot(0x30617BECu,2888.125,625.036),
        new Spot(0x381E4BE7u,-3555.430,-3018.939),
        new Spot(0xE27A8430u,2671.678,-1571.490),
        new Spot(0xF5FBE2A1u,1436.713,367.770),
        new Spot(0xC828C1B1u,1199.840,-1286.619),
        new Spot(0x22B1976Cu,2977.327,493.961),
        new Spot(0x66A5F6E6u,316.437,1505.749),
        new Spot(0x66A5F6E6u,1698.698,1508.190),
        new Spot(0xC3AD2285u,-959.943,-1323.801),
        new Spot(0x254709C8u,895.128,-1795.893),
        new Spot(0xFD27D5FFu,-186.731,630.669),
        new Spot(0x4B63F889u,2474.534,-1110.289),
        new Spot(0x34007954u,1451.518,812.070),
        new Spot(0xD3649D73u,496.528,620.905),
        new Spot(0xB3E4B852u,2364.717,-867.107),
        new Spot(0x907EB97Au,1385.928,-847.577),
        new Spot(0x425F554Du,2709.720,706.159)
    };
    readonly long[] cardSamples=new long[cards.Length];
    readonly int[] cardCounts=new int[cards.Length];
    int cardCursor,checkedCards,nearOwned;
    long startTime;
    void Cards(long now,double x,double y){
        int inv=Function.Call<bool>(0x7C7E4AB748EA3B07UL)?5:1;
        int owned=0;
        for(int i=0;i<cards.Length;i++){
            Spot spot=cards[i];
            double dx=x-spot.X,dy=y-spot.Y,dist2=dx*dx+dy*dy;
            bool near=dist2<=18*18;
            // Preserve a rolling baseline for distant items. Check nearby ones on every tick.
            if(!near && (i+cards.Length-cardCursor)%cards.Length>=8)continue;
            int amount=Function.Call<int>(Quantity,inv,spot.Doc,false);
            if(amount<0||amount>10000)continue;
            if(near && amount>0){
                owned++;
                bool increased=cardSamples[i]>0 && now-cardSamples[i]<12000 && amount>cardCounts[i];
                // A player may reload the script next to an item already collected.
                bool initial=cardSamples[i]==0 && now-startTime<1600 && dist2<=12*12;
                if(increased||initial){
                    Capture(8,300+i,Row(8,300+i,spot.X,spot.Y));
                    // A single change in inventory can only belong to one placement.
                    for(int j=0;j<cards.Length;j++){
                        if(cards[j].Doc==spot.Doc){cardSamples[j]=now;cardCounts[j]=amount;}
                    }
                }
            }
            cardSamples[i]=now;cardCounts[i]=amount;
        }
        if(nearOwned!=owned)changed=true;
        nearOwned=owned;
        cardCursor=(cardCursor+8)%cards.Length;
        checkedCards++;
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
                rows.Clear();plants.Clear();Array.Clear(cardSamples,0,cardSamples.Length);cardCursor=checkedCards=nearOwned=0;startTime=now;Array.Clear(when,0,when.Length);
                group=index=quick=herb=passes=errors=0;changed=true;
                lastHandle=ped.Handle;lastModel=model;
            }
            lastSample=now;
            try {Scan();}catch(Exception){errors++;index=0;group=(group+1)%categories.Length;}
            try {var pos=ped.Position; Herbs(ped.Handle,now,pos.X,pos.Y);}catch(Exception){errors++;}
            try {var pos=ped.Position;Cards(now,pos.X,pos.Y);}catch(Exception){errors++;}
            if(!changed && now-lastWrite<4000)return;
            if(Interlocked.CompareExchange(ref busy,0,0)!=0)return;
            var records=new List<string>(rows.Values);
            records.AddRange(plants);
            string data="{\"schema\":1,\"cardPatch\":1,\"checks\":"+checkedCards+",\"nearOwned\":"+nearOwned+",\"ts\":"+now+",\"passes\":"+passes+",\"errors\":"+errors+",\"rows\":["+string.Join(",",records.ToArray())+"]}";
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