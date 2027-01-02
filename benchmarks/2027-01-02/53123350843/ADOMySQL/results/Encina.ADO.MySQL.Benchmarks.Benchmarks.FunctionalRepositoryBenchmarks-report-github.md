```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|------------:|----------:|------:|--------:|----------:|------------:|
| AddAsync     | 730.9 μs | 2,295.52 μs | 125.83 μs |  2.94 |    0.44 |   6.64 KB |        1.04 |
| GetByIdAsync | 248.4 μs |    27.95 μs |   1.53 μs |  1.00 |    0.00 |    6.4 KB |        1.00 |
