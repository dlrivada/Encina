```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.79GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.28 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error       | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|------------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           | 14,876.0 ns |   868.08 ns | 47.58 ns | 28.16 |    0.26 |    2 | 0.3204 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 33,879.6 ns | 1,495.16 ns | 81.95 ns | 64.14 |    0.58 |    3 | 2.4414 | 0.1831 |   41737 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    528.2 ns |    98.05 ns |  5.37 ns |  1.00 |    0.00 |    1 | 0.0458 |      - |     776 B |        1.00 |
