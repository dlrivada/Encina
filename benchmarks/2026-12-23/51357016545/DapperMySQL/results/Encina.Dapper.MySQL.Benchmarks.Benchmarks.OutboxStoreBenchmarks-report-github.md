```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.78GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.73 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|---------:|------:|-------:|----------:|------------:|
| AddAsync_Single                  | 743.3 μs | 202.2 μs | 11.08 μs |  1.00 |      - |   6.61 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 631.5 μs | 159.7 μs |  8.76 μs |  0.85 | 2.9297 |   51.1 KB |        7.73 |
