```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.18 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 598.6 μs | 101.17 μs | 5.55 μs |  3.60 |    0.09 |      - |   8.97 KB |        1.34 |
| GetByIdAsync | 166.3 μs |  82.02 μs | 4.50 μs |  1.00 |    0.00 | 0.2441 |    6.7 KB |        1.00 |
