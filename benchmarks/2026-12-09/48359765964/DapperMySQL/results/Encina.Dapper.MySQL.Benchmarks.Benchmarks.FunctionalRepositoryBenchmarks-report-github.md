```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|------------:|----------:|------:|--------:|----------:|------------:|
| AddAsync     | 912.8 μs | 4,852.15 μs | 265.96 μs |  3.72 |    0.94 |    8.9 KB |        1.34 |
| GetByIdAsync | 245.4 μs |    68.71 μs |   3.77 μs |  1.00 |    0.00 |   6.66 KB |        1.00 |
