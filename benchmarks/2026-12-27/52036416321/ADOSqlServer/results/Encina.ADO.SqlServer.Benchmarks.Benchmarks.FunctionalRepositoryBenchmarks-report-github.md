```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 8.14 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|--------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 594.6 μs | 7.08 μs | 10.59 μs |  2.18 |    0.05 |  15.83 KB |        0.89 |
| GetByIdAsync | 273.4 μs | 2.90 μs |  4.34 μs |  1.00 |    0.00 |  17.75 KB |        1.00 |
