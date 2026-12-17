```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.44GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 443.1 μs | 138.72 μs | 7.60 μs |  2.53 |    0.05 |   8.89 KB |        1.34 |
| GetByIdAsync | 175.4 μs |  39.24 μs | 2.15 μs |  1.00 |    0.00 |   6.62 KB |        1.00 |
