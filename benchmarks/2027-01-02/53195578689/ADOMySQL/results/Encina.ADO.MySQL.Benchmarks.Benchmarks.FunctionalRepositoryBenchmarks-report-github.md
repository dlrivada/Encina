```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 889.5 μs | 365.10 μs | 20.01 μs |  4.06 |    0.09 |   6.67 KB |        1.04 |
| GetByIdAsync | 219.1 μs |  56.38 μs |  3.09 μs |  1.00 |    0.00 |   6.41 KB |        1.00 |
