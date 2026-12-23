```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error        | StdDev    | Median   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|-------------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 948.8 μs | 10,349.63 μs | 567.30 μs | 627.2 μs |  3.77 |    1.95 |   8.93 KB |        1.35 |
| GetByIdAsync | 251.7 μs |     42.41 μs |   2.32 μs | 252.0 μs |  1.00 |    0.00 |   6.63 KB |        1.00 |
