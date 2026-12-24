```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           |  8,790.3 ns |   577.8 ns | 31.67 ns | 35.98 |    0.77 |    2 | 0.3204 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 20,056.7 ns | 1,787.4 ns | 97.97 ns | 82.09 |    1.76 |    3 | 2.4719 | 0.2136 |   41737 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    244.4 ns |   108.7 ns |  5.96 ns |  1.00 |    0.00 |    1 | 0.0463 |      - |     776 B |        1.00 |
