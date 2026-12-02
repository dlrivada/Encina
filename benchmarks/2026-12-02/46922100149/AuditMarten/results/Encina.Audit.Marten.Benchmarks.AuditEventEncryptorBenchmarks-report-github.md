```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.61 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           |  8,829.5 ns |   370.40 ns |  20.30 ns | 23.39 |    0.13 |    2 | 0.0610 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 20,357.8 ns | 3,773.96 ns | 206.86 ns | 53.93 |    0.55 |    3 | 0.4883 | 0.0305 |   41736 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    377.5 ns |    42.30 ns |   2.32 ns |  1.00 |    0.00 |    1 | 0.0091 |      - |     776 B |        1.00 |
