```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 7.78 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 614.8 μs | 263.5 μs | 14.44 μs |  2.10 |    0.09 |  16.57 KB |        0.91 |
| GetByIdAsync | 292.4 μs | 227.6 μs | 12.48 μs |  1.00 |    0.00 |  18.29 KB |        1.00 |
