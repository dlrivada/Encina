```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 775.9 μs | 266.96 μs | 14.63 μs |  3.49 |    0.09 |   6.66 KB |        1.04 |
| GetByIdAsync | 222.7 μs |  96.78 μs |  5.31 μs |  1.00 |    0.00 |    6.4 KB |        1.00 |
