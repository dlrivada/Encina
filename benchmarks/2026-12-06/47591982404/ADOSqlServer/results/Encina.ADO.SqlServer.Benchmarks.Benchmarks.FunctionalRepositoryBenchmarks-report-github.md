```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.16 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 1,217.2 μs | 304.77 μs | 446.73 μs |  3.57 |    1.29 |      - |   15.9 KB |        0.89 |
| GetByIdAsync |   340.9 μs |   1.26 μs |   1.85 μs |  1.00 |    0.00 | 0.9766 |  17.84 KB |        1.00 |
