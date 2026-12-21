```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.03GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 452.6 μs | 76.43 μs | 4.19 μs |  2.53 |    0.02 |   8.89 KB |        1.34 |
| GetByIdAsync | 179.1 μs | 14.59 μs | 0.80 μs |  1.00 |    0.00 |   6.63 KB |        1.00 |
