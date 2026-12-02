```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.14 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| AddAsync     | 2,000.3 μs | 7,117.0 μs | 390.11 μs |  7.85 |    1.36 |   8.99 KB |        1.34 |
| GetByIdAsync |   255.1 μs |   210.0 μs |  11.51 μs |  1.00 |    0.00 |    6.7 KB |        1.00 |
