```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 220.5 μs |  53.87 μs |  2.95 μs |  1.01 |    0.05 |  15.22 KB |        1.19 |
| GetByIdAsync | 217.9 μs | 221.74 μs | 12.15 μs |  1.00 |    0.00 |  12.83 KB |        1.00 |
