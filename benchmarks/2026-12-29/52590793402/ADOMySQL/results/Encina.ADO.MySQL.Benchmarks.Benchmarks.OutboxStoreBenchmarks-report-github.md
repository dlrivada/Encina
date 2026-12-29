```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev  | Ratio | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|--------:|------:|----------:|------------:|
| AddAsync_Single                  | 781.4 μs | 119.0 μs | 6.52 μs |  1.00 |   6.83 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 521.6 μs | 172.4 μs | 9.45 μs |  0.67 |  48.54 KB |        7.11 |
