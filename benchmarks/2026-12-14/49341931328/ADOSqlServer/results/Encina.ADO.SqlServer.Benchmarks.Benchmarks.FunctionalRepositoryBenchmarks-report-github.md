```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,083.2 μs | 466.2 μs | 25.55 μs |  3.11 |    0.08 |  15.81 KB |        0.89 |
| GetByIdAsync |   348.4 μs | 106.4 μs |  5.83 μs |  1.00 |    0.00 |  17.79 KB |        1.00 |
