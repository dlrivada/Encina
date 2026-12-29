```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|-----------:|----------:|------:|--------:|----------:|------------:|
| AddAsync     | 825.3 μs | 2,585.4 μs | 141.72 μs |  3.15 |    0.48 |   8.93 KB |        1.35 |
| GetByIdAsync | 262.0 μs |   158.3 μs |   8.68 μs |  1.00 |    0.00 |   6.64 KB |        1.00 |
