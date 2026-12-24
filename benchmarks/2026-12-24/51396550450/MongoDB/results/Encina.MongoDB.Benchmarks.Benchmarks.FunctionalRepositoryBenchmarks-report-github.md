```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.55GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 398.3 μs | 147.4 μs |  8.08 μs |  0.88 |    0.05 | 0.4883 |  20.48 KB |        0.91 |
| GetByIdAsync | 451.7 μs | 517.0 μs | 28.34 μs |  1.00 |    0.00 |      - |  22.41 KB |        1.00 |
