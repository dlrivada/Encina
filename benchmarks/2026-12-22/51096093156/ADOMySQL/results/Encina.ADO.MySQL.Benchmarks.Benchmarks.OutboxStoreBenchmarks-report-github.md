```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,044.6 μs | 2,894.93 μs | 158.68 μs |  1.00 |    0.00 |      - |   6.83 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   469.8 μs |    43.55 μs |   2.39 μs |  0.46 |    0.06 | 2.9297 |  48.54 KB |        7.11 |
