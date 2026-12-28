```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.41GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 7.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 522.3 μs | 274.5 μs | 15.05 μs |  1.00 |    0.00 | 0.9766 |      - |  17.56 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 639.6 μs | 362.1 μs | 19.85 μs |  1.23 |    0.04 | 6.8359 | 0.9766 | 125.55 KB |        7.15 |
