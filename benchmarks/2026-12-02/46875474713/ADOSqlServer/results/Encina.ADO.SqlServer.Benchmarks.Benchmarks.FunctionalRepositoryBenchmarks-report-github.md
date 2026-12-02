```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |-----------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 1,253.1 μs | 5,158.23 μs | 282.74 μs |  3.66 |    0.72 |      - |  15.87 KB |        0.89 |
| GetByIdAsync |   341.9 μs |    24.63 μs |   1.35 μs |  1.00 |    0.00 | 0.9766 |  17.84 KB |        1.00 |
