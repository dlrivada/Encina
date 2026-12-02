```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           | 16,375.1 ns | 3,016.54 ns | 165.35 ns | 28.68 |    0.26 |    2 | 0.3052 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 34,838.1 ns | 4,187.68 ns | 229.54 ns | 61.02 |    0.38 |    3 | 2.4414 | 0.1831 |   41737 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    570.9 ns |    29.27 ns |   1.60 ns |  1.00 |    0.00 |    1 | 0.0458 |      - |     776 B |        1.00 |
