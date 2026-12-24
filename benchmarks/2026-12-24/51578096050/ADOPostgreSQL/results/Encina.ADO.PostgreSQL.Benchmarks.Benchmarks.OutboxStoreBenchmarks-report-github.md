```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|--------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 198.9 μs | 52.86 μs | 2.90 μs |  1.00 |    0.00 |   5.31 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 421.0 μs | 73.21 μs | 4.01 μs |  2.12 |    0.03 |  40.17 KB |        7.56 |
