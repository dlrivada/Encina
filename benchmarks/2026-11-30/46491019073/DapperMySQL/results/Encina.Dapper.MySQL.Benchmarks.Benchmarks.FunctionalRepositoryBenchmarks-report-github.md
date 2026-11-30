```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.21 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error        | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|-------------:|----------:|------:|--------:|----------:|------------:|
| AddAsync     | 2,172.2 μs | 12,083.15 μs | 662.32 μs |  8.12 |    2.15 |   8.96 KB |        1.35 |
| GetByIdAsync |   267.4 μs |     28.01 μs |   1.54 μs |  1.00 |    0.00 |   6.66 KB |        1.00 |
