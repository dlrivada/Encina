```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev  | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|--------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 111.1 μs |  21.54 μs | 1.18 μs |  1.00 |    0.00 | 0.2441 |      - |    5.4 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 238.9 μs | 124.52 μs | 6.83 μs |  2.15 |    0.06 | 2.4414 | 0.2441 |  40.26 KB |        7.46 |
