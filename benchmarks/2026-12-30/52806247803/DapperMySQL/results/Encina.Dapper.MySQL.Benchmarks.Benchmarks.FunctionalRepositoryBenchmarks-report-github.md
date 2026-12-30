```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 943.0 μs | 5,870.20 μs | 321.77 μs |  7.50 |    2.22 |      - |   8.92 KB |        1.35 |
| GetByIdAsync | 125.8 μs |    35.11 μs |   1.92 μs |  1.00 |    0.00 | 0.2441 |   6.62 KB |        1.00 |
