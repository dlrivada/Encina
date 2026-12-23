```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev  | Ratio | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|--------:|------:|----------:|------------:|
| AddAsync_Single                  | 927.8 μs | 174.2 μs | 9.55 μs |  1.00 |   6.61 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 484.9 μs | 126.5 μs | 6.93 μs |  0.52 |  51.09 KB |        7.73 |
