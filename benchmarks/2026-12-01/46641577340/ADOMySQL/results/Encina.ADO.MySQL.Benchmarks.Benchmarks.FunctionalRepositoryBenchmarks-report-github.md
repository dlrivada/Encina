```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.98 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 434.0 μs | 71.71 μs | 3.93 μs |  2.43 |    0.03 |    6.7 KB |        1.04 |
| GetByIdAsync | 178.8 μs | 32.72 μs | 1.79 μs |  1.00 |    0.00 |   6.45 KB |        1.00 |
