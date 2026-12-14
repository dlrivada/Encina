```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 820.2 μs | 236.9 μs | 12.99 μs |  1.00 |    0.00 |   6.61 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 500.6 μs | 362.6 μs | 19.88 μs |  0.61 |    0.02 |   51.1 KB |        7.73 |
