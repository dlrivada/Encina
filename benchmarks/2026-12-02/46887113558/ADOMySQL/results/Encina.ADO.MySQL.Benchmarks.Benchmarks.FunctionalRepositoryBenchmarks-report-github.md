```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.25 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,267.7 μs | 2,405.4 μs | 131.85 μs |  5.00 |    0.49 |   6.73 KB |        1.04 |
| GetByIdAsync |   253.7 μs |   204.9 μs |  11.23 μs |  1.00 |    0.00 |   6.46 KB |        1.00 |
