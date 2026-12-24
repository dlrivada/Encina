```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.89GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,033.3 μs | 556.5 μs | 30.50 μs |  3.36 |    0.12 |  15.81 KB |        0.89 |
| GetByIdAsync |   307.6 μs | 160.6 μs |  8.80 μs |  1.00 |    0.00 |  17.77 KB |        1.00 |
