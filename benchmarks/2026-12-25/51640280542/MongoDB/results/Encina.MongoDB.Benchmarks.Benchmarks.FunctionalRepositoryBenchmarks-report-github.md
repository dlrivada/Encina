```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.32GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 8.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 218.7 μs |  89.48 μs |  4.90 μs |  0.83 |    0.05 | 0.2441 |  20.48 KB |        0.91 |
| GetByIdAsync | 263.6 μs | 346.57 μs | 19.00 μs |  1.00 |    0.00 |      - |  22.41 KB |        1.00 |
