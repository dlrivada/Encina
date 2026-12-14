```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,066.3 μs | 375.60 μs | 20.59 μs |  3.28 |    0.06 |  15.82 KB |        0.89 |
| GetByIdAsync |   324.8 μs |  35.47 μs |  1.94 μs |  1.00 |    0.00 |  17.79 KB |        1.00 |
