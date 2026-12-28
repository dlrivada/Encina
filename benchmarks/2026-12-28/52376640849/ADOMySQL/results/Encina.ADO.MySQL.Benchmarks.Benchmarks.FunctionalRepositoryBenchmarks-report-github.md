```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.89GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.07 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 879.7 μs | 840.17 μs | 46.05 μs |  3.90 |    0.19 |   6.64 KB |        1.04 |
| GetByIdAsync | 225.8 μs |  87.59 μs |  4.80 μs |  1.00 |    0.00 |    6.4 KB |        1.00 |
