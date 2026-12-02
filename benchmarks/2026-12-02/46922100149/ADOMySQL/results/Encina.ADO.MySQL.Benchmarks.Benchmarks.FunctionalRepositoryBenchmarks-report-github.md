```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error       | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|------------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 817.3 μs | 1,731.12 μs | 94.89 μs |  3.32 |    0.34 |   6.77 KB |        1.05 |
| GetByIdAsync | 246.5 μs |    74.38 μs |  4.08 μs |  1.00 |    0.00 |   6.46 KB |        1.00 |
