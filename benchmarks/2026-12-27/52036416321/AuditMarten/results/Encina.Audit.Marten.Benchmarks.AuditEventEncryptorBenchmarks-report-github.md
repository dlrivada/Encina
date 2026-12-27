```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | Mean        | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           |  8,709.0 ns |  63.65 ns |  95.27 ns | 25.95 |    0.44 |    2 | 0.0610 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 20,823.4 ns | 193.63 ns | 289.81 ns | 62.06 |    1.18 |    3 | 0.4883 | 0.0305 |   41736 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    335.6 ns |   2.97 ns |   4.45 ns |  1.00 |    0.00 |    1 | 0.0091 |      - |     776 B |        1.00 |
