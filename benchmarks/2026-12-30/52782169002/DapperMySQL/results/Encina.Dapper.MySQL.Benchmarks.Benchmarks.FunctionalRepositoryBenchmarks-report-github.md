```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error       | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|------------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,056.0 μs | 1,581.47 μs | 86.69 μs |  3.97 |    0.28 |   8.92 KB |        1.35 |
| GetByIdAsync |   266.0 μs |    25.19 μs |  1.38 μs |  1.00 |    0.00 |   6.63 KB |        1.00 |
