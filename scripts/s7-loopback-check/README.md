# S7 software loopback check

This optional check links the production `S7PlcClient` source and uses the
python-snap7 3.9.1 software server on an ephemeral **127.0.0.1** port. It never
connects to a PLC or reads a configured device address. It uses synthetic data
and writes only to the in-process server's DB1 and memory area.

From the repository root, with .NET 8 and Python available

```powershell
python -m venv .venv-s7-check
& ./.venv-s7-check/Scripts/python.exe -m pip install -r scripts/s7-loopback-check/requirements.txt
dotnet build scripts/s7-loopback-check/S7LoopbackCheck.csproj
& ./.venv-s7-check/Scripts/python.exe scripts/s7-loopback-check/run.py
```

The check verifies the 16-word DB1 round trip, eight seeded DB2 words,
M10.0/M10.1/M10.4 behavior, connection state and selected invalid inputs.
It also checks the server-side bytes independently and stops the server in a
`finally` block. It does not validate real PLC firmware, network timing,
hardware access permissions or physical machine behavior. It does not test
Modbus RTU or claim a full hardware acceptance.
