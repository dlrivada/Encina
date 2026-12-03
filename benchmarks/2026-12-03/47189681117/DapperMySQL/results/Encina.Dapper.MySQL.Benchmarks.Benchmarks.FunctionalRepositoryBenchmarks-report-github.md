```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.17 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 762.6 μs | 123.57 μs | 6.77 μs |  2.21 |    0.02 |   8.96 KB |        1.34 |
| GetByIdAsync | 344.7 μs |  41.86 μs | 2.29 μs |  1.00 |    0.00 |    6.7 KB |        1.00 |
