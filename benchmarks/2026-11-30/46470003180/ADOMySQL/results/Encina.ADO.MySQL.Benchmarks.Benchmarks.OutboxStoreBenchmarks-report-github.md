```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.24 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev   | Ratio | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|---------:|------:|----------:|------------:|
| AddAsync_Single                  | 913.5 μs | 190.8 μs | 10.46 μs |  1.00 |    6.9 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 564.0 μs | 188.2 μs | 10.31 μs |  0.62 |  48.58 KB |        7.04 |
