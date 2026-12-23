```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.7 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 879.7 μs | 163.4 μs | 8.96 μs |  3.83 |    0.12 |    8.9 KB |        1.34 |
| GetByIdAsync | 229.7 μs | 149.4 μs | 8.19 μs |  1.00 |    0.00 |   6.63 KB |        1.00 |
