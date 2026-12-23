```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.93GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           | 12,546.6 ns | 1,946.34 ns | 106.69 ns | 28.53 |    0.22 |    2 | 0.0610 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 29,821.6 ns | 1,094.66 ns |  60.00 ns | 67.81 |    0.16 |    3 | 0.4883 | 0.0305 |   41736 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    439.8 ns |    15.61 ns |   0.86 ns |  1.00 |    0.00 |    1 | 0.0091 |      - |     776 B |        1.00 |
