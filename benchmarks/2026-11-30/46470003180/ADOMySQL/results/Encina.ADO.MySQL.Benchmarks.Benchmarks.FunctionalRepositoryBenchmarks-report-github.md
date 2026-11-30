```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.31 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|------------:|----------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,198.9 μs | 3,056.78 μs | 167.55 μs |  4.47 |    0.54 |   6.67 KB |        1.04 |
| GetByIdAsync |   268.1 μs |    65.41 μs |   3.59 μs |  1.00 |    0.00 |   6.39 KB |        1.00 |
