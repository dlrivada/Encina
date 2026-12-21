```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 895.1 μs | 562.81 μs | 30.85 μs |  1.00 |    0.00 |  17.68 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 836.0 μs |  36.30 μs |  1.99 μs |  0.93 |    0.03 |  63.94 KB |        3.62 |
