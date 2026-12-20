```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.87 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 822.1 μs | 21.07 μs | 31.54 μs |  1.00 |    0.00 |   6.83 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 497.5 μs |  6.92 μs | 10.14 μs |  0.61 |    0.03 |  48.54 KB |        7.10 |
