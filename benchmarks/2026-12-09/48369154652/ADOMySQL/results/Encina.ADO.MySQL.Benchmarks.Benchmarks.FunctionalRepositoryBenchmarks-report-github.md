```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.77GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 656.9 μs | 121.1 μs | 6.64 μs |  2.15 |    0.04 |   6.64 KB |        1.04 |
| GetByIdAsync | 305.4 μs | 115.2 μs | 6.31 μs |  1.00 |    0.00 |    6.4 KB |        1.00 |
