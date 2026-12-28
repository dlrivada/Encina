```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |-----------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 1,516.4 μs | 5,443.15 μs | 298.36 μs |  4.36 |    0.74 |      - |  15.81 KB |        0.89 |
| GetByIdAsync |   347.8 μs |    71.08 μs |   3.90 μs |  1.00 |    0.00 | 0.9766 |  17.78 KB |        1.00 |
