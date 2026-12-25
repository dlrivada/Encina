```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.83GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.09 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | Mean        | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           | 14,674.0 ns |  76.74 ns | 107.58 ns | 33.26 |    0.73 |    2 | 0.3204 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 33,224.9 ns | 293.68 ns | 401.99 ns | 75.30 |    1.80 |    3 | 2.4414 | 0.1831 |   41737 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    441.4 ns |   6.50 ns |   9.32 ns |  1.00 |    0.00 |    1 | 0.0463 |      - |     776 B |        1.00 |
