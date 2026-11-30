```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.16 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev  | Ratio | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|--------:|------:|----------:|------------:|
| AddAsync_Single                  | 897.0 μs |  75.24 μs | 4.12 μs |  1.00 |   6.64 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 522.7 μs | 151.09 μs | 8.28 μs |  0.58 |  51.14 KB |        7.70 |
