```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,077.5 μs | 681.39 μs | 37.35 μs |  3.04 |    0.09 |  15.81 KB |        0.89 |
| GetByIdAsync |   354.5 μs |  24.24 μs |  1.33 μs |  1.00 |    0.00 |  17.78 KB |        1.00 |
