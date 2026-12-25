```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.45 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |-----------:|----------:|----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 1,300.6 μs | 459.01 μs | 687.03 μs | 1,005.6 μs |  3.79 |    1.97 |      - |  15.84 KB |        0.89 |
| GetByIdAsync |   343.6 μs |   1.20 μs |   1.72 μs |   343.2 μs |  1.00 |    0.00 | 0.9766 |  17.77 KB |        1.00 |
