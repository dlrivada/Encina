```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|------------:|----------:|------:|--------:|----------:|------------:|
| AddAsync     | 891.4 μs | 3,374.53 μs | 184.97 μs |  3.60 |    0.65 |    6.7 KB |        1.04 |
| GetByIdAsync | 247.7 μs |    67.92 μs |   3.72 μs |  1.00 |    0.00 |   6.47 KB |        1.00 |
