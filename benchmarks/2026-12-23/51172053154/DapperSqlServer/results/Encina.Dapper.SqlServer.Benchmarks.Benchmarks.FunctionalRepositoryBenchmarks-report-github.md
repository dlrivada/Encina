```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 7.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 598.6 μs | 202.8 μs | 11.12 μs |  2.06 |    0.05 |  16.56 KB |        0.91 |
| GetByIdAsync | 291.1 μs | 129.0 μs |  7.07 μs |  1.00 |    0.00 |  18.29 KB |        1.00 |
