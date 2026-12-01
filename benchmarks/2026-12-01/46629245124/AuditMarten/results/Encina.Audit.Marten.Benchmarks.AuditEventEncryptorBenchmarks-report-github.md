```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.92 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean        | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |------------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| EncryptReadAuditEntry           | 11,399.8 ns | 1,591.2 ns | 87.22 ns | 26.83 |    0.47 |    2 | 0.3204 |      - |    5600 B |        7.22 |
| EncryptAuditEntry_Full_AllPii   | 23,645.2 ns |   702.1 ns | 38.49 ns | 55.66 |    0.91 |    3 | 2.4719 | 0.2136 |   41737 B |       53.78 |
| EncryptAuditEntry_Minimal_NoPii |    424.9 ns |   147.0 ns |  8.06 ns |  1.00 |    0.00 |    1 | 0.0463 |      - |     776 B |        1.00 |
