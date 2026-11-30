```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.72GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.09 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 457.3 μs | 243.32 μs | 13.34 μs |  2.53 |    0.07 |   6.64 KB |        1.04 |
| GetByIdAsync | 180.9 μs |  33.04 μs |  1.81 μs |  1.00 |    0.00 |   6.39 KB |        1.00 |
