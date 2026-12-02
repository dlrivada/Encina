```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  |   849.7 μs | 318.8 μs | 17.47 μs |  1.00 |    0.00 |  17.65 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,013.6 μs | 677.7 μs | 37.15 μs |  1.19 |    0.04 | 125.64 KB |        7.12 |
