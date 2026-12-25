```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.40GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  |   859.3 μs | 238.4 μs | 13.07 μs |  1.00 |    0.00 |  17.56 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,031.8 μs | 212.7 μs | 11.66 μs |  1.20 |    0.02 | 125.53 KB |        7.15 |
