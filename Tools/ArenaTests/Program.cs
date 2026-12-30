using System.Text.Json;
using VRBoxing.Khoa;

static async Task<JsonElement> Read(ArenaSocket socket, string type, Func<JsonElement,bool> condition=null)
{
    var deadline=DateTime.UtcNow.AddSeconds(8);
    while (!socket.Closed && DateTime.UtcNow < deadline)
    {
        if (!socket.Inbox.TryDequeue(out var json)) { await Task.Delay(8); continue; }
        var data=JsonSerializer.Deserialize<JsonElement>(json);
        if (data.GetProperty("type").GetString()==type && (condition==null || condition(data))) return data;
    }
    throw new Exception("Missing message: "+type);
}

var uri=new Uri("ws://127.0.0.1:8787/ws");
using var a=new ArenaSocket(uri);
using var b=new ArenaSocket(uri);
await Read(a,"hello");
await Read(b,"hello");
a.Post(JsonSerializer.Serialize(new {type="join",guest=true,alias="Duy"}));
await Read(a,"queued");
b.Post(JsonSerializer.Serialize(new {type="join",guest=true,alias="Khoa"}));
var room=(await Read(a,"matched")).GetProperty("room").GetString();
if((await Read(b,"matched")).GetProperty("room").GetString()!=room) throw new Exception("room mismatch");
await Read(a,"frame",p=>p.GetProperty("phase").GetInt32()==2);
a.Post(JsonSerializer.Serialize(new {type="pose",room,round=1,seq=1,hand=0,kind=0,yaw=0,guard=0,
    root=new {x=0,y=0,z=0},head=new {x=0,y=1.68,z=0},left=new {x=0,y=1.68,z=.9},right=new {x=.2,y=1.4,z=.3}}));
var hit=await Read(b,"frame",p=>p.GetProperty("hp").GetInt32()<100);
if (hit.GetProperty("hp").GetInt32()!=78 || hit.GetProperty("otherEnergy").GetDouble()!=80)
    throw new Exception("damage / stamina mismatch");
a.Post("{\"type\":\"leave\"}");
await Read(b,"left");
Console.WriteLine("PASS: 2 C# clients / pairing / scoring / stamina / leave");
