using VirtualPathVision.Industrial.Plc;
using VirtualPathVision.Industrial;
using S7.Net;

static void Expect<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception($"Expected {typeof(T).Name}.");
}

if (args.Length != 1 || !int.TryParse(args[0], out int port) || port < 1024 || port > 65535)
    throw new ArgumentException("Supply an unprivileged loopback port.");

using var client = new S7PlcClient("127.0.0.1", CpuType.S71200, 0, 1, port, 3000);
Expect<InvalidOperationException>(() => client.ReadBlock(1, 0, 1));
Expect<ArgumentOutOfRangeException>(() => new S7PlcClient("127.0.0.1", port: 0));
client.OnError += error => Console.Error.WriteLine(error);
if (!await client.ConnectAsync()) throw new Exception("Connection failed.");
if (client.State != DeviceDriverState.Connected) throw new Exception("Unexpected connection state.");
Expect<ArgumentOutOfRangeException>(() => client.ReadBit(10, 8));
ushort[] recipe = Enumerable.Range(0, 16).Select(i => (ushort)(0x1200 + i)).ToArray();
client.WriteBlock(1, 0, recipe);
if (!client.ReadBlock(1, 0, 16).SequenceEqual(recipe)) throw new Exception("DB1 mismatch.");
ushort[] alarms = client.ReadBlock(2, 0, 8);
if (!alarms.SequenceEqual(Enumerable.Range(0, 8).Select(i => (ushort)(0xA100 + i))))
    throw new Exception("DB2 mismatch.");
client.WriteBit(10, 0, true);
client.WriteBit(10, 4, true);
if (!client.ReadBit(10, 0) || !client.ReadBit(10, 1) || !client.ReadBit(10, 4))
    throw new Exception("M10 mismatch.");
client.WriteBit(10, 0, false);
if (client.ReadBit(10, 0)) throw new Exception("M10.0 did not clear.");
client.Disconnect();
if (client.State != DeviceDriverState.Disconnected) throw new Exception("Disconnect state mismatch.");
Expect<InvalidOperationException>(() => client.ReadBit(10, 0));
Console.WriteLine("S7 client: DB1 16-word round trip, DB2 8 words and M10 bit checks passed.");
