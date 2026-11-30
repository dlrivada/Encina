```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.87 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,079.7 μs | 368.4 μs | 20.19 μs |  2.96 |    0.12 |  16.58 KB |        0.90 |
| GetByIdAsync |   365.8 μs | 278.6 μs | 15.27 μs |  1.00 |    0.00 |  18.33 KB |        1.00 |
