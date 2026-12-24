```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.33GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.35 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 437.3 μs | 104.52 μs | 5.73 μs |  2.47 |    0.03 |   6.64 KB |        1.04 |
| GetByIdAsync | 176.8 μs |  29.72 μs | 1.63 μs |  1.00 |    0.00 |    6.4 KB |        1.00 |
