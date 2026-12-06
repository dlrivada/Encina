```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 745.2 μs | 6.81 μs | 9.98 μs |  2.19 |    0.03 |    6.7 KB |        1.03 |
| GetByIdAsync | 340.4 μs | 1.47 μs | 2.16 μs |  1.00 |    0.00 |   6.48 KB |        1.00 |
