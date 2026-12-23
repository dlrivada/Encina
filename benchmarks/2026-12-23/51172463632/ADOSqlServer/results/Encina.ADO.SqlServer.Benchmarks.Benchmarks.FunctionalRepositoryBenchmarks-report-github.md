```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,143.9 μs | 263.3 μs | 14.43 μs |  3.19 |    0.10 |  15.81 KB |        0.89 |
| GetByIdAsync |   358.4 μs | 211.9 μs | 11.62 μs |  1.00 |    0.00 |  17.76 KB |        1.00 |
