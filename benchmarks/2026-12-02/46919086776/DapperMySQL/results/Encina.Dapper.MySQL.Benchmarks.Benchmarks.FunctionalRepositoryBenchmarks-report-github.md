```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.89GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.15 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 920.6 μs | 502.41 μs | 27.54 μs |  3.95 |    0.12 |   8.96 KB |        1.34 |
| GetByIdAsync | 233.4 μs |  77.85 μs |  4.27 μs |  1.00 |    0.00 |    6.7 KB |        1.00 |
