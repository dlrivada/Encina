```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,041.5 μs | 484.0 μs | 26.53 μs |  4.27 |    0.13 |    8.9 KB |        1.34 |
| GetByIdAsync |   243.9 μs | 105.1 μs |  5.76 μs |  1.00 |    0.00 |   6.65 KB |        1.00 |
