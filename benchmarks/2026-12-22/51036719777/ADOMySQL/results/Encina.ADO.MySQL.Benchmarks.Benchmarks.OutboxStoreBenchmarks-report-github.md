```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.73 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 711.7 μs | 1,837.27 μs | 100.71 μs |  1.00 |    0.00 |      - |   6.83 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 471.1 μs |    26.55 μs |   1.46 μs |  0.67 |    0.08 | 2.9297 |  48.53 KB |        7.10 |
