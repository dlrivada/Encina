```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.05 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 441.2 μs | 4.47 μs | 6.55 μs |  2.49 |    0.04 |   8.95 KB |        1.34 |
| GetByIdAsync | 177.1 μs | 1.09 μs | 1.60 μs |  1.00 |    0.00 |   6.69 KB |        1.00 |
