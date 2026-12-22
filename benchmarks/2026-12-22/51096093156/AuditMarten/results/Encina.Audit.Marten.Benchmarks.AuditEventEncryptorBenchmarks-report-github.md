```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           | 15,374.9 ns |   540.04 ns |  29.60 ns | 32.74 |    0.15 |    2 | 0.3052 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 33,400.4 ns | 6,960.49 ns | 381.53 ns | 71.13 |    0.77 |    3 | 2.4414 | 0.1831 |   41737 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    469.6 ns |    43.29 ns |   2.37 ns |  1.00 |    0.00 |    1 | 0.0463 |      - |     776 B |        1.00 |
