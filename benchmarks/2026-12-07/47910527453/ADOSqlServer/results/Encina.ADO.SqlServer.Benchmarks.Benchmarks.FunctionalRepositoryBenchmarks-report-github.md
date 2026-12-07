```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.4 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 772.9 μs | 441.99 μs | 24.23 μs |  2.15 |    0.06 | 0.9766 |  15.87 KB |        0.89 |
| GetByIdAsync | 359.1 μs |  51.63 μs |  2.83 μs |  1.00 |    0.00 | 0.9766 |  17.83 KB |        1.00 |
