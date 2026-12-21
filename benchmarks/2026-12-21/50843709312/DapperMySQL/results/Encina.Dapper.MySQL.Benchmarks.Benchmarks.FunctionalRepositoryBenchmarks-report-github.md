```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 438.1 μs | 88.61 μs | 4.86 μs |  2.48 |    0.03 |   8.91 KB |        1.34 |
| GetByIdAsync | 176.5 μs | 18.06 μs | 0.99 μs |  1.00 |    0.00 |   6.64 KB |        1.00 |
