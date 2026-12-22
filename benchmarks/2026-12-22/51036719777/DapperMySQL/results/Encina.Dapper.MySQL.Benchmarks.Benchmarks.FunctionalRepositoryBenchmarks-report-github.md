```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 759.8 μs | 884.78 μs | 48.50 μs |  2.64 |    0.15 |    8.9 KB |        1.34 |
| GetByIdAsync | 287.6 μs |  42.98 μs |  2.36 μs |  1.00 |    0.00 |   6.63 KB |        1.00 |
